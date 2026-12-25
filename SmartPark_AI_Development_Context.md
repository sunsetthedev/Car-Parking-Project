# SmartPark --- Supermarket Car Parking Management System

> **Purpose:** This document is the project context and working
> specification for developers and AI coding assistants. Read it before
> proposing or changing code. Treat confirmed information as project
> constraints; treat items marked **TBD** as questions, not facts.

## 1. Project overview

**SmartPark** is a car parking management system intended for a
**supermarket**. It is being developed as a **four-member team project**.

The system should support the day-to-day parking workflow and provide
the appropriate functions to staff members according to their roles. The
exact business rules, screens, and workflows must be confirmed with the
team or supervisor before implementation.

### Known project technology

-   Application: ASP.NET MVC using C#
-   Database: Microsoft SQL Server
-   Data access: Entity Framework Core 10 (the project currently uses
    an SQL-script-managed schema; no EF migrations are present)
-   Database administration: SQL Server Management Studio (SSMS)
-   Source control: Git and GitHub
-   IDE/tooling: Visual Studio and the .NET 10 SDK

Do not change the existing framework, package versions, architecture, or
database approach without checking the current repository and discussing
the impact first.

## 2. Known user roles

The project has identified these roles:

  -----------------------------------------------------------------------
  Role                                Known responsibility
  ----------------------------------- -----------------------------------
  Super Admin                         System-wide administration. Exact
                                      permissions are TBD.

  Manager / Admin                     Parking and operational management.
                                      Exact permissions are TBD.

  Entry Checker                       Handles the vehicle-entry side of
                                      the parking workflow. Exact actions
                                      are TBD.

  Cashier                             Handles the payment side of the
                                      parking workflow. Exact actions are
                                      TBD.
  -----------------------------------------------------------------------

### Authorization rules

-   Users should only access functions permitted for their role.
-   Do not assume that hiding a menu item is sufficient authorization.
    Enforce permissions on the server.
-   Confirm the intended permission matrix before implementing or
    changing role access.
-   Do not create, rename, or remove roles without team approval.

## 3. Main project areas

The team has divided work into the following broad areas:

1.  User management
2.  Vehicle and parking operations
3.  Infrastructure and membership
4.  Payment
5.  Dashboard
6.  Integration between modules

The precise ownership of each feature and the final module boundaries
should be confirmed with the team.

### Four-member allocation

The current repository README records this agreed work split:

| Member | Main responsibilities |
|---|---|
| Member 1 | Authentication, Users/Admin, Dashboard, shared UI, database integration |
| Member 2 | Parking Zones, Parking Slots/Spots, Parking Rates |
| Member 3 | Vehicles, Parking Entry/Exit, Parking Sessions, Fee Calculation |
| Member 4 | Membership Plans, Memberships, Payments, Notifications |

`Program.cs`, the shared database contexts, database initializer, SQL
schema, and shared UI need coordination with Member 1. Do not replace
another member's unfinished module; integrate only against its confirmed
contract.

## 4. Payment module

The payment module is assigned to Member 4. Dashboard ownership is
assigned to Member 1.

Its confirmed high-level purpose is to support parking-related payments.
The following details are **TBD** and must not be invented by an AI
assistant:

-   Parking fee calculation rules
-   Whether fees are based on duration, vehicle type, membership, or
    another rule
-   Grace periods, discounts, penalties, and lost-ticket handling
-   Supported payment methods
-   Payment status values
-   Receipt format and receipt numbering
-   Refund, cancellation, and correction rules
-   Whether payment is recorded before or after the vehicle exits
-   Which staff roles may create, view, or correct a payment

### Payment implementation guidance

-   Use `decimal` for monetary values in C# and an appropriate
    fixed-precision SQL type such as `decimal(p,s)`. Do not use `float`
    or `double` for money.
-   Validate payment amounts and related identifiers on the server.
-   Store enough information to audit a payment, subject to the team's
    agreed data model.
-   Avoid silently overwriting or deleting financial records. Follow the
    approved correction/refund policy.
-   Use database transactions when multiple related records must succeed
    or fail together.
-   Do not claim that a payment gateway is integrated unless the
    repository and project requirements confirm it.

## 5. Dashboard module

The dashboard should present useful operational information to
authorized staff. The final dashboard content is **TBD**.

Potential information to discuss with the team includes:

-   Current parking occupancy
-   Available parking spaces
-   Vehicle entry and exit activity
-   Payment totals for a selected period
-   Recent transactions
-   Membership-related summaries

These are suggestions for discussion, not confirmed requirements. Do not
fabricate figures or show placeholder values as real business data.

### Dashboard implementation guidance

-   Derive dashboard figures from the actual database or an explicitly
    identified test-data source.
-   Make date ranges and calculation definitions clear.
-   Apply role-based access to dashboard pages and data.
-   Avoid loading large transaction histories when aggregate queries are
    sufficient.
-   Handle empty datasets and database errors gracefully.

## 6. Integration and shared development

SmartPark is a team project. A module must integrate with the shared
models, database schema, authentication, and conventions used by the
rest of the application.

Before integrating a feature:

1.  Inspect the current repository and project structure.
2.  Check the existing entities, view models, controllers, services, and
    database schema.
3.  Confirm the relevant branch and the latest changes from the teammate
    responsible for the related module.
4.  Agree on entity names, property names, relationships, and method
    contracts.
5.  Implement against the agreed contract.
6.  Test the feature independently, then test the integration.
7.  Document any migration, configuration, or setup changes.

Do not create a second version of an entity or database table just
because the existing one is unfamiliar. Search the repository first and
ask if the intended design is unclear.

## 7. Git collaboration rules

