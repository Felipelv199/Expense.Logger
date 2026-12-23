using Expense.Logger.Business.Models.Import;
using Expense.Logger.Business.Models.Transaction;

namespace Expense.Logger.Business.Helpers;

public static class StatementTypeRules
{
    private const string RevolutTopUpPrefix = "POS kup. REVOLUT";

    private const string AtmPrefix = "Bankomat";

    /// <summary>
    /// Money out is an expense and money in is income, except card top-ups to Revolut and ATM
    /// withdrawals, which move money out of the account and are transfers.
    /// </summary>
    public static TransactionType Classify(StatementRow row)
    {
        var description = row.Description ?? string.Empty;

        if (description.StartsWith(RevolutTopUpPrefix, StringComparison.OrdinalIgnoreCase)
            || description.StartsWith(AtmPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return TransactionType.Transfer;
        }

        return row.Amount < 0 ? TransactionType.Expense : TransactionType.Income;
    }
}
