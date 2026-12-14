using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Modular.Web.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261214165654_UpdateApplicationUser : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ActivatedMachine_Users_GeneratorUserAccountId",
            table: "ActivatedMachine");

        migrationBuilder.DropForeignKey(
            name: "FK_Purchases_Users_GeneratorUserAccountId",
            table: "Purchases");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.RenameColumn(
            name: "GeneratorUserAccountId",
            table: "Purchases",
            newName: "ApplicationUserId");

        migrationBuilder.RenameIndex(
            name: "IX_Purchases_GeneratorUserAccountId",
            table: "Purchases",
            newName: "IX_Purchases_ApplicationUserId");

        migrationBuilder.RenameColumn(
            name: "GeneratorUserAccountId",
            table: "ActivatedMachine",
            newName: "ApplicationUserId");

        migrationBuilder.RenameIndex(
            name: "IX_ActivatedMachine_GeneratorUserAccountId",
            table: "ActivatedMachine",
            newName: "IX_ActivatedMachine_ApplicationUserId");

        migrationBuilder.AddColumn<int>(
            name: "ActivatedLicensesCount",
            table: "AspNetUsers",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "FullName",
            table: "AspNetUsers",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "NationalId",
            table: "AspNetUsers",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<int>(
            name: "PurchasedLicenseQuota",
            table: "AspNetUsers",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddForeignKey(
            name: "FK_ActivatedMachine_AspNetUsers_ApplicationUserId",
            table: "ActivatedMachine",
            column: "ApplicationUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Purchases_AspNetUsers_ApplicationUserId",
            table: "Purchases",
            column: "ApplicationUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ActivatedMachine_AspNetUsers_ApplicationUserId",
            table: "ActivatedMachine");

        migrationBuilder.DropForeignKey(
            name: "FK_Purchases_AspNetUsers_ApplicationUserId",
            table: "Purchases");

        migrationBuilder.DropColumn(
            name: "ActivatedLicensesCount",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "FullName",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "NationalId",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PurchasedLicenseQuota",
            table: "AspNetUsers");

        migrationBuilder.RenameColumn(
            name: "ApplicationUserId",
            table: "Purchases",
            newName: "GeneratorUserAccountId");

        migrationBuilder.RenameIndex(
            name: "IX_Purchases_ApplicationUserId",
            table: "Purchases",
            newName: "IX_Purchases_GeneratorUserAccountId");

        migrationBuilder.RenameColumn(
            name: "ApplicationUserId",
            table: "ActivatedMachine",
            newName: "GeneratorUserAccountId");

        migrationBuilder.RenameIndex(
            name: "IX_ActivatedMachine_ApplicationUserId",
            table: "ActivatedMachine",
            newName: "IX_ActivatedMachine_GeneratorUserAccountId");

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ActivatedLicensesCount = table.Column<int>(type: "int", nullable: false),
                FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                NationalId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PurchasedLicenseQuota = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.AddForeignKey(
            name: "FK_ActivatedMachine_Users_GeneratorUserAccountId",
            table: "ActivatedMachine",
            column: "GeneratorUserAccountId",
            principalTable: "Users",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Purchases_Users_GeneratorUserAccountId",
            table: "Purchases",
            column: "GeneratorUserAccountId",
            principalTable: "Users",
            principalColumn: "Id");
    }
}
