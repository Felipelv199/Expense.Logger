using System.ComponentModel.DataAnnotations;

namespace Expense.Logger.Api.Options;

/// <summary>
/// Key that clients must send to use the API. There is deliberately no default: it comes from user secrets in
/// development or the ApiKey__Value environment variable elsewhere.
/// </summary>
public class ApiKeyOptions
{
    public const string SectionName = "ApiKey";

    private const string InvalidKeyMessage = "Set ApiKey:Value (environment variable ApiKey__Value) to a key of at least 32 characters.";

    [Required(ErrorMessage = InvalidKeyMessage)]
    [MinLength(32, ErrorMessage = InvalidKeyMessage)]
    public string Value { get; set; }
}
