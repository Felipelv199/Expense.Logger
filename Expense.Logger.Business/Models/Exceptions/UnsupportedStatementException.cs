namespace Expense.Logger.Business.Models.Exceptions;

/// <summary>A readable PDF that no statement parser recognises.</summary>
public class UnsupportedStatementException()
    : InvalidDataException("Unsupported statement", "file", "The statement is not from a supported bank or its layout is not recognised") { }
