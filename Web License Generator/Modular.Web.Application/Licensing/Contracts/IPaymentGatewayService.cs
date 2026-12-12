namespace Modular.Web.Application.Licensing.Contracts;

public sealed record PaymentRequestResult(bool IsSuccess, string AuthorityOrUrl, string? ErrorMessage);
public sealed record PaymentVerifyResult(bool IsSuccess, long RefId, string? CardPan, string? ErrorMessage);

public interface IPaymentGatewayService
{
    Task<PaymentRequestResult> RequestPaymentAsync(Guid orderId, decimal amountToman, string description, string callbackUrl, CancellationToken cancellationToken = default);
    Task<PaymentVerifyResult> VerifyPaymentAsync(string authority, decimal amountToman, CancellationToken cancellationToken = default);
}
