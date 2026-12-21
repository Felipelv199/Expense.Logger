using System.ComponentModel.DataAnnotations;

namespace Expense.Logger.Api.Models;

public class ImportPreviewRequest
{
    [Required]
    public IFormFile File { get; set; }

    // Nullable so that a missing field fails [Required] instead of silently becoming 0.
    [Required]
    public long? BankId { get; set; }

    [Required]
    public long? BankAccountId { get; set; }
}
