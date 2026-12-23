using System.Text.Json.Serialization;
using Expense.Logger.Business.Models.Transaction;

namespace Expense.Logger.Business.Models.Import;

public static class StatementRowStatus
{
    public const string New = "new";

    public const string Invalid = "invalid";
}

public class StatementPreviewRow
{
    public DateOnly Date { get; set; }

    /// <summary>Signed: expenses and transfers out are negative, income and transfers in are positive.</summary>
    public decimal Amount { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TransactionType Type { get; set; }

    public string Name { get; set; }

    public string Description { get; set; }

    public string Reference { get; set; }

    /// <summary>Name of the bank account the statement was imported into.</summary>
    public string Account { get; set; }

    /// <summary>Destination account of a transfer. Never guessed, so always null for now.</summary>
    public string AccountDestiny { get; set; }

    public string Status { get; set; } = StatementRowStatus.New;

    public List<string> Issues { get; set; } = [];
}
