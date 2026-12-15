# LibraryApp

A simple library management app built with .NET, Angular, and SQL featuring a RESTful API that communicates with an internal gRPC backend.

## Architecture

- **libraryapp.client**: Angular web app; sends REST requests to the API.
- **LibraryApp.Server**: ASP.NET Core HTTP API and Swagger; forwards requests to the service.
- **LibraryApp.Service**: Contains gRPC host, business logic, and SQL Server persistence.
- **LibraryApp.Contracts**: shared protobuf and gRPC contracts.
- **LibraryApp.Tests**: unit tests.

```text
Angular client -> HTTP API -> gRPC service -> business logic -> SQL Server
```

## Setup (Did not go with docker to avoid additional env changes for a small app/db)
1. Install the .NET 10 SDK, Node.js/npm, and SQL Server if not yet installed.
2. Open Visual Studio Insiders / VS Code. In this setup, I have primarily used Visual Studio Insiders.
   - Your solution should look look like this
   - <img width="640" height="629" alt="image" src="https://github.com/user-attachments/assets/a677bbba-6f71-4544-9efa-4af7afccac3c" />
   - If your solution looks like the following, just double click on LibraryApp.slnx to load the actual solution
   - <img width="447" height="311" alt="Screenshot 2026-12-14 094623" src="https://github.com/user-attachments/assets/a9d1b65b-3188-4abb-a0c5-7e4d4491c286" />

4. Set the `LibraryApp` connection string in `LibraryApp.Service\appsettings.json` to your SQL Server instance.

5. From the repository root, open a terminal or use VS' built in terminal and create the database and install the client dependencies. Please run these one by one.

```powershell
dotnet tool restore
dotnet restore .\LibraryApp.Service\LibraryApp.Service.csproj
dotnet ef database update --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj
Push-Location .\libraryapp.client
npm install
Pop-Location
```

5. Database migrations are not applied automatically at startup. To load optional demo data after creating the database:

```powershell
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj -- --seed
```

## Run

6. In Visual Studio, right click your solution then properties. In **Configure Startup Projects**, select **Multiple startup projects** and set:

| Project | Action |
| --- | --- |
| LibraryApp.Service | Start |
| LibraryApp.Server | Start |
| libraryapp.client | Start |
| LibraryApp.Contracts | None |
| LibraryApp.Tests | None |
| WarmUp | None |

Hit **F5**. Client should reside in <https://127.0.0.1:58844> and Swagger at <https://localhost:7294/swagger> while gRPC service is in <https://localhost:5196>. Trust the local HTTPS development certificate if prompted:
```powershell
dotnet dev-certs https --trust
```

- <img width="1267" height="948" alt="image" src="https://github.com/user-attachments/assets/39173562-4067-48d2-a2b2-2d7b173a69fa" />
- If you encounter errors on the landing page, just try to refresh and make sure gRPC and server applications are up.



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

## Other notes
- The WarmUp exercise is also included in the solution as a Windows Form application.


See [libraryapp.client/README.md](./libraryapp.client/README.md) for client details.
