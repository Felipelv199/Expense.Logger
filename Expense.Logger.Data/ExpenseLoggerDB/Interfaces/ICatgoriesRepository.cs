using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Data.ExpenseLoggerDB.Interfaces;

public interface ICatgoriesRepository
{
    Task<Categories> Find(long categoryId);
}
