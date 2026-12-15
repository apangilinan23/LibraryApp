# Docker database

The Docker setup runs SQL Server and a one-off EF Core migration job. The Angular client, HTTP API, and gRPC service still run locally.

## Prerequisites

Install Docker Desktop with Linux containers, the .NET 10 SDK, and Node.js/npm. Start Docker Desktop and open a PowerShell terminal at the repository root. SQL Server containers require an x64 host and sufficient Docker memory.

## Set up the database

Choose a local SQL Server `sa` password of at least eight characters using at least three of uppercase letters, lowercase letters, digits, and symbols. For this setup, do not use semicolons or single or double quotes in the password. Enter it when prompted; do not commit it to the repository.

```powershell
$password = Read-Host 'SQL Server sa password' -AsSecureString
$env:LIBRARYAPP_SQL_PASSWORD = [System.Net.NetworkCredential]::new('', $password).Password
docker compose run --rm --build migrate
```

This starts SQL Server, waits until it is ready, and creates or updates the `LibraryApp` database using the EF Core migrations. Run it again after migrations change. SQL Server listens only on `127.0.0.1:11433` and persists its data in a Docker volume. To use another host port, set `$env:LIBRARYAPP_SQL_PORT` before starting Docker and substitute that port in the connection strings below.

Configure the locally running service to connect to the container (the Development environment loads user secrets):

```powershell
$connection = "Server=127.0.0.1,11433;Database=LibraryApp;User Id=sa;Password=$env:LIBRARYAPP_SQL_PASSWORD;Encrypt=True;TrustServerCertificate=True"
dotnet user-secrets set 'ConnectionStrings:LibraryApp' $connection --project .\LibraryApp.Service\LibraryApp.Service.csproj
```

User secrets are stored outside the repository but are not encrypted; use this setup only for local development. The persisted SQL Server password is set when the volume is first created: changing the environment variable later does not change the existing database password.

To stop SQL Server without deleting its data:

```powershell
docker compose stop sqlserver
```

## Run database tests

Integration and system tests require a reachable SQL Server and permission to create and drop databases. To use the Docker database, set the following in the same terminal before running the tests (use your configured host port if different):

```powershell
$env:LIBRARYAPP_TEST_SQLSERVER = "Server=127.0.0.1,11433;User Id=sa;Password=$env:LIBRARYAPP_SQL_PASSWORD;Encrypt=True;TrustServerCertificate=True"
dotnet test .\LibraryApp.Tests\LibraryApp.Tests.csproj --filter "Category=Integration|Category=System"
```

Each test database has a generated name beginning with `LibraryApp_Test_`; the suite only creates, migrates, and drops its own database. Tests fail explicitly if SQL Server is unavailable. See the [main README](../README.md) for running the application and all tests.
