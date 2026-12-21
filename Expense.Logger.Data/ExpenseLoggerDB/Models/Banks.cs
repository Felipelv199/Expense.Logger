using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Expense.Logger.Data.ExpenseLoggerDB.Models;

[PrimaryKey(nameof(BankId))]
[Table("banks")]
public class Banks : BaseDataModel
{
    public long BankId { get; set; }

    public string Name { get; set; } = null!;

    public ICollection<BankAccounts> BankAccounts { get; set; } = [];
}
