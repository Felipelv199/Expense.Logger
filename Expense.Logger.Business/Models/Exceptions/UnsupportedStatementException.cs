namespace Expense.Logger.Business.Models.Exceptions;

/// <summary>A statement that cannot be parsed: no parser for the bank, or an unrecognised layout.</summary>
public class UnsupportedStatementException(
    string description = "The statement is not from a supported bank or its layout is not recognised")
    : InvalidDataException("Unsupported statement", "file", description) { }
