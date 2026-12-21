namespace Expense.Logger.Business.Models.Exceptions;

/// <summary>The uploaded file is empty, not a PDF, encrypted or unreadable.</summary>
public class InvalidStatementFileException(string description)
    : InvalidDataException("Invalid statement file", "file", description) { }
