using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Expense.Logger.Data.ExpenseLoggerDB.Migrations;

/// <inheritdoc />
public partial class NegateExpenseAmounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Expenses are now stored as negative amounts; Income and Transfer rows keep their value.
        migrationBuilder.Sql("UPDATE `Transactions` SET `Amount` = -`Amount` WHERE `Type` = 0 AND `Amount` > 0;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE `Transactions` SET `Amount` = -`Amount` WHERE `Type` = 0 AND `Amount` < 0;");
    }
}
