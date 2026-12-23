using Expense.Logger.Business.Helpers;
using Expense.Logger.Business.Interfaces;
using Expense.Logger.Business.Models.Exceptions;
using Expense.Logger.Business.Models.Import;
using Expense.Logger.Business.Options;
using Expense.Logger.Data.PDFReader.Models;
using Microsoft.Extensions.Options;

namespace Expense.Logger.Business.Implementations;

public class OtpStatementParser(IOptions<BankIdOptions> bankIds) : IStatementParser
{
    public long BankId => bankIds.Value.Otp!.Value;

    public bool CanParse(IReadOnlyList<StatementWord> words) =>
        words.Any(w => w.Text.Equals("OTP", StringComparison.OrdinalIgnoreCase)) && StatementLayout.HasTableHeader(words);

    public ParsedStatement Parse(IReadOnlyList<StatementWord> words)
    {
        var table = StatementLayout.Read(words);

        var rows = table.Rows
            .Where(row => row.MoneyOut is not null || row.MoneyIn is not null)
            .Select(ToStatementRow)
            .ToList();

        // Without an explicit opening/closing line, derive them from the first/last running balance.
        var opening = table.OpeningBalance ?? (rows.Count > 0 && rows[0].Balance is not null ? rows[0].Balance - rows[0].Amount : null);
        var closing = table.ClosingBalance ?? rows.LastOrDefault()?.Balance;

        if (opening is null || closing is null || table.PeriodStart is null || table.PeriodEnd is null)
            throw new UnsupportedStatementException();

        return new ParsedStatement
        {
            Currency = table.Currency,
            PeriodStart = table.PeriodStart.Value,
            PeriodEnd = table.PeriodEnd.Value,
            OpeningBalance = opening.Value,
            ClosingBalance = closing.Value,
            Rows = rows
        };
    }

    private static StatementRow ToStatementRow(LayoutRow row)
    {
        var cleaned = OtpDescriptionCleaner.Clean(row.Text);

        return new StatementRow
        {
            Date = row.Date,
            Amount = row.MoneyOut ?? row.MoneyIn ?? 0,
            Balance = row.Balance,
            Reference = cleaned.Reference,
            Name = cleaned.Name,
            Description = cleaned.Description,
            Iban = cleaned.Iban
        };
    }
}
