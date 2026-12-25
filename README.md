# Expense.Logger

[![Build](https://github.com/Felipelv199/Expense.Logger/actions/workflows/build.yml/badge.svg)](https://github.com/Felipelv199/Expense.Logger/actions/workflows/build.yml)

A personal expense tracker. The goal is to record income, expenses and transfers, organise them by category and bank account, and eventually keep spending inside a user-defined budget.

This repository is the current version: an ASP.NET Core (.NET 10) Web API with a layered architecture, plus a Vite + React client that is not built yet. It is a work in progress; see [Status](#status-and-roadmap) for what exists today.

## Architecture

The solution (`Expense.Logger.slnx`) is split into three C# projects and one front-end project:

| Project | Responsibility |
| --- | --- |
| `Expense.Logger.Api` | ASP.NET Core controllers (thin HTTP handlers), a global exception filter that turns business exceptions into consistent JSON error responses, and DI wiring in `Program.cs`. |
| `Expense.Logger.Business` | Handlers with the application logic, validators, business models and custom exceptions, and extension-method mappers between business models and data entities. |
| `Expense.Logger.Data` | `ExpenseLoggerDB/`: EF Core `DbContext` on the MySQL provider (`MySql.EntityFrameworkCore`), entities (`Transactions`, `Categories`, `BankAccounts`, `Banks`), repositories and migrations. `PDFReader/`: reads a PDF statement into words with positions (PdfPig). |
| `Expense.Logger.Tests` | xUnit tests, run in CI. Statement fixtures are synthetic PDFs built in the tests. |
| `expense.logger.client` | Vite + React + TypeScript client. Currently still the project template. |

A bank has many accounts and an account has at most one bank: `bank_accounts.BankId` is optional and is cleared when the bank is deleted.

Requests flow `Controller → Handler (validation + rules) → Repository → MySQL`. Controllers contain no try/catch; handlers throw business exceptions and the exception filter maps them to HTTP status codes (`404` for a missing transaction, `400` for invalid input or an unknown category).

## API

Every endpoint except `/health` needs the API key in the `X-Api-Key` header and returns `401` without it (see [Configure the API key](#4-configure-the-api-key)).

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/transactions` | Create a transaction. Body: `name`, `amount`, `date`, `type` (`Expense`, `Income` or `Transfer`), optional `description` and `categoryId`. The date cannot be in the future and the category must exist. See [Signed amounts](#signed-amounts). |
| `GET` | `/transactions/{id}` | Get one transaction, including its category and bank account. Returns `404` if it does not exist. |
| `GET` | `/transactions` | List transactions, paged and filtered. |
| `GET` | `/health` | Returns `200` while the API is running. It does not check the database. |
| `POST` | `/imports/preview` | Upload an OTP banka PDF statement (multipart: `file`, `bankId`, `bankAccountId`) and get the parsed rows back. Nothing is saved. See [Import preview](#import-preview). |

Query parameters for `GET /transactions`:

- `pageNumber` (default `1`) and `pageSize` (default `10`)
- `startDate`, `endDate`
- `minAmount`, `maxAmount` (compared against the absolute value of the amount)
- `type`
- `search` (matches name or description)

### Signed amounts

Amounts are signed: expenses are negative, income is positive, and transfers are signed by direction (out is negative, in is positive). `POST /transactions` rejects a wrong sign (or a zero amount) with a `400` and a field error on `amount`.

### Import preview

`POST /imports/preview` takes a multipart form with `file` (the PDF), `bankId` and `bankAccountId` (an account of that bank), all required. The statement is processed in memory only and nothing is written to disk or the database.

The bank and the account are checked first. The parser is then chosen by the bank's id and only that one is tried. The only supported bank is OTP banka, whose id is read from the `BankIds:Otp` setting (see [Running locally](#running-locally)). There are no bank endpoints yet, so add the bank to the database and assign it to your accounts, for example:

```sql
INSERT INTO banks (Name, CreatedAt, UpdatedAt) VALUES ('OTP banka', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6));
UPDATE bank_accounts SET BankId = LAST_INSERT_ID() WHERE BankAccountId = <id>;
```

The response has the bank, `bankId`, `bankAccountId`, currency, period, opening and closing balance, a `reconciled` flag and the rows. Each row has `date`, signed `amount`, `type` (`Expense`, `Income` or `Transfer`), `name`, a cleaned `description`, the bank's `reference`, `account` (the name of the chosen bank account), `accountDestiny` (always `null` for now), a `status` (`new` or `invalid`) and `issues`.

- Money out is an `Expense`, money in is `Income`; card top-ups to Revolut and ATM withdrawals are `Transfer` (out).
- The balance is checked per row and for the whole statement. A mismatch still returns `200` with `reconciled: false` and the row where it breaks marked `invalid`.
- IBANs, card numbers and authorization codes are removed from the output.
- These return `400` with an error response: an unknown `bankId` or `bankAccountId`; an account of another bank or of none; a bank with no parser; an empty, non-PDF or encrypted file; and a statement that is not from the selected bank.

## Running locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- MySQL 8 (or compatible) running locally
- Node.js and npm (the API starts the Vite dev server through the SPA proxy)
- The EF Core CLI: `dotnet tool install --global dotnet-ef`

### 1. Configure the connection string

The connection string is not stored in the repository; `appsettings.json` only has an empty placeholder. For development, store it with .NET user secrets:

```bash
cd Expense.Logger.Api
dotnet user-secrets set "ConnectionStrings:ExpenseLoggerDatabase" "server=localhost;database=ExpenseLoggerDB;user=<user>;password=<password>"
```

Outside development (or instead of user secrets), set the environment variable `ConnectionStrings__ExpenseLoggerDatabase`. The API refuses to start if neither is set.

### 2. Create the database

```bash
cd Expense.Logger.Api
dotnet ef database update --project ../Expense.Logger.Data
```

More on migrations in [DatabaseMigrations.md](DatabaseMigrations.md).

### 3. Configure the bank ids

Every bank with a statement parser needs its id from the `banks` table. Add the bank as shown in [Import preview](#import-preview), then set its id:

```bash
cd Expense.Logger.Api
dotnet user-secrets set "BankIds:Otp" <id>
```

Outside development, set the environment variable `BankIds__Otp`. There is no default, and the API refuses to start without one.

### 4. Configure the API key

Choose a random key of at least 32 characters (for example with `openssl rand -hex 32`) and set it:

```bash
cd Expense.Logger.Api
dotnet user-secrets set "ApiKey:Value" "<key>"
```

Outside development, set the environment variable `ApiKey__Value`. Never put the key in `appsettings.json`. There is no default, and the API refuses to start without one.

### 5. Run

```bash
cd expense.logger.client
npm install
```

```bash
cd Expense.Logger.Api
dotnet run
```

The API listens on `https://localhost:7232` / `http://localhost:5298`; the client dev server runs on `https://localhost:60193`. In development the OpenAPI document is served at `/openapi/v1.json`.

## Running with Docker

The image contains only the API. Build it from the repository root; `linux/arm64` can also be built on an x64 machine:

```bash
docker build --platform linux/arm64 -t expense-logger-api .
```

To run it on an x64 machine, build with `--platform linux/amd64` instead.

All configuration comes from environment variables, and the API refuses to start if one is missing:

| Variable | Value |
| --- | --- |
| `ConnectionStrings__ExpenseLoggerDatabase` | MySQL connection string |
| `BankIds__Otp` | Id of OTP banka in the `banks` table |
| `ApiKey__Value` | API key, at least 32 characters |

Put them in a file outside the repository, one `NAME=value` per line without quotes, and run:

```bash
docker run --env-file <path-to-env-file> -p 127.0.0.1:8080:8080 expense-logger-api
curl http://localhost:8080/health
```

- The container serves plain HTTP on port 8080 and expects a reverse proxy to handle HTTPS. It trusts `X-Forwarded-*` headers from any sender (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`), so never expose port 8080 publicly; only the proxy should reach it.
- The API does not apply migrations when it starts. Run the image once with `--migrate` to apply them and exit:

```bash
docker run --rm --env-file <path-to-env-file> expense-logger-api --migrate
```

## Deployment

Every push to `main` runs [build.yml](.github/workflows/build.yml): build and test, push the x64 image to GHCR tagged with the commit, then deploy through the `production` environment. The deploy job calls [deploy.sh](deploy/deploy.sh) on the EC2 instance through AWS Systems Manager (SSM), which:

1. Reads the settings from Parameter Store and pulls the image.
2. Applies the migrations. If this or the previous step fails, the running API is left as it is.
3. Replaces the API container. The API is down for a few seconds.
4. Checks `/health`, and starts the previous image again if it fails. The database is not rolled back.

Workflow logs are public, so they only show the deployment status. The full output is in the SSM console, under Run Command.

### One-time setup

**Parameter Store** (in `us-east-2`, the region set in `deploy.sh`)

Create one `SecureString` parameter, with the default AWS key, for each variable from [Running with Docker](#running-with-docker):

- `/expense-logger/ConnectionStrings__ExpenseLoggerDatabase`
- `/expense-logger/BankIds__Otp`: use `1` for a new database (see [First deployment](#first-deployment))
- `/expense-logger/ApiKey__Value`

A changed value takes effect on the next deployment.

**EC2 instance** (x64, with Docker, curl, the AWS CLI and the SSM agent)

- Attach an instance role with the `AmazonSSMManagedInstanceCore` policy. It also lets the instance read the parameters.
- Install the script. Repeat this when `deploy.sh` changes, because deployments do not update it:

```bash
curl -fsSL https://raw.githubusercontent.com/Felipelv199/Expense.Logger/main/deploy/deploy.sh -o /tmp/deploy.sh
sudo install -D -m 755 /tmp/deploy.sh /opt/expense-logger/deploy.sh
```

**RDS**: allow port 3306 only from the security group of the instance.

**AWS IAM**

- Add the OIDC provider `token.actions.githubusercontent.com` with audience `sts.amazonaws.com`.
- Create a role that only `repo:Felipelv199/Expense.Logger:environment:production` can assume, allowed to call `ssm:SendCommand` on the instance and the `AWS-RunShellScript` document, and `ssm:GetCommandInvocation`.

**GitHub**

- Create the `production` environment, limited to `main` and with a required reviewer.
- Add the secrets `AWS_DEPLOY_ROLE_ARN` and `EC2_INSTANCE_ID`, and the variable `AWS_REGION`.
- After the first image is pushed, make the GHCR package public so the instance can pull it.

### First deployment

The API needs `BankIds__Otp` to start, but the bank only exists after the first migration. In a new database the first bank gets id `1`, so set the parameter to `1`, approve the deployment, and then insert the bank as shown in [Import preview](#import-preview). If it gets another id, update the parameter and deploy again.

## Status and roadmap

Done:

- Create, get by id, and paged/filtered listing of transactions
- OTP banka statement import preview
- Automated tests (xUnit) in CI
- Validation and consistent error responses
- EF Core schema and migrations for transactions, categories, bank accounts and banks
- CI build on GitHub Actions
- Docker image for the API, protected by an API key
- Deployment workflow for EC2

Not done yet:

- Update and delete transactions (`UpdateAsync` / `DeleteAsync` still throw `NotImplementedException`)
- Endpoints for categories, bank accounts and banks
- Budgets
- The React UI
- User authentication (the API key is a stopgap)

## History

This is a rewrite. The first version was an Express + MySQL API using raw SQL ([expense-logger-api](https://github.com/Felipelv199/expense-logger-api)) with a Next.js front end ([expense-logger-web](https://github.com/Felipelv199/expense-logger-web)). This version moves the back end to .NET with a layered architecture and EF Core migrations.

## License

[MIT](LICENSE)
