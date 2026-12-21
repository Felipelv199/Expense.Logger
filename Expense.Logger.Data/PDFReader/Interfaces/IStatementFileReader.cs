using Expense.Logger.Data.PDFReader.Models;

namespace Expense.Logger.Data.PDFReader.Interfaces;

public interface IStatementFileReader
{
    /// <summary>
    /// Reads every word of a statement file held in memory, with its position.
    /// </summary>
    /// <exception cref="StatementFileException">The file is empty, not a PDF, encrypted or unreadable.</exception>
    IReadOnlyList<StatementWord> ReadWords(byte[] content);
}
