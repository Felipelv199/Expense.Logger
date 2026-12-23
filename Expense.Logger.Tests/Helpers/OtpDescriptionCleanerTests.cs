using Expense.Logger.Business.Helpers;

namespace Expense.Logger.Tests.Helpers;

public class OtpDescriptionCleanerTests
{
    [Fact]
    public void Clean_CardPurchase_DropsProcessorPrefixCardBlockAndAmountEcho()
    {
        var cleaned = OtpDescriptionCleaner.Clean(
            "1202, POS kup. M2P*SAMPLE CAFE/ZAGREB/HRV (05.11.,ACode:123456,Kart:123456******1234) 12,30EUR/12,30EUR");

        Assert.Equal("1202", cleaned.Reference);
        Assert.Equal("SAMPLE CAFE", cleaned.Name);
        Assert.Equal("POS kup. M2P*SAMPLE CAFE/ZAGREB/HRV", cleaned.Description);
    }

    [Fact]
    public void Clean_RevolutTopUp_UsesProcessorAsName()
    {
        var cleaned = OtpDescriptionCleaner.Clean(
            "1204, POS kup. REVOLUT**1234*/DUBLIN/IRL (12.11.,ACode:654321,Kart:123456******1234) 200,00EUR/200,00EUR");

        Assert.Equal("REVOLUT", cleaned.Name);
        Assert.Equal("POS kup. REVOLUT**1234*/DUBLIN/IRL", cleaned.Description);
    }

    [Fact]
    public void Clean_Atm_KeepsTextBeforeCity()
    {
        var cleaned = OtpDescriptionCleaner.Clean("1205, Bankomat XX - SAMPLE/ZAGREB/HRV");

        Assert.Equal("Bankomat XX - SAMPLE", cleaned.Name);
        Assert.Equal("Bankomat XX - SAMPLE/ZAGREB/HRV", cleaned.Description);
    }

    [Fact]
    public void Clean_IncomingTransfer_NameIsTextBeforeFirstIban()
    {
        var cleaned = OtpDescriptionCleaner.Clean(
            "1201, SAMPLE EMPLOYER d.o.o. HR1234567890123456789 HR00 12345-6 - RACUN ZA ISPLATU PLACE");

        Assert.Equal("1201", cleaned.Reference);
        Assert.Equal("SAMPLE EMPLOYER d.o.o.", cleaned.Name);
        Assert.Equal("SAMPLE EMPLOYER d.o.o. - RACUN ZA ISPLATU PLACE", cleaned.Description);
        Assert.Equal("HR1234567890123456789", cleaned.Iban);
    }

    [Fact]
    public void Clean_Fee_KeepsTextAsName()
    {
        var cleaned = OtpDescriptionCleaner.Clean("1203, Naknada za vodenje racuna");

        Assert.Equal("Naknada za vodenje racuna", cleaned.Name);
        Assert.Equal("Naknada za vodenje racuna", cleaned.Description);
    }

    [Fact]
    public void Clean_WithoutReference_ReturnsNullReference()
    {
        var cleaned = OtpDescriptionCleaner.Clean("Naknada za vodenje racuna");

        Assert.Null(cleaned.Reference);
    }

    [Theory]
    [InlineData("1, Uplata HR1234567890123456789 HR99 111-222 racun")]
    [InlineData("1, POS kup. M2P*SHOP/ZAGREB/HRV (01.01.,ACode:999999,Kart:411111******1111) 5,00EUR/5,00EUR")]
    [InlineData("1, Placanje kartice 4111 1111 1111 1111 SHOP")]
    public void Clean_NeverLeaksIbansCardNumbersOrAuthorizationCodes(string raw)
    {
        var cleaned = OtpDescriptionCleaner.Clean(raw);

        foreach (var output in new[] { cleaned.Name, cleaned.Description })
        {
            Assert.DoesNotContain("HR1234567890123456789", output);
            Assert.DoesNotContain("ACode", output);
            Assert.DoesNotContain("Kart:", output);
            Assert.DoesNotContain("999999", output);
            Assert.DoesNotContain("1111", output);
            Assert.DoesNotContain("******", output);
        }
    }
}
