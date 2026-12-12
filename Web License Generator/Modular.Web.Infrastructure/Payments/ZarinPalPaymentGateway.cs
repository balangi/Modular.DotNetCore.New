#nullable enable
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Modular.Web.Application.Licensing.Contracts;

namespace Modular.Web.Infrastructure.Payments;

public sealed class ZarinPalPaymentGateway(HttpClient httpClient, IConfiguration configuration) : IPaymentGatewayService
{
    private readonly string _merchantId = configuration["ZarinPal:MerchantId"] ?? "00000000-0000-0000-0000-000000000000";
    private readonly bool _isSandbox = configuration.GetValue<bool>("ZarinPal:Sandbox", true);

    public async Task<PaymentRequestResult> RequestPaymentAsync(Guid orderId, decimal amountToman, string description, string callbackUrl, CancellationToken cancellationToken = default)
    {
        // زرین‌پال v4 مبلغ را به ریال دریافت می‌کند (تومان * ۱۰)
        long amountRial = (long)(amountToman * 10);

        var baseUrl = _isSandbox ? "https://sandbox.zarinpal.com" : "https://payment.zarinpal.com";
        var requestUrl = $"{baseUrl}/pg/v4/payment/request.json";

        var payload = new
        {
            merchant_id = _merchantId,
            amount = amountRial,
            currency = "IRT", // یا استفاده از IRR با مبلغ ریالی
            description = description,
            callback_url = callbackUrl,
            metadata = new { order_id = orderId.ToString() }
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync(requestUrl, payload, cancellationToken);
            var result = await response.Content.ReadFromJsonAsync<ZarinPalRequestResponse>(cancellationToken: cancellationToken);

            if (result?.Data?.Code == 100 && !string.IsNullOrEmpty(result.Data.Authority))
            {
                var startPayUrl = $"{baseUrl}/pg/StartPay/{result.Data.Authority}";
                return new PaymentRequestResult(true, startPayUrl, null);
            }

            var errorCode = result?.Errors?.Code?.ToString() ?? "Unknown";
            return new PaymentRequestResult(false, string.Empty, $"ZarinPal request failed with error code: {errorCode}");
        }
        catch (Exception ex)
        {
            return new PaymentRequestResult(false, string.Empty, $"Payment connection exception: {ex.Message}");
        }
    }

    public async Task<PaymentVerifyResult> VerifyPaymentAsync(string authority, decimal amountToman, CancellationToken cancellationToken = default)
    {
        long amountRial = (long)(amountToman * 10);
        var baseUrl = _isSandbox ? "https://sandbox.zarinpal.com" : "https://payment.zarinpal.com";
        var verifyUrl = $"{baseUrl}/pg/v4/payment/verify.json";

        var payload = new
        {
            merchant_id = _merchantId,
            amount = amountRial,
            authority = authority
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync(verifyUrl, payload, cancellationToken);
            var result = await response.Content.ReadFromJsonAsync<ZarinPalVerifyResponse>(cancellationToken: cancellationToken);

            // کد 100 (موفق) یا 101 (قبلاً تایید شده)
            if (result?.Data?.Code is 100 or 101)
            {
                return new PaymentVerifyResult(true, result.Data.RefId, result.Data.CardPan, null);
            }

            var err = result?.Errors?.Code?.ToString() ?? "Verification failed";
            return new PaymentVerifyResult(false, 0, null, $"Payment verification error code: {err}");
        }
        catch (Exception ex)
        {
            return new PaymentVerifyResult(false, 0, null, $"Verify connection exception: {ex.Message}");
        }
    }

    private sealed class ZarinPalRequestResponse
    {
        [JsonPropertyName("data")] public ZarinPalData? Data { get; set; }
        [JsonPropertyName("errors")] public ZarinPalError? Errors { get; set; }
    }

    private sealed class ZarinPalVerifyResponse
    {
        [JsonPropertyName("data")] public ZarinPalVerifyData? Data { get; set; }
        [JsonPropertyName("errors")] public ZarinPalError? Errors { get; set; }
    }

    private sealed class ZarinPalData
    {
        [JsonPropertyName("code")] public int? Code { get; set; }
        [JsonPropertyName("authority")] public string? Authority { get; set; }
    }

    private sealed class ZarinPalVerifyData
    {
        [JsonPropertyName("code")] public int? Code { get; set; }
        [JsonPropertyName("ref_id")] public long RefId { get; set; }
        [JsonPropertyName("card_pan")] public string? CardPan { get; set; }
    }

    private sealed class ZarinPalError
    {
        [JsonPropertyName("code")] public int? Code { get; set; }
        [JsonPropertyName("message")] public string? Message { get; set; }
    }
}
