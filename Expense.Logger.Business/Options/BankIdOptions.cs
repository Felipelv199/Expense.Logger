using System.ComponentModel.DataAnnotations;

namespace Expense.Logger.Business.Options;

/// <summary>
/// Id in the banks table of every bank that has a statement parser. There is one property per bank and
/// deliberately no default: each environment has to configure its own ids.
/// </summary>
public class BankIdOptions : IValidatableObject
{
    public const string SectionName = "BankIds";

    [Required]
    [Range(1, long.MaxValue)]
    public long? Otp { get; set; }

    // Two banks with the same id would send statements to the wrong parser.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var repeated = GetType().GetProperties()
            .Select(property => (property.Name, Id: (long?)property.GetValue(this)))
            .Where(bank => bank.Id is not null)
            .GroupBy(bank => bank.Id)
            .Where(group => group.Count() > 1);

        foreach (var group in repeated)
        {
            var names = group.Select(bank => bank.Name).ToArray();

            yield return new ValidationResult($"Bank ids must be different: {string.Join(", ", names)} are all {group.Key}.", names);
        }
    }
}
