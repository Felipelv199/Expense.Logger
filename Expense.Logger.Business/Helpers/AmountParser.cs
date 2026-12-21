using System.Globalization;
using System.Text.RegularExpressions;

namespace Expense.Logger.Business.Helpers;

/// <summary>Parses statement amounts such as <c>1.234,56</c> or <c>-2.000,00</c>, independent of the system culture.</summary>
public static partial class AmountParser
{
    private static readonly NumberFormatInfo Format = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NegativeSign = "-"
    };

    [GeneratedRegex(@"^-?(\d{1,3}(\.\d{3})+|\d+),\d{2}$")]
    private static partial Regex AmountRegex();

    public static bool IsAmount(string text) => AmountRegex().IsMatch(text);

    public static bool TryParse(string text, out decimal amount)
    {
        amount = 0;

        return IsAmount(text)
            && decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, Format, out amount);
    }

    public static decimal Parse(string text) =>
        TryParse(text, out var amount) ? amount : throw new FormatException($"'{text}' is not a valid amount.");
}
