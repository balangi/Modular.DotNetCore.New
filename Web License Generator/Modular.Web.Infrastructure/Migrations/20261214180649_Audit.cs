using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modular.Web.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261214180649_Audit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LicenseValidationLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                LicenseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                LicenseNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CustomerName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                EventType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                IsSuccess = table.Column<bool>(type: "bit", nullable: false),
                FailureReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                HardwareId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TargetDomain = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClientIp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TimestampUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LicenseValidationLogs", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LicenseValidationLogs");
    }
}
