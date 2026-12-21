namespace Expense.Logger.Business.Models.Import;

public class ParsedStatement
{
    public string Bank { get; set; }

    public string Currency { get; set; }

    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public decimal OpeningBalance { get; set; }

    public decimal ClosingBalance { get; set; }

    public List<StatementRow> Rows { get; set; } = [];
}
