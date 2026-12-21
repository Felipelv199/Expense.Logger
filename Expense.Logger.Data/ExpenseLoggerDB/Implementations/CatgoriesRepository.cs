using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.ExpenseLoggerDB.Models;
using Microsoft.EntityFrameworkCore;

namespace Expense.Logger.Data.ExpenseLoggerDB.Implementations;

public class CatgoriesRepository(IDbContextFactory<ExpenseLoggerDbContext> contextFactory) : ICatgoriesRepository
{
    public IDbContextFactory<ExpenseLoggerDbContext> _contextFactory = contextFactory;

    public async Task<Categories> Find(long categoryId)
    {
        using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Categories.FindAsync(categoryId);
    }
}
