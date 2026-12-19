# PetCare

**PetCare** is a web platform that connects pet owners, veterinarians, and administrators through a centralized system for pet care management and veterinary services.

**Academic Project:** Software Engineering — Faculty of Computers and Information, Luxor University.

## 1. Technology Stack

- **Backend:** ASP.NET Core MVC, C#
- **Frontend:** Razor Views, Bootstrap 5, JavaScript, CSS
- **Database:** SQL Server
- **ORM:** Entity Framework Core (Code First)
- **Authentication & Authorization:** ASP.NET Core Identity
- **Real-time Communication:** SignalR
- **Background Processing:** .NET BackgroundService
- **Email:** MailKit
- **Framework:** .NET 10 (`net10.0`)

## 2. Main Features

### Pet Owners
- Register and manage personal profiles.
- Add and manage multiple pets.
- Maintain pet medical records.
- Book veterinary appointments.
- View available veterinarians.
- Chat with veterinarians.
- Receive reminders and notifications.
- Access pet care guides and quizzes.
- Submit support tickets and complaints.

### Veterinarians
- Manage professional profiles.
- Review and manage appointment requests.
- Approve, decline, reschedule, complete, or cancel appointments.
- Access patient information associated with approved appointments.
- Create and manage medical records.
- Manage weekly working hours.

### Administrators
- Monitor platform activity and dashboard statistics.
- Review and approve veterinarian accounts.
- Manage users and account verification.
- Manage articles and announcements.
- Handle complaints and support tickets.
- Configure platform settings.
- Review activity logs.

## 3. Project Requirements

Before running the project, install:

- Visual Studio 2026 or Visual Studio 2022 (17.14 or later).
- .NET 10 SDK.
- ASP.NET and web development workload.
- SQL Server or SQL Server LocalDB.

## 4. Getting Started

### Clone the Repository

```bash
git clone <repository-url>
cd PetCare
```

Open `PetCare.csproj` in Visual Studio, or use the .NET CLI.

### Restore Dependencies

```bash
dotnet restore
```

### Configure the Database

Create a local `appsettings.json` based on your own environment configuration.

Add your database connection string under:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "YOUR_CONNECTION_STRING"
  }
}
```

**Important:** Never commit `appsettings.json`, passwords, or production connection strings to the repository.

For local development, sensitive configuration can be stored using .NET User Secrets:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_CONNECTION_STRING"
```

Use the appropriate database connection settings for your local SQL Server instance.

### Configure the Initial Administrator

The application supports administrator initialization through configuration.

Set the following User Secrets:

```bash
dotnet user-secrets set "Seed:AdminEmail" "YOUR_ADMIN_EMAIL"
dotnet user-secrets set "Seed:AdminPassword" "YOUR_STRONG_PASSWORD"
```

Use your own administrator credentials. Do not share or commit them.

### Database Initialization

The database is initialized automatically when the application starts through `DbInitializer`.

- If EF Core migrations exist, the application applies them automatically.
- If no migrations exist, the application creates the database schema using `EnsureCreated`.
- Default roles, administrator account, system settings, and care articles are initialized during startup.

Make sure the database connection string is configured before running the application.

**Note:** `EnsureCreated` does not support future schema updates through EF Core migrations. Use a planned migration strategy before moving to production.

### Restore Frontend Libraries

The project uses LibMan for frontend libraries.

```bash
dotnet tool install -g Microsoft.Web.LibraryManager.Cli
libman restore
```

Alternatively, open `libman.json` in Visual Studio and restore client-side libraries.

Some layouts also support CDN fallbacks, which require an internet connection.

### Run the Application

```bash
dotnet run
```

Alternatively, press **F5** in Visual Studio.

## 5. Project Structure

