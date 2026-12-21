using System.Globalization;

namespace Expense.Logger.Tests.Support;

/// <summary>One row of a synthetic OTP statement. All values are made up.</summary>
public record FixtureRow(
    string[] DescriptionLines,
    decimal? MoneyOut = null,
    decimal? MoneyIn = null,
    string Date = "03.11.2026",
    int? DateLine = null,
    decimal? BalanceOverride = null);

/// <summary>
/// Builds a synthetic PDF that copies the layout of an OTP banka statement: title block, repeated table header,
/// right-aligned amount columns, descriptions that wrap around the date line, a page break, the closing balance
/// and a legend after the table.
/// </summary>
public static class OtpStatementPdf
{
    public const double DateX = 40;

    public const double DescriptionX = 130;

    public const double OutRight = 410;

    public const double InRight = 480;

    public const double BalanceRight = 555;

    private const double LinePitch = 10;

    private const double RowGap = 8;

    private static readonly CultureInfo Format = new("de-DE");

    public static string FormatAmount(decimal amount) => amount.ToString("#,##0.00", Format);

    /// <param name="rowsPerPage">How many rows go on each page; a new page repeats the header.</param>
    public static byte[] Build(decimal opening, IReadOnlyList<FixtureRow> rows, int rowsPerPage = int.MaxValue,
        string bankLine = "OTP banka d.d.", bool includeClosing = true, decimal? closingOverride = null)
    {
        var pages = new List<List<TestText>>();
        var balance = opening;
        var index = 0;
        var pageNumber = 0;
        var pageCount = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)Math.Min(rowsPerPage, Math.Max(rows.Count, 1))));

        do
        {
            pageNumber++;
            var texts = new List<TestText>();
            pages.Add(texts);
            double top = 40;

            if (pageNumber == 1)
            {
                texts.Add(new TestText(bankLine, DateX, top));
                texts.Add(new TestText("Izvadak o stanju i prometu od 01.11.2026 do 30.11.2026", DateX, top + 14));
                texts.Add(new TestText("Valuta: EUR", DateX, top + 28));
                top += 60;
            }
            else
            {
                texts.Add(new TestText("Izvadak - nastavak", DateX, top));
                top += 30;
            }

            AddHeader(texts, top);
            top += 24;

            if (pageNumber == 1)
            {
                texts.Add(new TestText("Pocetno stanje", DescriptionX, top));
                texts.Add(new TestText(FormatAmount(opening), BalanceRight, top, RightAligned: true));
                top += LinePitch + RowGap;
            }

            var onThisPage = 0;

            while (index < rows.Count && onThisPage < rowsPerPage)
            {
                var row = rows[index];
                var dateLine = row.DateLine ?? row.DescriptionLines.Length / 2;

                balance += (row.MoneyIn ?? 0) - (row.MoneyOut ?? 0);
                var shownBalance = row.BalanceOverride ?? balance;
                balance = shownBalance; // later rows continue from the balance the statement shows

                for (var line = 0; line < row.DescriptionLines.Length; line++)
                {
                    var lineTop = top + line * LinePitch;
                    texts.Add(new TestText(row.DescriptionLines[line], DescriptionX, lineTop));

                    if (line != dateLine)
                        continue;

                    texts.Add(new TestText(row.Date, DateX, lineTop));

                    if (row.MoneyOut is not null)
                        texts.Add(new TestText(FormatAmount(row.MoneyOut.Value), OutRight, lineTop, RightAligned: true));

                    if (row.MoneyIn is not null)
                        texts.Add(new TestText(FormatAmount(row.MoneyIn.Value), InRight, lineTop, RightAligned: true));

                    texts.Add(new TestText(FormatAmount(shownBalance), BalanceRight, lineTop, RightAligned: true));
                }

                top += row.DescriptionLines.Length * LinePitch + RowGap;
                index++;
                onThisPage++;
            }

            if (index >= rows.Count && includeClosing)
            {
                texts.Add(new TestText("Novo stanje", DescriptionX, top));
                texts.Add(new TestText(FormatAmount(closingOverride ?? balance), BalanceRight, top, RightAligned: true));
                texts.Add(new TestText("Legenda: Isplata - novac s racuna, Uplata - novac na racun", DateX, top + 40));
                texts.Add(new TestText("Datum valute 31.12.2099 nije dio izvatka", DateX, top + 52));
            }

            texts.Add(new TestText($"Stranica {pageNumber} od {pageCount}", DateX, 800));
        }
        while (index < rows.Count);

        return TestPdf.Create(pages.ToArray());
    }

    private static void AddHeader(List<TestText> texts, double top)
    {
        texts.Add(new TestText("Datum", DateX, top));
        texts.Add(new TestText("valute", DateX + 30, top));
        texts.Add(new TestText("Referentni broj i opis transakcije", DescriptionX, top));
        texts.Add(new TestText("Isplata", OutRight, top, RightAligned: true));
        texts.Add(new TestText("Uplata", InRight, top, RightAligned: true));
        texts.Add(new TestText("Stanje", BalanceRight, top, RightAligned: true));
    }

    /// <summary>The five example rows used in the preview documentation. 1000.00 opening, 3236.70 closing.</summary>
    public static IReadOnlyList<FixtureRow> SampleRows() =>
    [
        new(["1201, SAMPLE EMPLOYER d.o.o. HR1234567890123456789", "HR00 12345-6 - RACUN ZA ISPLATU PLACE"],
            MoneyIn: 2500.00m, Date: "03.11.2026"),
        new(["1202, POS kup. M2P*SAMPLE CAFE/ZAGREB/HRV", "(05.11.,ACode:123456,Kart:123456******1234)", "12,30EUR/12,30EUR"],
            MoneyOut: 12.30m, Date: "05.11.2026"),
        new(["1203, Naknada za vodenje racuna"], MoneyOut: 1.00m, Date: "09.11.2026"),
        new(["1204, POS kup. REVOLUT**1234*/DUBLIN/IRL", "(12.11.,ACode:654321,Kart:123456******1234)", "200,00EUR/200,00EUR"],
            MoneyOut: 200.00m, Date: "12.11.2026"),
        new(["1205, Bankomat XX - SAMPLE/ZAGREB/HRV"], MoneyOut: 50.00m, Date: "21.11.2026")
    ];
}
