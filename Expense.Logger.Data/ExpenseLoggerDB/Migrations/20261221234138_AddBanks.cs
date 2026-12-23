using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace Expense.Logger.Data.ExpenseLoggerDB.Migrations;

/// <inheritdoc />
public partial class AddBanks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "BankId",
            table: "bank_accounts",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "banks",
            columns: table => new
            {
                BankId = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                Name = table.Column<string>(type: "longtext", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                    .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.ComputedColumn)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_banks", x => x.BankId);
            })
            .Annotation("MySQL:Charset", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_bank_accounts_BankId",
            table: "bank_accounts",
            column: "BankId");

        migrationBuilder.AddForeignKey(
            name: "FK_bank_accounts_banks_BankId",
            table: "bank_accounts",
            column: "BankId",
            principalTable: "banks",
            principalColumn: "BankId",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_bank_accounts_banks_BankId",
            table: "bank_accounts");

        migrationBuilder.DropTable(
            name: "banks");

        migrationBuilder.DropIndex(
            name: "IX_bank_accounts_BankId",
            table: "bank_accounts");

        migrationBuilder.DropColumn(
            name: "BankId",
            table: "bank_accounts");
    }
}
