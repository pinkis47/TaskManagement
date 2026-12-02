# Task Management

A full-stack task manager built as a .NET 8 Clean Architecture solution with an ASP.NET Core API, SQL Server/LocalDB, JWT authentication, EF Core, and a React + TypeScript frontend.

## Quick start (Windows, from a fresh clone)

### 1. Install prerequisites

Install the .NET 8 SDK, Node.js 20.19+ (or 22.12+) with npm, and SQL Server LocalDB (included with Visual Studio). Verify the commands are available:

```powershell
dotnet --list-sdks
node --version
npm --version
sqllocaldb info
```

If `sqllocaldb` is not available, install SQL Server Express LocalDB or configure a reachable SQL Server connection string as described below.

### 2. Clone and build

In PowerShell, clone this repository and enter its folder:

```powershell
git clone https://github.com/pinkis47/TaskManagement.git
Set-Location TaskManagement
dotnet restore TaskManagement.sln
dotnet build TaskManagement.sln
cd frontend
npm ci
npm run build
cd ..
```

### 3. Start the API

In the first PowerShell terminal, from the solution root, initialize User Secrets once per clone. If `dotnet user-secrets init` says a secret ID is already configured, skip that command. Generate a private signing key and save it outside the repository:

```powershell
dotnet user-secrets init --project TaskManagement.Api
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:SigningKey" $jwtKey --project TaskManagement.Api
Remove-Variable bytes, jwtKey
```

Then start the API:

```powershell
dotnet run --project TaskManagement.Api --launch-profile https
```

In Development, the API applies migrations and seeds an empty database because both options are explicitly enabled in `appsettings.Development.json`. Demo seeding is never run by Production. The API is at `https://localhost:7077` and Swagger is at `https://localhost:7077/swagger`.

### 4. Start the frontend

Keep the API running. Open a second PowerShell terminal, change to the cloned repository's `frontend` folder, and run:

If you cloned into `$HOME\source\repos\TaskManagement`, run:

```powershell
Set-Location "$HOME\source\repos\TaskManagement\frontend"
Copy-Item .env.example .env
npm ci
npm run dev
```

If you cloned the repository somewhere else, change the path in `Set-Location` to that clone's `frontend` folder.

Open **http://localhost:5173** and sign in with the demo credentials:

- **Email:** `demo@taskapp.com`
- **Password:** `Demo123!`

If HTTPS shows an untrusted development-certificate warning, run `dotnet dev-certs https --trust` and restart the API. If `.env` already exists, skip `Copy-Item`. The frontend defaults to `https://localhost:7077/api`; for another API address, set `VITE_API_URL` in `frontend/.env` and restart Vite.

## Architecture

Dependencies point inward. The Domain has no infrastructure or web dependencies; Application owns use cases, DTOs, validation, mapping, and repository/security contracts; Infrastructure implements persistence and security; the API composes the layers and exposes HTTP endpoints.

```text
TaskManagement/
├── TaskManagement.sln
├── TaskManagement.Domain/
│   ├── Entities/                 AppUser, TaskItem
│   ├── Enums/                    TaskStatus
│   └── Exceptions/               NotFoundException, ConflictException
├── TaskManagement.Application/
│   ├── DTOs/                     Requests, responses, ApiResponse<T>
│   ├── Interfaces/               Services, repositories, password/token services
│   ├── Mapping/                  AutoMapper profile
│   ├── Services/                 TaskService, UserService
│   └── Validators/               FluentValidation rules
├── TaskManagement.Infrastructure/
│   ├── Persistence/              DbContext, repositories, seeder, migrations
│   ├── Security/                 PBKDF2 password hashing and JWT issuance
│   └── DependencyInjection.cs
├── TaskManagement.Api/
│   ├── Controllers/              Auth, Users, Tasks
│   ├── Middleware/               Global exception handling
│   ├── Program.cs                DI, JWT, Swagger, CORS, startup migration/seed
│   └── appsettings*.json
├── TaskManagement.Tests/          xUnit domain, application, repository, API tests
└── frontend/
	└── src/                       API client, auth, routes, forms, dashboard
```

The repository interfaces live in Application and Infrastructure provides EF Core implementations. Every task query is scoped by the authenticated user's ID, including reads, updates, and deletes. Task lists use stable, user-scoped pagination (maximum page size 100), and due dates are calendar dates (`DateOnly`/SQL `date`). Passwords are hashed using PBKDF2-HMAC-SHA256 with a per-password random salt; JWT validation checks issuer, audience, signature, lifetime, and the HMAC-SHA256 algorithm. The SPA keeps its access token in memory rather than persistent browser storage, so a page reload requires signing in again. Authentication endpoints have a per-IP limit of ten requests per minute.

## Requirements

- Windows with the .NET 8 SDK (`dotnet --list-sdks` should list an 8.0 SDK).
- Node.js 20.19+ or 22.12+, and npm (`node --version`, `npm --version`).
- SQL Server LocalDB, included with Visual Studio, or another reachable SQL Server instance.
- Internet access for the initial NuGet and npm dependency restore.

## Build the application

Run these commands from the solution root, `C:\Users\<your-user>\source\repos\TaskManagement`:

```powershell
# Restore and compile the API, architecture projects, and tests.
dotnet restore TaskManagement.sln
dotnet build TaskManagement.sln

# Install frontend packages and create its production build.
cd frontend
npm install
npm run build
cd ..
```

