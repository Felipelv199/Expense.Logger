namespace Expense.Logger.Business.Models.Exceptions;

/// <summary>The parser for the selected bank does not recognise the statement.</summary>
public class StatementBankMismatch(string bankName)
    : InvalidDataException("Statement does not match the bank", "file", $"The statement is not from bank {bankName}") { }