-   Work on a feature branch, not directly on `main`.
-   Keep commits focused and use descriptive commit messages.
-   Pull or fetch the latest relevant changes before integration.
-   Push work to the intended feature or integration branch.
-   Use a pull request to merge into the agreed target branch.
-   Do not merge unfinished work into `main` unless the team explicitly
    approves it.
-   Do not force-push shared branches or rewrite teammates' history
    without agreement.
-   Resolve conflicts carefully and run the application/build after
    resolving them.

**Important:** A feature branch can be merged into another development
branch. A pull request's target branch does not have to be `main`.

## 8. Development standards for AI coding assistants

When helping with SmartPark, follow these rules:

### Understand before editing

-   Inspect the relevant files before suggesting code changes.
-   Follow the project's existing naming, folder, dependency-injection,
    and coding conventions.
-   Do not assume a file, class, table, route, or property exists unless
    it is visible in the repository or confirmed by the developer.
-   Explain which files should change and why.

### Preserve existing work

-   Do not rewrite unrelated modules.
-   Do not delete existing code, database objects, migrations, or
    configuration without explaining the impact and getting approval.
-   Do not replace the team's architecture with a new architecture just
    because it is more fashionable.
-   Do not modify package versions unless required and approved.

### Database safety

-   Inspect the existing schema before creating or changing tables.
-   Do not drop, reset, or recreate a database as a routine
    troubleshooting step.
-   Never put real passwords, connection strings, API keys, or other
    secrets into source control.
-   Explain schema changes and provide safe migration or SQL steps.
-   Consider existing records and teammate environments before
    recommending destructive changes.

### Code quality

-   Prefer clear, maintainable code over unnecessary abstraction.
-   Validate input on the server.
-   Handle errors and invalid states.
-   Keep business logic out of Razor views.
-   Use view models where appropriate rather than binding sensitive
    database entities directly.
-   Avoid duplicated business rules across controllers.
-   Add or update tests when the project has an established test setup.

### Response format

For each substantial implementation task, provide:

1.  **Understanding:** What the requested feature should do.
2.  **Repository findings:** Existing files, models, and patterns that
    are relevant.
3.  **Plan:** The proposed changes.
4.  **Implementation:** Code changes with file paths.
5.  **Database impact:** Any schema or data changes, or state clearly
    that none are needed.
6.  **Testing:** Exact steps to verify the result.
7.  **Integration notes:** Dependencies on other modules or teammates.
8.  **Open questions:** Only questions that block a correct
    implementation.

If a requirement is unknown, ask instead of inventing a business rule.

## 9. Current project facts versus items to confirm

### Confirmed from the project discussion

-   The project is called **SmartPark**.
-   It is a car parking management system for a supermarket.
-   It is a team project.
-   The known roles are Super Admin, Manager/Admin, Entry Checker, and
    Cashier.
-   The known technology includes ASP.NET MVC, C#, SQL Server, and
    Entity Framework.
-   The broad work areas include user management, vehicle/parking
    operations, infrastructure/membership, payment, dashboard, and
    integration.
-   The project is divided among four members as listed in section 3.

### Confirm before treating as a requirement

-   Exact ASP.NET MVC version and project type
-   .NET version and Entity Framework version
-   Database schema and relationships
-   Parking-space and vehicle workflow
-   Ticket, QR code, or number-plate handling
-   Fee calculation and payment workflow
-   Membership rules and discounts
-   Dashboard metrics and report requirements
-   Role-permission matrix
-   Receipt and reporting requirements
-   Deployment environment and production configuration
-   Test framework and acceptance criteria

## 10. Repository implementation status

The repository currently targets ASP.NET Core/.NET 10 and EF Core 10.
The SQL Server source of truth is
`Database/SmartPark_SSMS_Database.sql`; its existing payment tables are
`PaymentMethods`, `ParkingPayments`, `MembershipPayments`, and
`ParkingRefunds`.

The empty `Data/ApplicationDbContext.cs` scaffold was replaced with an
`IdentityDbContext<User, Role, string>` mapped to the existing SQL Server
Identity tables. `Program.cs` registers that context, ASP.NET Core
Identity, and authentication middleware. Username/password login,
logout, access-denied handling, and an opt-in environment-configured
Cashier bootstrap are implemented. Anonymous `/Payments` requests now
redirect to `/Account/Login` rather than returning an unhandled 401. The
clean-install SQL seed includes the known Cashier role. Public
registration remains disabled; Member 1 still owns user administration
and custom account lifecycle rules.

The payment workspace supports a recent-payment ledger and manual
recording from existing parking-session or membership fee records.
Amounts are loaded from those records rather than accepted from the
browser. Parking payments require a saved positive session fee; the team
still needs to confirm whether payment is before or after vehicle exit.
Payment recording requires an authenticated `Cashier` role and
the current database user ID. The clean-install SQL seed now includes
`Cashier`; an optional first Cashier user can be configured through local
User Secrets. Existing schema-versioned databases are not automatically
changed, so add the role through the approved database process if needed.
Coordinate the full role-permission matrix with Member 1.

Parking payments depend on Member 3's session and fee calculation.
Membership payments depend on Member 4's membership
records. The app does not process bank/card/QR provider payments, issue
approved fiscal receipt numbers, or create/refund/correct financial
records. These remain blocked on approved team rules and integrations.

## 11. First steps for a new AI coding session

Before writing code, ask the developer for or inspect:

-   The repository tree and solution/project files
-   The relevant controller, model, view, and service files
-   The current database schema or EF models
-   The branch name and target integration branch
-   The exact feature being implemented
-   Any related teammate-owned module or agreed interface

Then summarize the existing implementation and propose the smallest safe
change.

------------------------------------------------------------------------

**Document status:** Project context and current implementation notes.
This is not a complete approved requirements specification. Update it
as the team confirms business rules and implementation details.