| Directory | Responsibility |
|---|---|
| `Areas/Admin` | Administrator controllers and views |
| `Areas/Owner` | Pet owner controllers and views |
| `Areas/Vet` | Veterinarian controllers and views |
| `Authorization` | Custom authorization requirements and policies |
| `BackgroundServices` | Background workers and scheduled processing |
| `Controllers` | Shared application controllers |
| `Data` | Database context, initialization, and seed data |
| `Helpers` | Shared helper methods |
| `Hubs` | SignalR hubs |
| `Interfaces` | Service interfaces |
| `Models` | Domain and database models |
| `Services` | Business logic and application services |
| `ViewComponents` | Reusable view components |
| `ViewModels` | Data models used by application views |
| `Views` | Shared Razor views |
| `wwwroot` | Static CSS, JavaScript, and images |
| `tests/PetCare.Tests` | Unit and integration tests (xUnit) |
| `tests/e2e` | Browser tests (Playwright) |
| `docs` | Database documentation and testing checklist |

## 6. Architecture Overview

The application follows a layered MVC structure:

- **Controllers:** Handle incoming requests and coordinate application operations.
- **Services:** Contain business logic and application workflows.
- **Interfaces:** Define service contracts and support dependency injection.
- **Models:** Represent the application's domain entities.
- **ViewModels:** Transfer validated data between controllers and views.
- **Data Layer:** Manages SQL Server access through Entity Framework Core.
- **SignalR Hubs:** Deliver real-time notifications and chat messages.
- **Background Services:** Process scheduled reminders and notifications.

Controllers are organized into separate Areas for administrators, pet owners, and veterinarians.

## 7. Database and Data Management

PetCare uses SQL Server with Entity Framework Core Code First.

The database context is located in:

`Data/ApplicationDbContext.cs`

Database initialization and seed data are managed under:

`Data/`

Database schema documentation is available in:

`docs/DATABASE.md`

### Important Data Rules

- Pet owners can access only their own pets and related records.
- Veterinarians can access patient information according to appointment authorization rules.
- Veterinarians can edit only the medical records they created.
- Administrators manage platform operations without direct access to private medical records.

## 8. Notifications and Background Processing

The application uses a background worker to process reminders periodically.

- Reminder notifications are stored in SQL Server.
- SignalR delivers real-time updates to connected users.
- Notification deduplication prevents repeated reminder notifications.
- Appointment notifications are generated for relevant upcoming appointments.
- All dates are stored in UTC and converted to the configured display time zone.

The reminder worker is designed for a single application instance.

## 9. File Storage and Email

### File Storage

Uploaded files are stored under:

`App_Data/uploads`

The storage location can be configured through `Storage:RootPath`.

Files are accessed through authorized application endpoints rather than being served directly from `wwwroot`.

### Email

The application uses MailKit for email-related functionality, including password reset workflows.

Email settings are configurable through User Secrets or environment variables:

- `Email:Enabled`
- `Email:Host`
- `Email:Port`
- `Email:UserName`
- `Email:Password`
- `Email:FromAddress`

Keep all email credentials outside source control.

## 10. Testing

Run the automated tests using:

```bash
dotnet test tests/PetCare.Tests
```

Run the browser tests from `tests/e2e` (the site must be running with a test database):

```powershell
npx.cmd playwright test
```

`docs/PHASE3_AUTOMATED_TESTS.md` explains the setup and maps each Phase 3 manual test case to its automated test.

For manual testing, follow:

`docs/TESTING_CHECKLIST.md`

## 11. Current Scope and Limitations

The following features are not currently implemented:

- Video consultations.
- Online payments.
- Native mobile application.
- Firebase Cloud Messaging push notifications.
- Care delegation.
- AI-based health analysis.

Uploaded files are not automatically virus-scanned.

## 12. Additional Notes

- The application targets .NET 10.
- Frontend libraries can be restored through LibMan.
- Database connection strings and credentials must be configured separately for each environment.
- Never commit secrets, production credentials, uploaded user documents, or deployment publishing profiles.