using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modular.Web.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261214193705_LicenceFeather : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Features",
            table: "LicenseGeneratorLicenses",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Features",
            table: "LicenseGeneratorLicenses");
    }
}
