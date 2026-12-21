using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Expense.Logger.Business.Models.Exceptions;
using Expense.Logger.Data.PDFReader.Models;

namespace Expense.Logger.Business.Helpers;

/// <summary>One transaction row as laid out on the page, before any cleanup.</summary>
public record LayoutRow(DateOnly Date, string Text, decimal? MoneyOut, decimal? MoneyIn, decimal? Balance);

public record StatementTable(
    IReadOnlyList<LayoutRow> Rows,
    decimal? OpeningBalance,
    decimal? ClosingBalance,
    DateOnly? PeriodStart,
    DateOnly? PeriodEnd,
    string Currency);

/// <summary>
/// Reads the transaction table of a statement from word positions: the header line gives each column's
/// right edge (amounts are right-aligned), and every line is assigned to the nearest date line vertically,
/// so descriptions that wrap above and below the date stay with their row.
/// </summary>
public static partial class StatementLayout
{
    private const double LineTolerance = 3;

    private const double MaxRowDistance = 35;

    private const double MaxColumnTolerance = 15;

    private static readonly string[] KnownCurrencies = ["EUR", "HRK", "USD", "GBP", "CHF"];

    [GeneratedRegex(@"^(\d{2})\.(\d{2})\.(\d{4})\.?$")]
    private static partial Regex DateRegex();

    private record Line(int Page, double Center, List<StatementWord> Words)
    {
        public string Text => string.Join(' ', Words.Select(w => w.Text));
    }

    private record Columns(double DescriptionLeft, double OutRight, double InRight, double BalanceRight)
    {
        public double Tolerance
        {
            get
            {
                var edges = new[] { OutRight, InRight, BalanceRight }.Order().ToArray();
                var minGap = Math.Min(edges[1] - edges[0], edges[2] - edges[1]);

                return Math.Clamp(minGap / 2, 1, MaxColumnTolerance);
            }
        }
    }

    private record CandidateLine(Line Line, Columns Columns);

    public static bool HasTableHeader(IReadOnlyList<StatementWord> words) => BuildLines(words).Any(IsHeader);

    public static StatementTable Read(IReadOnlyList<StatementWord> words)
    {
        var lines = BuildLines(words);
        var headers = lines.Where(IsHeader).ToList();

        if (headers.Count == 0)
            throw new UnsupportedStatementException();

        var headerByPage = headers.GroupBy(h => h.Page).ToDictionary(g => g.Key, g => g.First());
        var current = ParseColumns(headers[0]);
        var firstHeaderPage = headers[0].Page;
        var firstHeaderCenter = headers[0].Center;

        decimal? opening = null;
        decimal? closing = null;
        var candidates = new List<CandidateLine>();

        foreach (var line in lines)
        {
            if (IsHeader(line))
            {
                current = ParseColumns(line);
                continue;
            }

            var normalized = Normalize(line.Text);

            if (normalized.StartsWith("pocetno stanje", StringComparison.Ordinal))
            {
                opening ??= LastAmount(line);
                continue;
            }

            var beforeTable = line.Page < firstHeaderPage || (line.Page == firstHeaderPage && line.Center < firstHeaderCenter);
            if (beforeTable)
                continue;

            if (normalized.StartsWith("novo stanje", StringComparison.Ordinal))
            {
                closing = LastAmount(line);
                break;
            }

            // On pages that repeat the header, anything above it is page furniture.
            if (headerByPage.TryGetValue(line.Page, out var pageHeader) && line.Center < pageHeader.Center)
                continue;

            if (normalized.StartsWith("stranica", StringComparison.Ordinal))
                continue;

            candidates.Add(new CandidateLine(line, current));
        }

        var rows = BuildRows(candidates);
        var (periodStart, periodEnd) = FindPeriod(lines.Where(l => l.Page < firstHeaderPage || (l.Page == firstHeaderPage && l.Center < firstHeaderCenter)), rows);

        return new StatementTable(rows, opening, closing, periodStart, periodEnd, FindCurrency(lines, firstHeaderPage, firstHeaderCenter));
    }

    private static List<LayoutRow> BuildRows(List<CandidateLine> candidates)
    {
        var anchors = candidates
            .Select((candidate, index) => (candidate, index, date: FindDate(candidate)))
            .Where(a => a.date is not null)
            .ToList();

        var members = anchors.ToDictionary(a => a.index, _ => new List<CandidateLine>());

        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];

            var nearest = anchors
                .Where(a => a.candidate.Line.Page == candidate.Line.Page)
                .Select(a => (a.index, distance: Math.Abs(a.candidate.Line.Center - candidate.Line.Center)))
                .OrderBy(a => a.distance)
                .Cast<(int index, double distance)?>()
                .FirstOrDefault();

