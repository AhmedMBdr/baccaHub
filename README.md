# BaccaHub

BaccaHub is a 3-tier online learning marketplace built with **ASP.NET Core 10 MVC**, **Entity Framework Core 10**, **ASP.NET Core Identity**, and **SQL Server**. Students discover and take courses, instructors publish and sell them, and admins moderate the marketplace.

---

## Project infogram

- [View DEPI Full Stack .NET Project infogram (PDF)](assets/baccahub-infogram.pdf)

---

## Features

### Students

- Registration and login with rate-limited requests.
- Paged course catalog with search, categories, ratings, prices, and discounts.
- Free enrollment and paid checkout through simulated card/wallet flows or manual InstaPay transfer.
- Coupons applied at checkout.
- Rich lesson content with validated YouTube embeds, plus ordered lessons and free-preview flags.
- MCQ quizzes with retries and server-enforced pass-before-completion.
- Progress dashboard, course announcements published on course details, notifications, and certificates.
- Course reviews and instructor reviews.
- Course community posts.
- Support tickets from the contact page, including guest tickets without an account.

### Instructors

- Instructor area with its own layout, navigation, and profile settings page (headline, bio, portfolio URL).
- Create and edit courses (with direct or Google Drive photo URLs up to 500 characters), lessons, quizzes, announcements, and coupons.
- Rich lesson and announcement editor with code formatting.
- Earnings, available balance, and payout requests with a minimum threshold.
- View course reviews and instructor reviews.
- Submit courses for admin approval; approved courses are published to the catalog.

### Admins

- Course moderation: approve, revoke, publish/unpublish, and manage lessons and quizzes.
- Category, course, and lesson management.
- User management with role/status filters (all, pending instructors, instructors, students, deactivated) and instructor application review.
- Coupon management.
- Payment and payout review.
- Support ticket queue with replies, including a `mailto:` action for guest tickets.
- Site settings.

### Cross-cutting

- Role-based authorization for Student, Instructor, and Admin.
- Arabic RTL interface with a responsive custom stylesheet.
- Anti-forgery validation, rate limiting, and safe lesson-content rendering.
- Transactional course deletion that removes dependent student records.

---

## Solution Architecture

The solution (`Web.slnx`) targets `.NET 10` (`net10.0`) and follows a layered 3-tier structure:

```text
├── Web.slnx                  # Solution file
├── assets/                   # Architecture and database diagrams
│   ├── chen-erd.svg          # Conceptual ERD (Chen's Notation)
│   └── relational-schema.svg # Relational database schema
├── Web/                      # Presentation layer (ASP.NET Core MVC)
│   ├── Controllers/          # Public and shared controllers
│   ├── Areas/Admin/          # Admin workflows
│   ├── Areas/Instructor/     # Instructor workflows
│   ├── Views/                # Razor views and shared partials
│   ├── ViewModel/            # Page and form view models
│   ├── Helpers/              # Rich-content and view helpers
│   ├── Migrations/           # EF Core Code-First migrations
│   ├── wwwroot/              # CSS, JavaScript, and vendored libraries
│   └── appsettings.json      # Application and connection-string configuration
├── Web.BLL/                  # Business logic layer (services, DTOs, validation)
├── Web.DAL/                  # Data access layer (entities, configurations, DbContext)
├── Web.Tests/                # xUnit integration tests
└── docs/                     # Security notes, plans, and reports
```

---

## Tech Stack

- **Runtime and framework:** .NET 10 (`net10.0`), ASP.NET Core MVC
- **ORM and migrations:** Entity Framework Core 10 (Code-First)
- **Database:** Microsoft SQL Server
- **Authentication:** ASP.NET Core Identity
- **Frontend:** Razor Views, custom CSS, vanilla JavaScript
- **Testing:** xUnit, Microsoft.AspNetCore.TestHost, EF Core SQLite in-memory databases

---

## Database Design and Diagrams

### Entity-Relationship Diagram (Chen's Notation)

