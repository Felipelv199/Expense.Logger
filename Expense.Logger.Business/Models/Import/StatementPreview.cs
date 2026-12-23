namespace Expense.Logger.Business.Models.Import;

public class StatementPreview
{
    public string Bank { get; set; }

    public long BankId { get; set; }

    public long BankAccountId { get; set; }

    public string Currency { get; set; }

    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public decimal OpeningBalance { get; set; }

    public decimal ClosingBalance { get; set; }

    /// <summary>False when a running balance or the statement total does not add up.</summary>
    public bool Reconciled { get; set; }

    public List<StatementPreviewRow> Rows { get; set; } = [];
}
