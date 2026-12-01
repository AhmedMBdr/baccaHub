# BaccaHub

BaccaHub is a 3-tier online learning and course management web application built with **ASP.NET Core 10 MVC**, **Entity Framework Core 10**, **ASP.NET Core Identity**, and **SQL Server**.

---

## Features

- **Authentication & Role-Based Access:** ASP.NET Core Identity registration and login with Admin and Student roles; login and registration requests are rate-limited.
- **Admin Content Management:** Admins manage free courses, categories, ordered lessons, and lesson MCQ quizzes.
- **Lessons & Videos:** Structured lesson content with validated YouTube embeds; unsafe browser requests use anti-forgery validation.
- **Student Learning:** Free enrollment, quiz retries, server-enforced pass-before-completion, and a quiz-aware progress dashboard.
- **Course Discovery:** Server-side course search capped at 100 characters, paged catalog/reviews/Admin course listings, and course rating summaries.
- **Course Deletion:** Removes lessons, enrollments, progress, reviews, quizzes, and attempts transactionally.

---

## Solution Architecture

The solution (`Web.slnx`) follows a layered 3-tier architecture targeting `.NET 10` (`net10.0`):

```text
├── Web.slnx                  # Solution file
├── assets/                   # Architecture & database diagrams
│   ├── chen-erd.svg          # Conceptual ERD (Chen's Notation)
│   └── relational-schema.svg # Relational Database Schema
├── Web/                      # Presentation Layer (ASP.NET Core MVC)
│   ├── Controllers/          # MVC controllers & request handling
│   ├── Areas/Admin/          # Admin-only MVC workflows
│   ├── Views/                # Razor UI views
│   ├── Migrations/           # EF Core Code-First database migrations
│   ├── wwwroot/lib/          # Vendored frontend libraries (Bootstrap, jQuery)
│   ├── Properties/           # launchSettings.json
│   └── appsettings.json      # Application & connection string configuration
├── Web.BLL/                  # Business Logic Layer (services, validation, workflows)
└── Web.DAL/                  # Data Access Layer (entities, configurations, DbContext)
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

![Entity-Relationship Diagram (Chen's Notation)](assets/chen-erd.svg)

### Relational Schema (Referential Integrity)

![Relational Database Schema](assets/relational-schema.svg)

### Schema & Integrity Highlights

- **Core Domain Tables:** `Categories`, `AspNetUsers`, `Courses`, `Lessons`, `Enrollments`, `LessonProgresses`, `Reviews`, `Quizzes`, `QuizQuestions`, `QuizAnswers`, `QuizAttempts`
- **Identity Tables:** `AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`
- **Referential & Domain Constraints:**
  - Foreign keys are restrictive by default; course-owned lessons and quiz content cascade. Course deletion explicitly removes student records transactionally. Identity tables use their configured behavior.
  - Composite unique indexes prevent duplicate enrollments (`Enrollments(UserId, CourseId)`), duplicate reviews (`Reviews(UserId, CourseId)`), duplicate lesson order numbers (`Lessons(CourseId, OrderNumber)`), and duplicate progress records (`LessonProgresses(EnrollmentId, LessonId)`).
  - Check constraint `CK_Review_Rating` enforces `Rating BETWEEN 1 AND 5`.

---

See [security measures](docs/security-measures.md) for rate-limit settings, proxy/HTTPS notes, anti-forgery behavior, and lesson-content safety.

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

3. **Review and apply EF Core migrations**

   Back up the database and review pending migration SQL before applying it. The current migration removes legacy payment and instructor/course-price schema; applying it is a destructive schema change.
   ```bash
   dotnet ef database update --project Web --startup-project Web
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