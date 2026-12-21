using Expense.Logger.Business.Models.Import;
using Expense.Logger.Data.PDFReader.Models;

namespace Expense.Logger.Business.Interfaces;

public interface IStatementParser
{
    /// <summary>Name of the bank whose statements this parser reads, matched against the bank's name.</summary>
    string BankName { get; }

    /// <summary>Whether this parser recognises the statement behind the given words.</summary>
    bool CanParse(IReadOnlyList<StatementWord> words);

    ParsedStatement Parse(IReadOnlyList<StatementWord> words);
}
