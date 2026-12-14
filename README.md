# LibraryApp

A library management app with an Angular client, an HTTP API, and a gRPC service.

## Architecture

- **libraryapp.client**: Angular web app; sends REST requests to the API.
- **LibraryApp.Server**: ASP.NET Core HTTP API and Swagger; forwards requests to the service.
- **LibraryApp.Service**: gRPC host containing business logic and SQL Server persistence.
- **LibraryApp.Contracts**: shared protobuf and gRPC contracts.
- **LibraryApp.Tests**: unit tests.

```text
Angular client -> HTTP API -> gRPC service -> business logic -> SQL Server
```

## Setup

Install the .NET 10 SDK, Node.js/npm, and SQL Server. Set the `LibraryApp` connection string in `LibraryApp.Service\appsettings.json` to your SQL Server instance.

From the repository root, create the database and install the client dependencies:

```powershell
dotnet tool restore
dotnet ef database update --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj
Push-Location .\libraryapp.client
npm install
Pop-Location
```

Database migrations are not applied automatically at startup. To load optional demo data after creating the database:

```powershell
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj -- --seed
```

## Run

Open `LibraryApp.slnx` in Visual Studio and press **F5**. The startup profile starts **LibraryApp.Service**, **LibraryApp.Server**, and **libraryapp.client**. The client opens at <https://127.0.0.1:58844>; Swagger is at <https://localhost:7294/swagger>. Trust the local HTTPS development certificate if prompted:

```powershell
dotnet dev-certs https --trust
```

Alternatively, run each project in a separate terminal from the repository root.

```powershell
# gRPC service
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj
```

```powershell
# HTTP API
dotnet run --project .\LibraryApp.Server\LibraryApp.Server.csproj --launch-profile https
```

```powershell
# Angular client
Push-Location .\libraryapp.client
npm start
Pop-Location
```

## Test

```powershell
dotnet test .\LibraryApp.Tests\LibraryApp.Tests.csproj
```

See [libraryapp.client/README.md](./libraryapp.client/README.md) for client details.
