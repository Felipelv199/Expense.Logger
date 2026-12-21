using System.Globalization;
using Expense.Logger.Business.Helpers;

namespace Expense.Logger.Tests.Helpers;

public class AmountParserTests
{
    [Theory]
    [InlineData("12,30", 12.30)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("-2.000,00", -2000.00)]
    [InlineData("1.234.567,89", 1234567.89)]
    [InlineData("0,05", 0.05)]
    public void Parse_ReadsCommaDecimalAmounts(string text, double expected) =>
        Assert.Equal((decimal)expected, AmountParser.Parse(text));

    [Theory]
    [InlineData("12.30")]
    [InlineData("1,234.56")]
    [InlineData("12,3")]
    [InlineData("1234,")]
    [InlineData("12,30EUR")]
    [InlineData("abc")]
    [InlineData("")]
    public void TryParse_RejectsNonAmounts(string text)
    {
        Assert.False(AmountParser.TryParse(text, out _));
        Assert.False(AmountParser.IsAmount(text));
    }

    [Fact]
    public void Parse_IgnoresTheSystemCulture()
    {
        var previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");

            Assert.Equal(1234.56m, AmountParser.Parse("1.234,56"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