![Entity-Relationship Diagram (Chen's Notation)](assets/chen-erd.svg)

### Relational Schema (Referential Integrity)

![Relational Database Schema](assets/relational-schema.svg)

### Schema and Integrity Highlights

- **Core domain tables:** `Categories`, `Courses`, `Lessons`, `Enrollments`, `LessonProgresses`, `Reviews`, `InstructorReviews`, `Quizzes`, `QuizQuestions`, `QuizAnswers`, `QuizAttempts`, `Certificates`, `CourseAnnouncements`, `CourseCommunities`, `CourseCommunityComments`
- **Marketplace tables:** `Payments`, `Payouts`, `Coupons`
- **Communication tables:** `SupportTickets`, `Notifications`
- **Identity tables:** `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`
- **Referential and domain constraints:**
  - Foreign keys are restrictive by default; course-owned lessons and quiz content cascade. Course deletion explicitly removes student records transactionally. Identity tables use their configured behavior.
  - Composite unique indexes prevent duplicate enrollments (`Enrollments(UserId, CourseId)`), duplicate reviews (`Reviews(UserId, CourseId)`), duplicate lesson order numbers (`Lessons(CourseId, OrderNumber)`), and duplicate progress records (`LessonProgresses(EnrollmentId, LessonId)`).
  - Check constraint `CK_Review_Rating` enforces `Rating BETWEEN 1 AND 5`.
  - Guest support tickets use a nullable `UserId` plus `GuestName` and `GuestEmail`.

---

## Getting Started and Running the Project

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, SQL Server Express, or Developer Edition)
- EF Core CLI tools if you apply migrations from the terminal:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

### Setup and Run

1. **Clone the repository**
   ```bash
   git clone <your-repository-url>
   cd <repository-folder>
   ```

2. **Configure the database connection string**

   The default in `Web/appsettings.json` points at SQL Server Express:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=.\\SQLEXPRESS;Database=WebProject;Trusted_Connection=True;TrustServerCertificate=True"
   }
   ```

   To keep a different connection string out of source control:
   ```bash
   dotnet user-secrets init --project Web
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=BaccaHubDb;Trusted_Connection=True;TrustServerCertificate=True;" --project Web
   ```

3. **Apply EF Core migrations**
   ```bash
   dotnet ef database update --project Web.DAL --startup-project Web
   ```
   Review the generated SQL and back up any existing database before applying migrations.

4. **Run the application**
   ```bash
   dotnet run --project .\Web\Web.csproj
   ```
   Open the URL printed in the terminal (defined in `Web/Properties/launchSettings.json`).

5. **Run the tests**
   ```bash
   dotnet test Web.slnx
   ```
   The suite covers authentication, enrollment, quizzes, course management, payments, payouts, coupons, community, announcements, notifications, support tickets, and admin/instructor authorization.

---

## Seeding an Admin and Instructor Account

Admin and instructor accounts are seeded from configuration on startup. Credentials stay out of source control. Both sections use the same pattern:

- `AdminSeed:Email`, `AdminSeed:Password`, `AdminSeed:FullName`
- `InstructorSeed:Email`, `InstructorSeed:Password`, `InstructorSeed:FullName`

### Option 1: Environment Variables (Single Run)

**PowerShell (Windows):**
```powershell
$env:AdminSeed__Email = "admin@example.com"
$env:AdminSeed__Password = "Use-a-strong-password"
$env:AdminSeed__FullName = "Site Admin"

$env:InstructorSeed__Email = "instructor@example.com"
$env:InstructorSeed__Password = "Use-a-strong-password"
$env:InstructorSeed__FullName = "Demo Instructor"

dotnet run --project .\Web\Web.csproj
```

**Bash (Linux / macOS):**
```bash
AdminSeed__Email="admin@example.com" \
AdminSeed__Password="Use-a-strong-password" \
AdminSeed__FullName="Site Admin" \
InstructorSeed__Email="instructor@example.com" \
InstructorSeed__Password="Use-a-strong-password" \
InstructorSeed__FullName="Demo Instructor" \
dotnet run --project ./Web/Web.csproj
```

### Option 2: .NET User Secrets (Persistent Local Development)

```bash
dotnet user-secrets init --project Web
dotnet user-secrets set "AdminSeed:Email" "admin@example.com" --project Web
dotnet user-secrets set "AdminSeed:Password" "Use-a-strong-password" --project Web
dotnet user-secrets set "AdminSeed:FullName" "Site Admin" --project Web
dotnet user-secrets set "InstructorSeed:Email" "instructor@example.com" --project Web
dotnet user-secrets set "InstructorSeed:Password" "Use-a-strong-password" --project Web
dotnet user-secrets set "InstructorSeed:FullName" "Demo Instructor" --project Web
dotnet run --project .\Web\Web.csproj
```

> **Note:** Passwords must satisfy the Identity policy configured in `Web/Program.cs` (minimum length, uppercase, lowercase, digit, and non-alphanumeric character).

---

## Current Limits

- Card and wallet payments are simulated for local development; InstaPay is a manual transfer flow.
- Guest support replies are sent manually from the admin ticket view through a `mailto:` action. Automated email requires SMTP or a transactional email provider.
- There is no public ticket-tracking page for guests; replies arrive by email.
- Demo courses live in the local database only. There is no course seeder, so a fresh database starts without catalog content.
