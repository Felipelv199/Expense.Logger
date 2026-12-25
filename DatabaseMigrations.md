# How to manage database migrations?

To manage database migrations effectively, you can follow these steps:

## To create a new migration:

After making changes to your data model or models, you can create a new migration using the following command in your terminal:

```powershell
cd ./Expense.Logger.Api ; dotnet ef migrations add <MigrationName> --project ..\Expense.Logger.Data --output-dir ExpenseLoggerDB/Migrations
```

This command will generate a new migration file to `ExpenseLoggerDB/Migrations` in the specified project directory (`Expense.Logger.Data` in this case).

## To apply migrations to the database:

After creating the migration, you can apply it to your database using the following command:

```powershell
cd ./Expense.Logger.Api ; dotnet ef database update --project ..\Expense.Logger.Data
```

This command will update your database schema to match the changes defined in your migration files.

The Docker image applies them without the SDK when it is run with `--migrate`. It only needs the connection string, and it exits when it is done:

```bash
docker run --rm --env-file <path-to-env-file> expense-logger-api --migrate
```

Deployments do this before replacing the API (see [Deployment](README.md#deployment)). A failed deployment goes back to the previous image but not to the previous schema, so each migration must keep working with the previous version of the API. For example, add a column in one release and drop the old one in a later release.

## To remove migrations from the database:

You can remove the migration changes from your database using the following command:

```powershell
cd ./Expense.Logger.Api ; dotnet ef database drop
```

This command will remove your database tables and schemas changes.