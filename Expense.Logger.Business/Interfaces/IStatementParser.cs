using Expense.Logger.Business.Models.Import;
using Expense.Logger.Data.PDFReader.Models;

namespace Expense.Logger.Business.Interfaces;

public interface IStatementParser
{
    /// <summary>Whether this parser recognises the statement behind the given words.</summary>
    bool CanParse(IReadOnlyList<StatementWord> words);

    ParsedStatement Parse(IReadOnlyList<StatementWord> words);
}
