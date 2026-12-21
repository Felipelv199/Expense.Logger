using Expense.Logger.Business.Helpers;
using Expense.Logger.Business.Interfaces;
using Expense.Logger.Business.Mappers;
using Expense.Logger.Business.Models.Exceptions;
using Expense.Logger.Business.Models.Import;
using Expense.Logger.Business.Models.Transaction;
using Expense.Logger.Business.Validators;
using Expense.Logger.Data.ExpenseLoggerDB.Interfaces;
using Expense.Logger.Data.PDFReader.Interfaces;
using Expense.Logger.Data.PDFReader.Models;
using InvalidDataException = Expense.Logger.Business.Models.Exceptions.InvalidDataException;

namespace Expense.Logger.Business.Implementations;

public class ImportHandler(
    IBanksRepository banksRepository,
    IBankAccountsRepository bankAccountsRepository,
    IStatementFileReader statementFileReader,
    IEnumerable<IStatementParser> statementParsers) : IImportsHandler
{
    public async Task<StatementPreview> PreviewAsync(byte[] file, long bankId, long bankAccountId)
    {
        var bank = (await banksRepository.Find(bankId))?.ToBusinessModel()
            ?? throw new BankNotFound(bankId);

        var bankAccount = await bankAccountsRepository.Find(bankAccountId)
            ?? throw new BankAccountNotFound(bankAccountId);

        if (bankAccount.BankId != bankId)
            throw new BankAccountNotInBank(bankAccountId, bankId);

        var statement = ParseStatement(file, bank.Name);
        var balanceCheck = BalanceChecker.Check(statement);

        return new StatementPreview
        {
            Bank = bank.Name,
            BankId = bankId,
            BankAccountId = bankAccountId,
            Currency = statement.Currency,
            PeriodStart = statement.PeriodStart,
            PeriodEnd = statement.PeriodEnd,
            OpeningBalance = statement.OpeningBalance,
            ClosingBalance = statement.ClosingBalance,
            Reconciled = balanceCheck.Reconciled,
            Rows = statement.Rows
                .Select((row, index) => BuildPreviewRow(row, bankAccount.Name, balanceCheck.RowIssues.GetValueOrDefault(index)))
                .ToList()
        };
    }

    private ParsedStatement ParseStatement(byte[] file, string bankName)
    {
        var parser = statementParsers.FirstOrDefault(p => p.BankName.Equals(bankName, StringComparison.OrdinalIgnoreCase))
            ?? throw new UnsupportedStatementException($"Statements from bank {bankName} are not supported");

        IReadOnlyList<StatementWord> words;

        try
        {
            words = statementFileReader.ReadWords(file);
        }
        catch (StatementFileException exception)
        {
            throw new InvalidStatementFileException(exception.Message);
        }

        if (!parser.CanParse(words))
            throw new StatementBankMismatch(bankName);

        return parser.Parse(words);
    }

    private static StatementPreviewRow BuildPreviewRow(StatementRow row, string accountName, string balanceIssue)
    {
        var type = StatementTypeRules.Classify(row);
        var issues = new List<string>();

        try
        {
            TransactionValidators.ValidateTransactionCreate(new TransactionCreate
            {
                Name = row.Name,
                Description = row.Description,
                Amount = row.Amount,
                Date = row.Date.ToDateTime(TimeOnly.MinValue),
                Type = type
            });
        }
        catch (InvalidDataException exception)
        {
            issues.Add(exception.Details.Description);
        }

        if (balanceIssue is not null)
            issues.Add(balanceIssue);

        return new StatementPreviewRow
        {
            Date = row.Date,
            Amount = row.Amount,
            Type = type,
            Name = row.Name,
            Description = row.Description,
            Reference = row.Reference,
            Account = accountName,
            AccountDestiny = null,
            Status = issues.Count == 0 ? StatementRowStatus.New : StatementRowStatus.Invalid,
            Issues = issues
        };
    }
}
