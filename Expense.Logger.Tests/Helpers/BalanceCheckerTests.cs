using Expense.Logger.Business.Helpers;
using Expense.Logger.Business.Models.Import;

namespace Expense.Logger.Tests.Helpers;

public class BalanceCheckerTests
{
    private static ParsedStatement Statement(decimal opening, decimal closing, params (decimal amount, decimal balance)[] rows) => new()
    {
        OpeningBalance = opening,
        ClosingBalance = closing,
        Rows = rows.Select(r => new StatementRow { Amount = r.amount, Balance = r.balance }).ToList()
    };

    [Fact]
    public void Check_CorrectStatement_Reconciles()
    {
        var result = BalanceChecker.Check(Statement(1000, 1087.70m, (100, 1100), (-12.30m, 1087.70m)));

        Assert.True(result.Reconciled);
        Assert.Empty(result.RowIssues);
    }

    [Fact]
    public void Check_BrokenRow_IsReportedOnlyOnThatRow()
    {
        var result = BalanceChecker.Check(Statement(1000, 1078.70m, (100, 1100), (-12.30m, 1078.70m), (0.01m, 1078.71m)));

        Assert.False(result.Reconciled);
        var issue = Assert.Single(result.RowIssues);
        Assert.Equal(1, issue.Key);
        Assert.Equal("Running balance does not match: expected 1087.70, statement shows 1078.70", issue.Value);
    }

    [Fact]
    public void Check_RowsAddUpButClosingBalanceDiffers_IsNotReconciled()
    {
        var result = BalanceChecker.Check(Statement(1000, 5000, (100, 1100)));

        Assert.False(result.Reconciled);
        Assert.Empty(result.RowIssues);
    }
}
