# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Full-stack expense tracking app: ASP.NET Core 10.0 Web API + React 19 / TypeScript frontend.

## Commands

### Backend

```powershell
# Run API (from Expense.Logger.Api/)
dotnet run

# EF Core migrations (run from Expense.Logger.Api/ — targets Expense.Logger.Data)
dotnet ef migrations add <MigrationName> --project ..\Expense.Logger.Data
dotnet ef database update --project ..\Expense.Logger.Data
dotnet ef database drop --project ..\Expense.Logger.Data
```

### Frontend (expense.logger.client/)

```bash
npm run dev      # Vite dev server (proxies API calls to backend)
npm run build    # tsc + Vite build
npm run lint     # ESLint
npm run preview  # Preview production build
```

### Docker (repo root)

```powershell
docker build --platform linux/arm64 -t expense-logger-api .   # API only, publishes with -p:IncludeClient=false
```

### Dev Environment

- Backend: `https://localhost:7232` / `http://localhost:5298`
- Frontend dev server: `https://localhost:60193` (SPA proxy forwards to backend)
- The API uses `SpaProxy` in development — start backend first, then `npm run dev`

## Architecture

Three-tier layered architecture across C# projects (plus `Expense.Logger.Tests`, xUnit, run with `dotnet test`):

### Expense.Logger.Api (Presentation)
- **Controllers/** — thin HTTP handlers; delegate to business layer via injected handler interfaces
- **Filters/HttpResponseExceptionFilter.cs** — global exception filter; converts business exceptions to `ErrorResponse` JSON
- **Filters/ApiKeyFilter.cs** — global authorization filter; every controller needs the `X-Api-Key` header to match `ApiKey:Value` (no default, startup fails without it; `ApiKey__Value` as an environment variable). Endpoints mapped outside MVC (`/health`) are not covered
- **Mappers/ExceptionMappers.cs** — maps exception types to HTTP status codes
- **Program.cs** — DI wiring for all layers

### Expense.Logger.Business (Domain/Application)
- **Implementations/TransactionHandler.cs** + **TransactionHandler.Rules.cs** — main business logic split: operations in one file, validation rules in a partial class
- **Validators/** — called from handler rules before persistence
- **Mappers/** — extension methods (`ToBusinessModel`, `ToDataModel`, `ToFilter`, `ToPagination`) converting between business DTOs and data entities
- **Models/** — business-layer DTOs: `Transaction`, `TransactionCreate`, `TransactionUpdate`, `TransactionQuery`, `ResponseItemsPaged<T>`, custom exceptions
- **Helpers/PaginationHelper.cs** — offset/limit pagination utilities

### Expense.Logger.Data (Infrastructure)
- **ExpenseLoggerDbContext.cs** — EF Core context, MySQL, uses `IDbContextFactory` for pooled connections
- **Models/** — EF Core entities: `Transactions`, `Categories`, `BankAccounts`, `Banks`; all extend `BaseDataModel` (audit fields `CreatedAt`, `UpdatedAt`)
- **Implementations/** — repositories implementing interfaces; filtering via `TransactionsFilter` / `Pagination` data models

### Frontend (expense.logger.client/)
- React 19 + TypeScript; Vite build; ESLint flat config
- `vite.config.ts` proxies `/transactions` (and other API paths) to the backend during dev
- Currently template/placeholder — actual expense UI not yet built

## Key Patterns

- **Mapper extension methods**: conversions between layers live in `Mappers/` as static extension methods, not in constructors or handlers
- **Partial classes for rules**: `TransactionHandler.Rules.cs` is a partial of `TransactionHandler.cs`; keep validation logic there
- **Global exception filter**: throw business exceptions in the handler; `HttpResponseExceptionFilter` + `ExceptionMappers` handle the HTTP translation — no try/catch in controllers
- **Repository interfaces in Data layer**: `ITransactionsRepository`, `ICatgoriesRepository` are defined in `Expense.Logger.Data` and injected into the business layer
- **`TransactionType` enum**: `Expense = 0`, `Income = 1`, `Transfer = 2`
- **Code style**: file-scoped namespaces, primary constructors — enforced by `.editorconfig`

## Import preview

`POST /imports/preview` (`ImportsController` -> `ImportHandler`): takes `file`, `bankId` and `bankAccountId`; the account must belong to the bank (`bank_accounts.BankId`, nullable). The `IStatementParser` whose `BankId` equals the bank's id is the only one tried. Parser bank ids come from the `BankIds` settings section (`BankIdOptions`), one property per bank, with no default (`BankIds__Otp` as an environment variable). PDF read by `Expense.Logger.Data/PDFReader` (PdfPig, words with positions), parsed by that parser (`OtpStatementParser`, layout in `Helpers/StatementLayout`), balance-checked, typed and validated per row. Nothing is persisted.

## Signed amounts

Expenses are negative, income positive, transfers signed by direction; `TransactionValidators.ValidateAmountSign` enforces it. `minAmount`/`maxAmount` filters compare the absolute value.

## Database

MySQL via `MySql.EntityFrameworkCore`. Connection string name: `ExpenseLoggerDatabase` (configured in `appsettings.json`). Database code lives in `Expense.Logger.Data/ExpenseLoggerDB/` (namespace `Expense.Logger.Data.ExpenseLoggerDB.*`); migrations in `ExpenseLoggerDB/Migrations/`.

## What's Not Yet Implemented

`GetByIdAsync`, `UpdateAsync`, and `DeleteAsync` on the repository/handler/controller — marked `NotImplementedException`.
