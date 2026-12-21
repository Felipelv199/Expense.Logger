using System.Globalization;
using Expense.Logger.Business.Models.Import;

namespace Expense.Logger.Business.Helpers;

public class BalanceCheckResult
{
    public bool Reconciled { get; set; }

    /// <summary>Row index to the reason the running balance breaks on that row.</summary>
    public Dictionary<int, string> RowIssues { get; set; } = [];
}

public static class BalanceChecker
{
    /// <summary>
    /// Checks every row (previous balance + amount = row balance) and the whole statement
    /// (opening + sum of rows = closing). After a broken row the statement's own balance is taken
    /// as the new baseline, so only the row where the balance breaks is reported.
    /// </summary>
    public static BalanceCheckResult Check(ParsedStatement statement)
    {
        var result = new BalanceCheckResult();
        var previous = statement.OpeningBalance;

        for (var index = 0; index < statement.Rows.Count; index++)
        {
            var row = statement.Rows[index];
            var expected = previous + row.Amount;

            if (row.Balance is null)
            {
                previous = expected;
                continue;
            }

            if (expected != row.Balance.Value)
            {
                result.RowIssues[index] = string.Create(CultureInfo.InvariantCulture,
                    $"Running balance does not match: expected {expected:F2}, statement shows {row.Balance.Value:F2}");
            }

            previous = row.Balance.Value;
        }

        var statementTotalMatches = statement.OpeningBalance + statement.Rows.Sum(r => r.Amount) == statement.ClosingBalance;
        result.Reconciled = result.RowIssues.Count == 0 && statementTotalMatches;

        return result;
    }
}
