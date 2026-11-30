# BaccaHub

BaccaHub is a 3-tier online learning and course management web application built with **ASP.NET Core 10 MVC**, **Entity Framework Core 10**, **ASP.NET Core Identity**, and **SQL Server**.

---

## Features

- **Authentication & Role-Based Access:** User registration, login, claims, and role management (`Admin`, `Instructor`, `Student`) powered by ASP.NET Core Identity.
- **Course & Category Management:** Instructors can create, price, and publish (`IsPublished`) courses organized under categories.
- **Ordered Curriculum Delivery:** Courses are structured into sequential lessons (`OrderNumber`) supporting rich text content and video links (`VideoUrl`).
- **Student Enrollments & Progress Tracking:** Tracks student course enrollments (`Enrollment`) and per-lesson completion timestamps (`LessonProgress`).
- **Course Reviews & Ratings:** Enrolled students can submit ratings (`1–5` scale) and written reviews (`Review`).
- **Payment Records:** Tracks course purchase transactions, payment methods, amounts, and statuses (`Payment`).

---

## Solution Architecture

The solution (`Web.slnx`) follows a layered 3-tier architecture targeting `.NET 10` (`net10.0`):

```text
├── Web.slnx                  # Solution file
├── assets/                   # Architecture & database diagrams
│   ├── ERD.svg          # Conceptual ERD (Chen's Notation)
│   └── relational-schema.svg # Relational Database Schema
├── Web/                      # Presentation Layer (ASP.NET Core MVC)
│   ├── Controllers/          # MVC controllers & request handling
│   ├── Views/                # Razor UI views
│   ├── wwwroot/lib/          # Vendored frontend libraries (Bootstrap, jQuery)
│   ├── Properties/           # launchSettings.json
│   └── appsettings.json      # Application & connection string configuration
├── Web.BLL/                  # Business Logic Layer (services, validation, workflows)
└── Web.DAL/                  # Data Access Layer
    ├── Entities/             # Domain models & Identity user extensions
    ├── Configurations/       # EF Core Fluent API entity configurations
    └── Migrations/           # EF Core Code-First database migrations
```

---

## Tech Stack

- **Runtime & Framework:** .NET 10 (`net10.0`), ASP.NET Core MVC
- **ORM & Migrations:** Entity Framework Core 10 (Code-First)
- **Database:** Microsoft SQL Server
- **Authentication:** ASP.NET Core Identity
- **Frontend:** Razor Views, Bootstrap, jQuery

---

## Database Design & Diagrams

### Entity-Relationship Diagram (Chen's Notation)

![Entity-Relationship Diagram (Chen's Notation)](assets/ERD.svg)

### Relational Schema (Referential Integrity)

![Relational Database Schema](assets/relational-schema.svg)

### Schema & Integrity Highlights

- **Core Domain Tables:** `Categories`, `AspNetUsers`, `Courses`, `Lessons`, `Enrollments`, `LessonProgresses`, `Reviews`, `Payments`
- **Identity Tables:** `AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`
- **Referential & Domain Constraints:**
  - All domain foreign keys enforce `ON DELETE RESTRICT` to prevent accidental cascading data loss; Identity tables use `ON DELETE CASCADE`.
  - Composite unique indexes prevent duplicate enrollments (`Enrollments(UserId, CourseId)`), duplicate reviews (`Reviews(UserId, CourseId)`), duplicate lesson order numbers (`Lessons(CourseId, OrderNumber)`), and duplicate progress records (`LessonProgresses(EnrollmentId, LessonId)`).
  - Check constraint `CK_Review_Rating` enforces `Rating BETWEEN 1 AND 5`.

---

## Getting Started & Running the Project

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, SQL Server Express, or Developer Edition)
- EF Core CLI tools (required if applying migrations from the terminal):
  ```bash
  dotnet tool install --global dotnet-ef
  ```

### Setup & Run

1. **Clone the repository**
   ```bash
   git clone <your-repository-url>
   cd <repository-folder>
   ```

2. **Configure the database connection string**
   Update `DefaultConnection` in `Web/appsettings.json` or store it via .NET User Secrets:
   ```bash
   dotnet user-secrets init --project Web
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=BaccaHubDb;Trusted_Connection=True;TrustServerCertificate=True;" --project Web
   ```

3. **Apply EF Core migrations to create the database**
   ```bash
   dotnet ef database update --project Web.DAL --startup-project Web
   ```

4. **Run the application**
   ```bash
   dotnet run --project .\Web\Web.csproj
   ```
   Open the local `https://localhost:<port>` or `http://localhost:<port>` URL printed in the terminal (defined in `Web/Properties/launchSettings.json`).

---

## Creating an Admin Account

The application includes built-in admin seeding configured through the `AdminSeed` configuration section (`AdminSeed:Email` and `AdminSeed:Password`), keeping admin credentials out of source control.

### Option 1: Environment Variables (Single Run)

Set `AdminSeed__Email` and `AdminSeed__Password` in your terminal session before starting the web project:

**PowerShell (Windows):**
```powershell
$env:AdminSeed__Email = "admin@example.com"
$env:AdminSeed__Password = "Use-a-strong-password"
dotnet run --project .\Web\Web.csproj
```

**Bash (Linux / macOS):**
```bash
AdminSeed__Email="admin@example.com" \
AdminSeed__Password="Use-a-strong-password" \
dotnet run --project ./Web/Web.csproj
```

### Option 2: .NET User Secrets (Persistent Local Development)

To persist the seed credentials across restarts without setting environment variables every time:

```bash
dotnet user-secrets init --project Web
dotnet user-secrets set "AdminSeed:Email" "admin@example.com" --project Web
dotnet user-secrets set "AdminSeed:Password" "Use-a-strong-password" --project Web
dotnet run --project .\Web\Web.csproj
```

> **Note:** Ensure the password meets the ASP.NET Core Identity password policy requirements configured in `Web/Program.cs` (minimum length, uppercase, lowercase, digit, and non-alphanumeric character).