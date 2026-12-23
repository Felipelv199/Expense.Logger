using Expense.Logger.Data.ExpenseLoggerDB;
using Expense.Logger.Data.ExpenseLoggerDB.Implementations;
using Expense.Logger.Data.ExpenseLoggerDB.Models;
using Microsoft.EntityFrameworkCore;

namespace Expense.Logger.Tests.Data;

public class TransactionsRepositoryFilterTests
{
    private sealed class InMemoryContextFactory(DbContextOptions<ExpenseLoggerDbContext> options)
        : IDbContextFactory<ExpenseLoggerDbContext>
    {
        public ExpenseLoggerDbContext CreateDbContext() => new(options);
    }

    private static async Task<TransactionsRepository> BuildRepository(params decimal[] amounts)
    {
        var options = new DbContextOptionsBuilder<ExpenseLoggerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var factory = new InMemoryContextFactory(options);

        await using (var context = factory.CreateDbContext())
        {
            context.Transactions.AddRange(amounts.Select((amount, index) => new Transactions
            {
                Name = $"T{index}",
                Description = "",
                Amount = amount,
                Date = new DateTime(2026, 1, 1),
                Type = amount < 0 ? 0 : 1
            }));
            await context.SaveChangesAsync();
        }

        return new TransactionsRepository(factory);
    }

    private static readonly Pagination AllRows = new() { Offset = 0, Limit = 100 };

    [Fact]
    public async Task MinAmount_ComparesAbsoluteValue()
    {
        var repository = await BuildRepository(-5, -50, 5, 50);

        var rows = await repository.FindByFilter(new TransactionsFilter { MinAmount = 10 }, AllRows);

        Assert.Equal([-50m, 50m], rows.Select(r => r.Amount).OrderBy(a => a));
    }

    [Fact]
    public async Task MaxAmount_ComparesAbsoluteValue()
    {
        var repository = await BuildRepository(-5, -50, 5, 50);

        var rows = await repository.FindByFilter(new TransactionsFilter { MaxAmount = 10 }, AllRows);

        Assert.Equal([-5m, 5m], rows.Select(r => r.Amount).OrderBy(a => a));
    }

    [Fact]
    public async Task MinAndMaxAmount_CombineOnAbsoluteValue()
    {
        var repository = await BuildRepository(-5, -20, 20, 50);

        var count = await repository.CountByFilter(new TransactionsFilter { MinAmount = 10, MaxAmount = 30 });

        Assert.Equal(2, count);
    }
}
