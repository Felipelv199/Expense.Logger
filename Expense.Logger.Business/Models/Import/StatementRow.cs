namespace Expense.Logger.Business.Models.Import;

/// <summary>
/// A parsed statement row. Pipeline-internal: it is never returned by the API.
/// <see cref="Iban"/> is kept for matching the statement to an account later and must never be returned or logged.
/// </summary>
public class StatementRow
{
    public DateOnly Date { get; set; }

    /// <summary>Signed: money out is negative, money in is positive.</summary>
    public decimal Amount { get; set; }

    /// <summary>Running balance after this row, when the statement shows one.</summary>
    public decimal? Balance { get; set; }

    public string Reference { get; set; }

    public string Name { get; set; }

    public string Description { get; set; }

    public string Iban { get; set; }
}
