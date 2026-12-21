using Expense.Logger.Business.Models;
using Expense.Logger.Data.ExpenseLoggerDB.Models;

namespace Expense.Logger.Business.Mappers;

public static class BankMappers
{
    public static Bank ToBusinessModel(this Banks banks) => new()
    {
        Id = banks.BankId,
        Name = banks.Name
    };
}
