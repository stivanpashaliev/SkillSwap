<div align="center">

# 🔄 SkillSwap

### Share what you know. Learn what you love.

<p>
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="ASP.NET Core MVC" src="https://img.shields.io/badge/ASP.NET_Core-MVC-5C2D91?logo=dotnet&logoColor=white">
  <img alt="C#" src="https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white">
  <img alt="EF Core" src="https://img.shields.io/badge/EF_Core-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="SQL Server" src="https://img.shields.io/badge/SQL_Server-LocalDB-CC2927?logo=microsoftsqlserver&logoColor=white">
  <img alt="Bootstrap" src="https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white">
  <img alt="NUnit" src="https://img.shields.io/badge/NUnit-4-25A162">
  <img alt="Service line coverage: 98.4%" src="https://img.shields.io/badge/Service_line_coverage-98.4%25-brightgreen">
</p>

<p>
  <strong>7 solution projects</strong> &nbsp;·&nbsp;
  <strong>8 domain entities</strong> &nbsp;·&nbsp;
  <strong>11 MVC controllers</strong> &nbsp;·&nbsp;
  <strong>8 application services</strong>
</p>

[Explore the source code](https://github.com/stivanpashaliev/SkillSwap)

</div>

---

> **TL;DR** — **SkillSwap** is a credit-based skill exchange platform built with ASP.NET Core MVC. Community members offer skills, discover learning opportunities, reserve sessions, earn credits by teaching, and review completed experiences. The application combines a layered architecture, ASP.NET Core Identity, an administrative area, transactional credit management, relational database constraints, and automated service and SQL Server integration tests. No real-money payments are involved.

---

## 📑 Table of Contents

- [Overview](#-overview)
- [Key Features](#-key-features)
- [Booking & Credit Workflow](#-booking--credit-workflow)
- [Technology Stack](#-technology-stack)
- [Architecture](#-architecture)
- [Data Model](#-data-model)
- [Project Structure](#-project-structure)
- [Getting Started](#-getting-started)
- [Using the Application](#-using-the-application)
- [Validation & Security](#-validation--security)
- [Testing & Code Coverage](#-testing--code-coverage)
- [Design Decisions](#-design-decisions)
- [Limitations & Future Work](#-limitations--future-work)
- [References](#-references)
- [Author](#-author)

---

## 🎯 Overview

Learning a new skill does not always require a financial transaction. A developer might want to learn photography, while a photographer might be interested in programming. **SkillSwap** connects these complementary interests through an internal credit system, without requiring a direct one-to-one barter between two members.

Each registered member can act as both a **learner** and a **skill provider**. Members receive an initial balance of 20 credits, spend credits when reserving sessions, and earn credits when completing sessions they teach. A booking has a controlled lifecycle, and a credit transaction history makes balance changes traceable.

The project was developed for the **SoftUni ASP.NET Advanced — October 2026** course, with an emphasis on maintainable application architecture, authentication and authorization, relational integrity, transactional business rules, and automated testing.

---

## ✨ Key Features

| Module | Capabilities |
|---|---|
| **👤 Accounts & Profiles** | Registration, login, logout, personal profile management and initial credit allocation. |
| **📚 Skill Marketplace** | Browse skills, search by title or description, filter by category and level, and navigate paginated results. |
| **📝 Skill Management** | Create, edit and deactivate owned skill listings with configurable level, session duration and credit cost. |
| **📅 Bookings** | Request sessions, view sent and received bookings, confirm, reject, cancel and complete eligible reservations. |
| **💳 Credit Wallet** | View current balance and transaction history; reserve, refund and transfer credits through controlled business operations. |
| **⭐ Reviews** | Rate completed learning sessions, leave optional comments and view received or submitted feedback. |
| **❤️ Favorites** | Save and remove interesting skill listings from a personal collection. |
| **🔔 Notifications** | Receive application notifications for booking and review events, see unread counts and mark messages as read. |
| **🛡️ Administration** | Dedicated Admin Area with dashboard statistics, category management and skill moderation. |

### Interface highlights

- Server-rendered Razor Views and reusable partials with a shared application layout.
- Responsive Bootstrap navigation, forms, cards, tables and status indicators.
- A dedicated landing page introducing the learning and credit exchange workflow.
- Authentication-aware navigation, validation feedback and custom error views.

### Access model

| Capability | Guest | Authenticated member | Administrator |
|---|:---:|:---:|:---:|
| Browse active skills and details | ✓ | ✓ | ✓ |
| Register / sign in | ✓ | — | — |
| Manage own skills, bookings and profile | — | ✓ | ✓ |
| Access own wallet, favorites and notifications | — | ✓ | ✓ |
| Access administrative dashboard and moderation | — | — | ✓ |

Ownership and booking participation checks still apply to regular member operations; administrator access does not imply unrestricted access to every private resource.

---

## 🔄 Booking & Credit Workflow

```mermaid
flowchart LR
    A[Pending] -->|Provider confirms| B[Confirmed]
    A -->|Provider rejects| C[Rejected]
    A -->|Participant cancels| D[Cancelled]
    B -->|Eligible cancellation| D
    B -->|Provider completes after session| E[Completed]
    E -.->|Learner may review| F[Review]
```

| Operation | Business rule | Credit effect |
|---|---|---|
| Registration | A new member receives the initial allocation. | +20 to member (`InitialBonus`) |
| Create booking | Active skill, valid future time, different provider and learner, sufficient credits and no conflicting session. | Deduct cost from learner (`Spent`) |
| Confirm | Skill provider confirms an eligible pending booking. | No additional charge |
| Reject | Skill provider rejects a pending booking. | Refund learner (`Refund`) |
| Cancel | A participant cancels an eligible pending or confirmed booking. A confirmed session cannot be cancelled after it starts. | Refund learner (`Refund`) |
| Complete | Skill provider completes a confirmed booking after the scheduled session ends. | Credit provider (`Earned`) |
| Review | Learner may submit one review for a completed booking. | No balance change |

### Example: a 5-credit session

| Stage | Learner balance | Provider balance | Reserved credits |
|---|---:|---:|---:|
| Before booking | 20 | 20 | 0 |
| Pending | 15 | 20 | 5 |
| Confirmed | 15 | 20 | 5 |
| Completed | 15 | 25 | 0 |
| Alternative: rejected or cancelled before completion | 20 | 20 | 0 |

Reserved credits are represented by the booking and its transaction history, not by a separate escrow account. Each booking snapshots the skill's credit cost and session duration so subsequent changes to the listing do not alter the original reservation terms.

Booking mutations and their associated credit operations and notifications are coordinated within database transactions. Serializable isolation and conditional balance updates help preserve consistency under concurrent requests. Duplicate settlement checks prevent repeated refunds or credit releases.

---

## 🛠️ Technology Stack

| Layer | Technology |
|---|---|
| Language / runtime | C#, .NET 10 |
| Web framework | ASP.NET Core MVC, Razor Views and Razor Pages |
| Authentication | ASP.NET Core Identity, cookie authentication, roles and policies |
| Data access | Entity Framework Core 10, SQL Server provider |
| Database | Microsoft SQL Server / LocalDB |
| Front end | HTML, CSS, Bootstrap 5, jQuery validation |
| Dependency injection | Built-in ASP.NET Core DI container |
| Testing | NUnit 4, EF Core SQLite in-memory, SQL Server LocalDB integration tests |
| Code coverage | Coverlet, Cobertura, ReportGenerator |
| Development | Visual Studio, .NET CLI, EF Core CLI |
| Version control | Git and GitHub |

---

## 🧱 Architecture

SkillSwap uses a multi-project layered architecture. HTTP concerns are separated from business operations, persistence models and page-specific view models.

```mermaid
flowchart TD
    A[Browser] --> W[SkillSwap.Web - MVC / Identity / Admin Area]
    W --> S[SkillSwap.Services - Interfaces and implementations]
    S --> D[SkillSwap.Data - EF Core DbContext]
    D --> DB[(SQL Server)]
    D --> M[SkillSwap.Data.Models]
    S --> V[SkillSwap.Web.ViewModels]
    W --> V
    W --> R[Razor Views and Bootstrap]
    R --> A
    M --> C[SkillSwap.Common]
    V --> C
    T[SkillSwap.Tests] --> S
    T --> D
```

| Project | Responsibility |
|---|---|
| `SkillSwap.Web` | MVC controllers, Identity Razor Pages, Admin Area, middleware, dependency injection, Razor Views and static assets. |
| `SkillSwap.Web.ViewModels` | Form input, query parameters, validation attributes and presentation models. |
| `SkillSwap.Services` | Business logic, authorization-related ownership checks, transactional operations and EF Core queries. |
| `SkillSwap.Data` | ApplicationDbContext, entity configurations, migrations and data seeding. |
| `SkillSwap.Data.Models` | Persistent domain entities, navigation properties and enumerations. |
| `SkillSwap.Common` | Shared application and entity validation constants. |
| `SkillSwap.Tests` | Automated service tests, relational integration tests and database test helpers. |

### Application services

| Service | Responsibility |
|---|---|
| `SkillService` | Marketplace queries, filters, pagination, skill ownership and listing lifecycle. |
| `BookingService` | Booking lifecycle, scheduling conflicts, participant permissions and transaction orchestration. |
| `CreditService` | Balance and wallet queries, reservation, release and refund operations. |
| `ReviewService` | Review eligibility, creation, retrieval and rating summaries. |
| `FavoriteService` | Personal favorite collections and duplicate prevention. |
| `NotificationService` | Notification creation, unread counts and user-scoped read operations. |
| `AdminService` | Administrative statistics and aggregate dashboard metrics. |
| `AdminModerationService` | Category administration and controlled skill moderation. |

Services are registered with scoped lifetimes through interfaces. Controllers coordinate HTTP requests, model validation and action results; business rules remain in the service layer. EF Core is used directly within services rather than adding a generic repository abstraction without a demonstrated need.

---

## 🗄️ Data Model

The application defines eight domain entities, including the custom Identity user. The standard Identity infrastructure tables are managed separately by ASP.NET Core Identity.

| Entity | Purpose |
|---|---|
| `ApplicationUser` | Identity account, full name, biography, credit balance and registration timestamp. |
| `Category` | Classification of available skills. |
| `Skill` | Listing title, description, owner, category, level, credit cost, duration and active status. |
| `Booking` | Learner, selected skill, scheduled time, lifecycle status and cost/duration snapshots. |
| `Review` | Rating and optional comment associated with a completed booking. |
| `CreditTransaction` | Signed credit amount, transaction type, user, timestamp and optional booking reference. |
| `Favorite` | Association between a member and a saved skill, with a composite primary key. |
| `Notification` | User-specific message, read status and creation timestamp. |

```mermaid
erDiagram
    APPLICATION_USER ||--o{ SKILL : offers
    CATEGORY ||--o{ SKILL : classifies
    APPLICATION_USER ||--o{ BOOKING : requests
    SKILL ||--o{ BOOKING : receives
    BOOKING ||--o| REVIEW : permits
    APPLICATION_USER ||--o{ CREDIT_TRANSACTION : owns
    BOOKING |o--o{ CREDIT_TRANSACTION : relates_to
    APPLICATION_USER ||--o{ FAVORITE : saves
    SKILL ||--o{ FAVORITE : is_saved_as
    APPLICATION_USER ||--o{ NOTIFICATION : receives
```

### Database integrity

- Fluent API configurations define required properties, lengths, relationships, indexes and deletion behaviors.
- CHECK constraints enforce valid numeric ranges and enum values, including non-negative balances and valid review ratings.
- Unique category names, unique review booking references and composite favorite keys prevent duplicate records.
- A filtered unique index on `(BookingId, Type)` protects booking-linked credit transactions from duplicate entries of the same type; the user/time index supports history queries.
- Restrictive foreign-key deletion rules protect financial and booking history. Skill deactivation preserves historical references rather than deleting the listing.

---

## 📁 Project Structure

```text
SkillSwap/
├── SkillSwap.slnx
├── SkillSwap.Common/                # Shared constants
├── SkillSwap.Data.Models/           # Domain entities and enums
├── SkillSwap.Data/
│   ├── Configurations/             # EF Core Fluent API mappings
│   ├── Migrations/                 # Versioned database schema
│   ├── Seeding/                    # Categories, roles and demo data
│   └── ApplicationDbContext.cs
├── SkillSwap.Services/
│   ├── Interfaces/                 # Service contracts
│   └── Implementations/            # Business operations
├── SkillSwap.Web.ViewModels/        # Input and presentation models
├── SkillSwap.Web/
│   ├── Areas/
│   │   ├── Admin/                   # Dashboard and moderation
│   │   └── Identity/                # Authentication and account management
│   ├── Controllers/                # Public and authenticated MVC features
│   ├── Views/                      # Razor Views and shared partials
│   ├── wwwroot/                    # CSS, JavaScript and front-end libraries
│   ├── Properties/launchSettings.json
│   ├── appsettings.json
│   └── Program.cs
├── SkillSwap.Tests/
│   ├── Helpers/                    # SQLite and SQL Server test contexts
│   ├── Services/                   # Application service tests
│   └── Integration/                # Database constraints and transactions
├── coverlet.runsettings            # Service-only coverage configuration
├── .gitignore
└── README.md
```

---

## 🚀 Getting Started

The default development workflow targets **Windows with SQL Server LocalDB**. The web application can use another SQL Server instance through a connection-string override. The supplied SQL Server integration test helper targets LocalDB specifically.

### 1. Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [SQL Server Express LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb)
- [Git](https://git-scm.com/downloads)
- EF Core CLI tools compatible with EF Core 10
- Visual Studio with the ASP.NET and web development workload (optional for CLI setup)

### 2. Clone and restore

Open PowerShell:

```powershell
git clone https://github.com/stivanpashaliev/SkillSwap.git
cd SkillSwap
dotnet restore SkillSwap.slnx
```

If the repository is private, access must be granted before cloning.

### 3. Configure the database

Check the LocalDB instance:

```powershell
sqllocaldb info MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

The connection is configured through `ConnectionStrings:DefaultConnection` in `SkillSwap.Web/appsettings.json`. To use an explicitly named local database without editing tracked files, set a connection-string override in the same PowerShell session:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=SkillSwapDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
```

This is a local Windows-authentication configuration. `TrustServerCertificate=True` is for development convenience, not a production TLS recommendation. If you already have application data in another database, use its existing connection string rather than switching databases unintentionally.

### 4. Install EF Core tools and apply migrations

If `dotnet ef` is not installed:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
```

If it is already installed, check its version with `dotnet ef --version` and use a compatible EF Core 10 release.

```powershell
dotnet ef migrations list --project SkillSwap.Data --startup-project SkillSwap.Web
dotnet ef database update --project SkillSwap.Data --startup-project SkillSwap.Web
```

The existing migrations are included in the repository. Do not generate a second initial migration or delete an existing database to install the application. Review migration changes and back up existing data before updating a database that contains important records.

### 5. Configure administrator access (optional)

Administrator credentials are read from configuration during Development startup. Set your own local values through .NET User Secrets:

```powershell
dotnet user-secrets set "Admin:Email" "admin@skillswap.test" --project SkillSwap.Web
dotnet user-secrets set "Admin:Password" "REPLACE_WITH_A_STRONG_UNIQUE_PASSWORD" --project SkillSwap.Web
```

Replace the password placeholder before running the commands. Use at least eight characters with uppercase and lowercase letters, digits and a special character, and satisfy the configured Identity password rules. Choose an email that is not already registered as an ordinary account; the seeder does not automatically promote an existing user with that email.

### 6. Enable demonstration data (optional)

```powershell
dotnet user-secrets set "DemoData:Enabled" "true" --project SkillSwap.Web
dotnet user-secrets set "DemoData:Password" "REPLACE_WITH_A_DIFFERENT_STRONG_PASSWORD" --project SkillSwap.Web
```

Choose a local demo password that satisfies the Identity policy. Do not reuse the administrator password. Demo data is intended exclusively for Development.

| Demo account | Example skills |
|---|---|
| `alex@demo.skillswap.test` | C#, ASP.NET Core MVC, SQL |
| `emma@demo.skillswap.test` | Canva, Figma, photography |
| `daniel@demo.skillswap.test` | English conversation, guitar, cooking |
| `sophia@demo.skillswap.test` | Fitness, social media marketing, public speaking |

The demo seeder defines four member accounts and twelve sample skill listings. Each newly seeded member receives the initial credit allocation. Categories and Identity roles are seeded at startup; administrator and demo-user creation depend on Development configuration. Seeders check for existing records to avoid duplicating seed data during normal repeated startup.

Disable optional demo seeding with:

```powershell
dotnet user-secrets set "DemoData:Enabled" "false" --project SkillSwap.Web
```

Disabling the seeder does not remove existing sample data. Never commit passwords or secrets to Git.

### 7. Build and run

```powershell
dotnet build SkillSwap.slnx
dotnet dev-certs https --trust
dotnet run --project SkillSwap.Web --launch-profile https
```

Open **https://localhost:7160**. The HTTP development profile also uses **http://localhost:5095**. Refer to the console output if launch settings have been customized.

Alternatively, open `SkillSwap.slnx` in Visual Studio, select `SkillSwap.Web` as the startup project and run the HTTPS profile.

---

## 🖥️ Using the Application

### A typical skill exchange

1. Register a member account and inspect the initial 20-credit wallet balance.
2. Browse the marketplace and use the search, category or level filters.
3. Open an active skill offered by another member and request an available future session.
4. Sign in as the provider to confirm or reject the received booking.
5. After a confirmed session ends, sign in as the provider and complete the booking.
6. Review both wallets to see the learner's debit and the provider's credit.
7. Sign in as the learner and submit a rating and an optional review.

For a cancellation demonstration, use a separate future booking and confirm that the original learner receives a refund. Favorites and notifications are available from the authenticated navigation.

### Administrator workflow

Sign in using the configured administrator account and open the Admin Area (dashboard route: `/Admin/Dashboard`). The dashboard displays aggregate users, skills, categories, booking statuses, reviews and credit totals. Category administration supports creation and editing; skill moderation supports controlled activation and deactivation. Administrative actions are subject to the administrator authorization policy and service-level rules.

---

## 🛡️ Validation & Security

| Concern | Implementation |
|---|---|
| Authentication | ASP.NET Core Identity, password rules, unique email configuration and account lockout. |
| Authorization | `User` and `Administrator` roles; `UserPolicy` and `AdministratorPolicy`. |
| Resource ownership | Server-side checks for skill ownership, booking participation, review eligibility and personal resources. |
| CSRF | MVC auto-validation of anti-forgery tokens for unsafe HTTP methods. |
| XSS | Razor's default output encoding for user-supplied content. |
| SQL injection | EF Core query APIs and parameterized database operations. |
| Parameter tampering | Dedicated input ViewModels; sensitive values such as booking cost and current user identity are resolved server-side. |
| Data validation | Data Annotations, MVC model validation, service checks, client-side validation where applicable and database constraints. |
| Financial integrity | Transactional reservation/refund/release operations, balance checks and duplicate-settlement prevention. |
| Error handling | Custom error views including 404 and 500; developer exception details are enabled only in Development. |

### Domain rules

- Skill titles and descriptions have configured length constraints; credit costs are limited to 1–100 and session durations must be positive.
- Members cannot book their own skills or reserve inactive skills.
- Scheduling checks consider overlapping pending and confirmed bookings involving either participant.
- Booking times are normalized to UTC in the service layer; cost and duration are preserved as booking snapshots.
- Only permitted participants can change a booking's status, according to its current state and timing.
- Reviews require a completed booking, the original learner, and a rating from 1 to 5; only one review is permitted per booking.
- A favorite cannot be duplicated; inactive skills are excluded from active favorite listings.
- Notification read operations are scoped to the current user.

These controls are application-level safeguards, not a claim of a completed independent security audit or production hardening.

---

## 🧪 Testing & Code Coverage

The test suite combines fast service-level tests backed by a relational SQLite in-memory database with SQL Server LocalDB integration tests. SQLite provides relational behavior without depending on the development database; SQL Server tests exercise the actual provider, migrations and SQL-specific constraints.

### Coverage results

**Measured on 5 December 2026** using Coverlet/Cobertura and ReportGenerator, filtered to the `SkillSwap.Services` assembly.

| Metric | Result |
|---|---:|
| **Line coverage** | **98.4%** |
| Branch coverage | 91.5% (97 / 106) |
| Method coverage | 100% (67 / 67) |
| Fully covered methods | 92.5% (62 / 67) |
| Covered lines | 1,181 / 1,199 |
| Uncovered lines | 18 |
| Service classes included | 8 |

| Service | Line coverage |
|---|---:|
| `AdminModerationService` | 100% |
| `AdminService` | 100% |
| `BookingService` | 98.8% |
| `CreditService` | 96.2% |
| `FavoriteService` | 94.3% |
| `NotificationService` | 100% |
| `ReviewService` | 100% |
| `SkillService` | 98.5% |

The recorded service line coverage exceeds the course's minimum 65% business-logic coverage requirement. These results describe the service assembly, not the entire solution. Coverage measures code execution and does not by itself establish the absence of defects.

### Test scenarios

- Skill creation, ownership, filtering, pagination and deactivation.
- Booking lifecycle, invalid requests, conflicting schedules and credit snapshots.
- Credit reservation, refund, settlement, duplicate prevention and rollback.
- Review eligibility, duplicate reviews, ratings and summary calculations.
- Favorite management, notification ownership and unread counts.
- Administrative statistics and moderation rules.
- SQL Server migrations, CHECK constraints, foreign keys and unique indexes.
- Transaction rollback following simulated failures and concurrent booking requests.

### Run the tests

From the solution root:

```powershell
dotnet test SkillSwap.slnx
```

Run only service-level tests:

```powershell
dotnet test SkillSwap.Tests --filter "TestCategory!=Integration"
```

Run only SQL Server integration tests (Windows with LocalDB):

```powershell
dotnet test SkillSwap.Tests --filter "TestCategory=Integration"
```

Integration tests create isolated databases with generated names prefixed by `SkillSwap_IntegrationTests_` and remove them during cleanup. They do not use the normal application database. A running LocalDB instance and permissions to create and delete test databases are required.

### Reproduce the coverage report

Install ReportGenerator if needed:

```powershell
dotnet tool install --global dotnet-reportgenerator-globaltool
```

Then run:

```powershell
dotnet test SkillSwap.Tests --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory TestResults/Coverage
```

After a successful run, locate the newest report and generate the HTML and text summaries:

```powershell
$coverage = Get-ChildItem .\TestResults\Coverage -Recurse -Filter coverage.cobertura.xml |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

reportgenerator "-reports:$($coverage.FullName)" "-targetdir:CoverageReport" "-reporttypes:Html;TextSummary" "-assemblyfilters:+SkillSwap.Services"

Get-Content .\CoverageReport\Summary.txt
Start-Process .\CoverageReport\index.html
```

Generated coverage artifacts are excluded from source control. The figures above are a measured development snapshot and may change as the application evolves.

---

## 🧭 Design Decisions

<details>
<summary><strong>Why use internal credits instead of direct barter or payments?</strong></summary>

Credits decouple teaching from learning: a member can teach one person and later learn from another. An internal credit ledger supports a meaningful exchange workflow without introducing a payment gateway, real-money balances or financial settlement infrastructure.

</details>

<details>
<summary><strong>Why reserve credits when a booking is created?</strong></summary>

A pending booking immediately deducts its cost to prevent the same balance from being committed repeatedly. Confirmation does not charge again; rejection or eligible cancellation returns the reserved value, while completion credits the provider.

</details>

<details>
<summary><strong>Why use transactions and conditional balance updates?</strong></summary>

A booking operation can affect multiple records, including the booking status, wallet balances, transaction history and notifications. A shared transaction makes these updates atomic. Conditional updates and serializable isolation help preserve invariants when requests compete for the same balance or session time.

</details>

<details>
<summary><strong>Why snapshot credit cost and duration?</strong></summary>

A skill provider may change a listing after a reservation has been created. Storing the original cost and duration in the booking preserves the agreed terms and prevents later changes from affecting refunds, settlement or scheduling calculations.

</details>

<details>
<summary><strong>Why deactivate skills instead of deleting them?</strong></summary>

Existing bookings, reviews and credit transactions depend on historical skill records. Deactivation hides listings from the active marketplace while retaining their historical relationships.

</details>

<details>
<summary><strong>Why separate entities, ViewModels and services?</strong></summary>

Persistence models describe the database; ViewModels define the input and output of a particular page; services own business rules and query behavior. The separation limits overposting, improves maintainability and makes business operations independently testable.

</details>

<details>
<summary><strong>Why use both SQLite and SQL Server tests?</strong></summary>

SQLite in-memory tests offer fast relational feedback for service operations. SQL Server integration tests provide additional confidence in provider-specific constraints, migrations, transaction semantics and concurrent requests. Neither replaces manual browser checks or a dedicated security assessment.

</details>

---

## 🔭 Limitations & Future Work

SkillSwap focuses on the core requirements of an ASP.NET Advanced educational project. The following items are outside the verified current scope:

- No real-money payment processing, credit purchases or withdrawals.
- Notifications are stored in the application database; live SignalR delivery is not part of the current documented implementation.
- Scheduling is handled through booking requests and overlap checks rather than an external calendar integration or a complete provider-availability calendar.
- Automated expiration and cleanup of stale pending bookings could be added as a background workflow.
- Additional SQL Server deadlock handling and retry strategies could improve the user experience under high contention.
- A hosted production environment, hardened deployment configuration, monitoring and operational backups are not covered by this local setup guide.

Potential extensions include real-time notifications, provider availability calendars, external calendar synchronization, automated booking reminders, CI-based test execution, and cloud deployment.

---

## 📚 References

- [ASP.NET Core MVC](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview)
- [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity)
- [Policy-based authorization](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)
- [EF Core CLI and migrations](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
- [EF Core transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
- [Safe storage of development secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
- [Bootstrap 5](https://getbootstrap.com/docs/5.3/getting-started/introduction/)
- [NUnit](https://docs.nunit.org/)
- [Coverlet](https://github.com/coverlet-coverage/coverlet)
- [ReportGenerator](https://github.com/danielpalme/ReportGenerator)

---

## 👤 Author

**Stivan Pashaliev** · [GitHub: @stivanpashaliev](https://github.com/stivanpashaliev)

<div align="center">

---

<sub>SkillSwap is an educational ASP.NET Core MVC project developed for SoftUni ASP.NET Advanced — October 2026.</sub>

</div>
