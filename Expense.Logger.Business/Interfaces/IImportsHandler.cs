using Expense.Logger.Business.Models.Import;

namespace Expense.Logger.Business.Interfaces;

public interface IImportsHandler
{
    /// <summary>
    /// Parses a bank statement and returns what would be imported. Nothing is saved.
    /// </summary>
    Task<StatementPreview> PreviewAsync(byte[] file, long bankId, long bankAccountId);
}
