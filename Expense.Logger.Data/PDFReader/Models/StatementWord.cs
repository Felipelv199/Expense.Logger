namespace Expense.Logger.Data.PDFReader.Models;

/// <summary>
/// A word read from a statement page. Coordinates are in points, top-down:
/// <see cref="Top"/> grows towards the bottom of the page.
/// </summary>
public record StatementWord(string Text, double Left, double Right, double Top, double Bottom, int Page);