            if (nearest is { } found && found.distance <= MaxRowDistance)
                members[found.index].Add(candidate);
        }

        var rows = new List<LayoutRow>();

        foreach (var anchor in anchors)
        {
            var columns = anchor.candidate.Columns;
            var rowLines = members[anchor.index].OrderBy(c => c.Line.Center).ToList();

            decimal? moneyOut = null;
            decimal? moneyIn = null;
            decimal? balance = null;
            var textWords = new List<string>();
            var dateWordTaken = false;

            foreach (var rowLine in rowLines)
            {
                foreach (var word in rowLine.Line.Words)
                {
                    if (!dateWordTaken && ReferenceEquals(rowLine, anchor.candidate) && IsDateInColumn(word, columns))
                    {
                        dateWordTaken = true;
                        continue;
                    }

                    var column = AmountColumn(word, columns);

                    if (column is null)
                    {
                        textWords.Add(word.Text);
                        continue;
                    }

                    var value = AmountParser.Parse(word.Text);

                    switch (column)
                    {
                        case 0: moneyOut ??= -Math.Abs(value); break;
                        case 1: moneyIn ??= Math.Abs(value); break;
                        default: balance ??= value; break;
                    }
                }
            }

            rows.Add(new LayoutRow(anchor.date!.Value, string.Join(' ', textWords), moneyOut, moneyIn, balance));
        }

        return rows;
    }

    private static DateOnly? FindDate(CandidateLine candidate)
    {
        var word = candidate.Line.Words.FirstOrDefault(w => IsDateInColumn(w, candidate.Columns));

        return word is null ? null : ParseDate(word.Text);
    }

    private static bool IsDateInColumn(StatementWord word, Columns columns) =>
        word.Left < columns.DescriptionLeft && ParseDate(word.Text) is not null;

    private static DateOnly? ParseDate(string text)
    {
        var match = DateRegex().Match(text);

        return match.Success && DateOnly.TryParseExact($"{match.Groups[1].Value}.{match.Groups[2].Value}.{match.Groups[3].Value}", "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    // 0: money out, 1: money in, 2: balance, null: not an amount in a column.
    private static int? AmountColumn(StatementWord word, Columns columns)
    {
        if (!AmountParser.IsAmount(word.Text))
            return null;

        var edges = new[] { columns.OutRight, columns.InRight, columns.BalanceRight };
        var nearest = Enumerable.Range(0, 3).OrderBy(i => Math.Abs(word.Right - edges[i])).First();

        return Math.Abs(word.Right - edges[nearest]) <= columns.Tolerance ? nearest : null;
    }

    private static decimal? LastAmount(Line line)
    {
        var word = line.Words.LastOrDefault(w => AmountParser.IsAmount(w.Text));

        return word is null ? null : AmountParser.Parse(word.Text);
    }

    private static bool IsHeader(Line line)
    {
        var texts = line.Words.Select(w => w.Text.ToLowerInvariant()).ToHashSet();

        return texts.Contains("isplata") && texts.Contains("uplata") && texts.Contains("stanje") && texts.Contains("datum");
    }

    private static Columns ParseColumns(Line header)
    {
        StatementWord Find(string text) => header.Words.First(w => w.Text.Equals(text, StringComparison.OrdinalIgnoreCase));

        var description = header.Words.FirstOrDefault(w => w.Text.Equals("Referentni", StringComparison.OrdinalIgnoreCase))
            ?? header.Words.First(w => w.Text.Equals("valute", StringComparison.OrdinalIgnoreCase));

        return new Columns(description.Left, Find("Isplata").Right, Find("Uplata").Right, Find("Stanje").Right);
    }

    private static List<Line> BuildLines(IReadOnlyList<StatementWord> words)
    {
        var lines = new List<Line>();

        foreach (var word in words.OrderBy(w => w.Page).ThenBy(w => (w.Top + w.Bottom) / 2).ThenBy(w => w.Left))
        {
            var center = (word.Top + word.Bottom) / 2;
            var last = lines.Count > 0 ? lines[^1] : null;

            if (last is not null && last.Page == word.Page && Math.Abs(last.Center - center) <= LineTolerance)
                last.Words.Add(word);
            else
                lines.Add(new Line(word.Page, center, [word]));
        }

        foreach (var line in lines)
            line.Words.Sort((a, b) => a.Left.CompareTo(b.Left));

        return lines;
    }

    private static (DateOnly? Start, DateOnly? End) FindPeriod(IEnumerable<Line> headerLines, List<LayoutRow> rows)
    {
        var dates = headerLines
            .SelectMany(l => l.Words)
            .Select(w => ParseDate(w.Text))
            .Where(d => d is not null)
            .Select(d => d!.Value)
            .ToList();

        if (dates.Count == 0)
            dates = rows.Select(r => r.Date).ToList();

        return dates.Count == 0 ? (null, null) : (dates.Min(), dates.Max());
    }

    private static string FindCurrency(List<Line> lines, int firstHeaderPage, double firstHeaderCenter)
    {
        var currency = lines
            .Where(l => l.Page < firstHeaderPage || (l.Page == firstHeaderPage && l.Center < firstHeaderCenter))
            .SelectMany(l => l.Words)
            .Select(w => w.Text.Trim().ToUpperInvariant())
            .FirstOrDefault(KnownCurrencies.Contains);

        return currency ?? "EUR";
    }

    // Lower case with diacritics removed, so "Početno stanje" and "Pocetno stanje" compare equal.
    private static string Normalize(string text)
    {
        var builder = new StringBuilder();

        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return builder.ToString().ToLowerInvariant();
    }
}