Successful `dotnet build` and `npm run build` commands confirm that both halves compile. To run the application locally, keep the API and frontend running in separate terminals as shown below.

## Run the backend

From the solution root, configure the JWT signing key once. Use the secure User Secrets setup in the [Quick start](#quick-start-windows-from-a-fresh-clone) above. User Secrets stores the key outside the repository. If User Secrets is already initialized, skip `dotnet user-secrets init`.

Then start the API:

```powershell
dotnet run --project TaskManagement.Api --launch-profile https
```

In Development, startup applies pending migrations only when `Database:ApplyMigrationsAtStartup` is enabled (enabled in the checked-in Development settings) and seeds the documented demo account only when `DemoSeed:Enabled` is enabled (also Development-only). Production never runs migrations or demo seeding at API startup; deploy schema changes through a controlled migration step. By default, local development uses the LocalDB database `TaskManagementDb`; Swagger is at `https://localhost:7077/swagger`. If HTTPS reports an untrusted development certificate, trust it once with `dotnet dev-certs https --trust` and restart the API.

For a different SQL Server, set the `ConnectionStrings:TaskManagement` user-secret before starting the API:

```powershell
dotnet user-secrets set "ConnectionStrings:TaskManagement" "<your SQL Server connection string>" --project TaskManagement.Api
```

Never put a production JWT signing key in checked-in settings. Set `Jwt__SigningKey`, `Jwt__Issuer`, and `Jwt__Audience` using the deployment environment or secret store. `appsettings.Testing.json` contains a test-only key for the isolated integration-test host.

### Demo credentials and seed data

**Email:** `demo@taskapp.com`

**Password:** `Demo123!`

On an empty database, Development startup seeds this user and five example tasks when `DemoSeed:Enabled` is true in `appsettings.Development.json`. The password is hashed before storage. Seeding is not run in Testing or Production; if you already registered a user, the demo account is not added to that existing database.

## Run the frontend

With the API still running, open a **second** PowerShell terminal and follow step 4 in the [Quick start](#quick-start-windows-from-a-fresh-clone). This starts Vite at `http://localhost:5173`. The default API base URL is `https://localhost:7077/api`; if you use another API address, set `VITE_API_URL` in `frontend/.env` and restart Vite.

The frontend includes registration/login, in-memory JWT storage, protected routes, task listing/filtering with pagination, create/edit forms, and deletion confirmation. Reloading the page clears the access token and requires signing in again. Material UI provides the responsive UI; React Hook Form handles client-side form validation.

## Database migrations

Local Development startup applies checked-in migrations when `Database:ApplyMigrationsAtStartup` is enabled. Production does not run schema changes during API startup; apply them from a controlled deployment job. To create or apply EF migrations manually, install the EF CLI tool once if it is not already installed, then run these commands from the solution root:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11
# Create a migration after changing the EF model:
dotnet ef migrations add MigrationName --project TaskManagement.Infrastructure --startup-project TaskManagement.Api --output-dir Persistence/Migrations
# Apply pending migrations:
dotnet ef database update --project TaskManagement.Infrastructure --startup-project TaskManagement.Api
```

If `dotnet-ef` is already installed, skip the install command. `TaskManagementDbContextFactory` supplies LocalDB design-time options. Tests use EF Core InMemory and do not require SQL Server.

## API endpoints

All responses use `{ "success": true|false, "message": "...", "data": ... }`. Validation errors are returned as HTTP 400 with error details in `data`; missing records return 404, duplicate emails 409, and unauthenticated requests 401.

| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Register and receive a JWT |
| POST | `/api/auth/login` | Public | Authenticate and receive a JWT |
| GET | `/api/users/me` | Bearer token | Get the current user |
| GET | `/api/tasks` | Bearer token | List the current user's tasks |
| GET | `/api/tasks/{id}` | Bearer token | Get one owned task |
| POST | `/api/tasks` | Bearer token | Create a task |
| PUT | `/api/tasks/{id}` | Bearer token | Update an owned task |
| DELETE | `/api/tasks/{id}` | Bearer token | Delete an owned task |

`GET /api/tasks` accepts `page` (default 1) and `pageSize` (default 20, maximum 100); the response includes `items`, `page`, `pageSize`, and `totalCount`. Task status values are `Pending`, `InProgress`, and `Completed`. Titles are required (max 100 characters), descriptions are limited to 1000 characters, and due dates are `YYYY-MM-DD` calendar dates no earlier than the current UTC date. User email is normalized and uniquely indexed; passwords must be 8–128 characters. Login and registration share a per-IP limit of 10 requests per minute.

## Tests

Run the backend unit and API integration tests from the solution root:

```powershell
dotnet test TaskManagement.sln
```

The xUnit suite uses FluentAssertions and Moq for domain/application tests and EF Core InMemory for repository and API integration tests. Integration tests exercise unauthenticated protection, authentication rate limiting, registration → JWT → task creation/listing, pagination validation, and cross-user task isolation. Each integration test uses its own host/database. Tests are independent of LocalDB. Build the frontend separately with `cd frontend; npm run build`.

## Response example

```json
{
  "success": true,
  "message": "Operation successful",
  "data": {
	"id": "00000000-0000-0000-0000-000000000000",
	"title": "Review the proposal",
	"description": "Leave feedback",
	"status": "Pending"
  }
}
```
