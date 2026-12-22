# SmartPark – Car Parking Management System

This repository contains the shared ASP.NET Core MVC project and the current Member 2 implementation for Customer, Vehicle, Driver and Parking Operations. The other members' folders are retained for integration; some of their controllers, services and views are still starter scaffolds and must be completed by the responsible members.

## Requirements

- .NET 10 SDK (x64)
- Visual Studio with ASP.NET and web development workload, or the .NET CLI
- SQL Server, SQL Server Express or LocalDB
- A SQL Server account with permission to create the database and tables for a clean install

## Open and build

Use either solution entry point; both target the same project:

- Recommended: `Car-Parking-Project.slnx`
- Compatibility: `SmartPark.sln`

Both use `Car-Parking-Project.csproj`. Restore NuGet packages, then build the solution. Do not run `Update-Database`: this project uses the supplied SSMS SQL installer rather than the old default `AspNet*` migration schema.

## Database setup

The database name is `SmartParkDB`. Update the connection strings in `appsettings.json` to match the SQL Server instance on your computer.

### New installation

1. Back up any database already named `SmartParkDB` before replacing it.
2. In SSMS, open and execute `Database/SmartPark_SSMS_Database.sql`.
3. Confirm the script completes and reports the expected 26 tables (22 ERD business tables plus four Identity support tables).
4. Start the application.

The clean-install script creates the current schema version `ERD-FINAL-2026.12.14-member2-v2`. It will not drop or overwrite a database containing a different schema version.

### Existing database created from the previous v1 script

1. Back up `SmartParkDB`.
2. Execute `Database/Member2_Database_Update.sql` against that database.
3. This additive update adds nullable `ParkingSessions.DriverId`, its foreign key and index, and updates the schema-version marker. It preserves existing rows.
4. Do not execute the clean-install script over the existing database.

### Optional automatic database creation

`Database:AutoCreate` is `false` by default, so the application will not create or change a database without an explicit setting. To let the application run the clean installer automatically, set it to `true` and ensure `ConnectionStrings:MasterConnection` points to the appropriate SQL Server `master` database with create-database permissions. The automatic installer only supports a new/empty database or the exact expected schema version; it refuses to overwrite a different schema.

## Member 2 scope

The implemented Member 2 module includes:

- Customer registration, generated Member Number, search, details, update and soft delete.
- Vehicle CRUD, plate search and optional Customer ownership for Walk-in vehicles.
- Driver CRUD and many-to-many Vehicle–Driver assignment with an optional primary driver.
- Staff vehicle entry, membership verification, parking spot allocation, ticket generation/printing, active parking, exit, parking history and spot transfer.
- Lost-ticket report and Admin approval workflow.
- Parking-session driver association using nullable `ParkingSessions.DriverId`.
- Exit safeguards that require fee calculation, successful payment for positive fees, and Admin approval for lost tickets.

Customer, Vehicle and Driver administration is restricted to the Admin role. Parking entry and exit are restricted to Staff. Admin can review active sessions, history and approve lost-ticket reports.

## Reference data needed before entry testing

The SQL installer intentionally does not seed operational rates, membership plans or parking layout records. Before testing entry, configure:

- At least one active row in `dbo.ParkingRates`.
- An active Walk-in zone (zone name contains `Walk-in`, `Walkin` or `Walk In`) with available Standard spots.
- An active non-Walk-in Standard zone for Normal members.
- VIP spots for VIP members. VIP allocation can fall back to Standard spots.
- A Reserved spot assigned to each Owned membership.
- Membership plan and membership data through the relevant module. Normal membership `AgreedFreeMinutes` should be set to the agreed benefit amount (the current Member 2 guidance uses 120 minutes).
- Valid Admin and Staff accounts with matching Identity roles.

The spot allocator requires the spot status to be `Available`, `IsAvailableForUse = 1`, the zone to be active, and the parent floor to be active.

## Member 4 payment integration

Before a paid exit can complete, the payment workflow must calculate and save `ParkingSessions.ParkingFee`. If the fee is greater than zero, it must also create a successful `dbo.ParkingPayments` row with `PaymentStatus = N'Paid'`. A zero-fee session can exit without a payment row. A lost-ticket session additionally requires Admin approval before exit; the Member 4 fee workflow should include the saved `AppliedLostTicketFee` in the amount due.

## GitHub handover

The distributable ZIP intentionally excludes `.git` metadata so it cannot carry an unfinished local merge state into another working copy. To use these files in your existing GitHub clone, keep the clone's `.git` folder, copy the updated project files over it, review `git status`, build and test, then commit and push only your own branch. Do not overwrite another member's unrelated changes.

## UI/UX refresh

The current UI refresh introduces a responsive SmartPark workspace shell, role-aware navigation, improved Customer / Vehicle / Driver directories, clearer parking-entry and exit workflows, better active-session and history tables, and a print-friendly parking ticket. The presentation layer is updated without changing Member 2's business-service or database rules. Refresh styles and navigation behavior are isolated in `wwwroot/css/smartpark-refresh.css` and `wwwroot/js/smartpark-refresh.js`; existing `site.css` and `site.js` ownership placeholders remain intact. The shared `_Layout.cshtml` has been updated to load the refresh assets and should be coordinated with the shared-UI owner during integration.
