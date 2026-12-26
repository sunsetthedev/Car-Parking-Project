# SmartPark – Four-Member Parking Management Project

SmartPark is a four-member ASP.NET Core MVC project for supermarket parking operations. The team allocation below is retained; module work that depends on a teammate's confirmed contract is intentionally left for integration.

## Requirements
- .NET 10 SDK (x64)
- ASP.NET Core Runtime 10 (x64) is included with the SDK
- SQL Server / SQL Server Express / LocalDB
- A SQL Server login with permission to create a database and tables

## Database source of truth
`Database/SmartPark_SSMS_Database.sql` is the current SQL Server schema and is aligned to `SmartPark_Full_Final_ERD.drawio`:
- 22 business tables represented in the ERD.
- 4 additional ASP.NET Core Identity support tables: `UserClaims`, `UserLogins`, `RoleClaims`, `UserTokens`.
- `SecurityLogs` for the integrated security event log.
- 27 tables expected in total.
- The parking-area relationship is `ParkingFloors -> ParkingZones -> ParkingSpots`.
- `ParkingSpots` stores `ParkingZoneId`; it does not duplicate `ParkingFloorId`.
- `ParkingRates` is the global parking rate table and has no `ParkingZoneId`.
- No `Expenses` or `ExpenseCategories` tables are created.

The SQL script includes the ERD columns, primary keys, foreign keys and unique keys, plus identity-store support columns required by ASP.NET Core Identity. It seeds role names and payment methods only. No default credentials, membership fees, or global hourly rate are hard-coded; the optional first Admin and Cashier accounts are configured locally as described below.

## First run
1. Open `SmartPark.sln` or `SmartPark.csproj` in Visual Studio.
2. The checked-in configuration uses Windows authentication with LocalDB and safely auto-creates `SmartParkDB` on first run when it is absent or empty.
3. If using another SQL Server instance, set `ConnectionStrings:MasterConnection` to that server's `master` database and `ConnectionStrings:SmartPark` to `SmartParkDB`. Keep credentials out of tracked files; use environment variables, for example:

   ```powershell
   $env:ConnectionStrings__MasterConnection = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;"
   $env:ConnectionStrings__SmartPark = "Server=localhost;Database=SmartParkDB;Trusted_Connection=True;TrustServerCertificate=True;"
   ```

4. To disable automatic creation, set `Database:AutoCreate` to `false` and execute `Database/SmartPark_SSMS_Database.sql` in SSMS yourself. The initializer only creates the schema when the database is absent/empty and refuses to overwrite an unrecognized schema.
5. Run the project.

When enabled, `Data/DatabaseInitializer.cs` verifies the database extended-property marker `SmartParkSchemaVersion = ERD-FINAL-2026.12.14-member2-v2`. It safely upgrades a recognized v1 database by adding the optional parking-session `DriverId`, its foreign key/index, and `SecurityLogs`; it does not assume that the presence of `dbo.Users` proves the database is correct.

### First local Cashier account

The login page is available at `/Account/Login`. For a local first-run account, set these values with .NET User Secrets from the project directory; the password is stored outside the repository:

```powershell
dotnet user-secrets set "BootstrapCashier:UserName" "cashier"
dotnet user-secrets set "BootstrapCashier:Password" "Cashier#23"
dotnet user-secrets set "BootstrapCashier:Email" "cashier@example.com"
dotnet user-secrets set "BootstrapCashier:FullName" "Local Cashier"
```

The bootstrap creates a Cashier role and account only when the username does not already exist. It will not reset an existing password or grant Cashier access to an existing non-Cashier account. If the active Cashier already exists without an email, the bootstrap sets the configured email; it reports an error rather than replacing a different existing email. After the first successful startup, remove the local bootstrap secrets if they are no longer needed:

```powershell
dotnet user-secrets remove "BootstrapCashier:UserName"
dotnet user-secrets remove "BootstrapCashier:Password"
dotnet user-secrets remove "BootstrapCashier:Email"
dotnet user-secrets remove "BootstrapCashier:FullName"
```

### First local Admin account

Configure an initial Admin account locally with User Secrets before the first application startup. The password is stored outside the repository:

```powershell
dotnet user-secrets set "BootstrapAdmin:UserName" "admin"
dotnet user-secrets set "BootstrapAdmin:Password" "Admin#23"
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com"
dotnet user-secrets set "BootstrapAdmin:FullName" "SmartPark Administrator"
```

The bootstrap creates the Admin account only when the username does not already exist. It will not reset an existing password or grant Admin access to an existing non-Admin account. If the active Admin already exists without an email, the bootstrap sets the configured email; it reports an error rather than replacing a different existing email. Once the Admin can sign in and manage users, remove the bootstrap secrets if they are no longer needed:

```powershell
dotnet user-secrets remove "BootstrapAdmin:UserName"
dotnet user-secrets remove "BootstrapAdmin:Password"
dotnet user-secrets remove "BootstrapAdmin:Email"
dotnet user-secrets remove "BootstrapAdmin:FullName"
```

See [USAGE.md](USAGE.md) for the application workflow and role capabilities.

## Important: existing SmartParkDB from the previous SQL file
The earlier SQL file created a different schema. This updated clean installer will not alter, drop or overwrite that existing database. If `SmartParkDB` already contains tables without the expected schema marker, the application stops with a clear error rather than silently using the wrong schema.

Before moving to the new schema:
1. Back up the existing `SmartParkDB` in SSMS.
2. Confirm the old database contains no data your team needs.
3. Only after the backup is verified and the team confirms the old data is not needed, delete the old `SmartParkDB` database in SSMS.
4. Run the new SQL file in SSMS, or start the application with database auto-creation enabled.

Do not run this clean-install script over an existing older schema. It is not an in-place data migration script.

## ERD-to-model file mapping
Business models are under `Models/Business/`. Identity and security-log mappings are in `Data/ApplicationDbContext.cs`; parking, membership, vehicle, and payment mappings are in `Data/Business/SmartParkBusinessDbContext.cs`.

| C# model file | SQL Server table |
|---|---|
| `Models/User.cs` | `dbo.Users` |
| `Models/Role.cs` | `dbo.Roles` |
| `Models/Business/Customer.cs` | `dbo.Customers` |
| `Models/Business/Driver.cs` | `dbo.Drivers` |
| `Models/Business/Vehicle.cs` | `dbo.Vehicles` |
| `Models/Business/VehicleDriver.cs` | `dbo.VehicleDrivers` |
| `Models/Business/ParkingFloor.cs` | `dbo.ParkingFloors` |
| `Models/Business/ParkingZone.cs` | `dbo.ParkingZones` |
| `Models/Business/ParkingSpot.cs` | `dbo.ParkingSpots` |
| `Models/Business/ParkingRate.cs` | `dbo.ParkingRates` |
| `Models/Business/MembershipPlan.cs` | `dbo.MembershipPlans` |
| `Models/Business/Membership.cs` | `dbo.ParkingMemberships` |
| `Models/Business/ParkingSession.cs` | `dbo.ParkingSessions` |
| `Models/Business/ParkingSpotHistory.cs` | `dbo.ParkingSpotHistories` |
| `Models/Business/MembershipPayment.cs` | `dbo.MembershipPayments` |
| `Models/Business/ParkingPayment.cs` | `dbo.ParkingPayments` |
| `Models/Business/PaymentMethod.cs` | `dbo.PaymentMethods` |

`UserRoles` and the four Identity support tables are managed through the Identity configuration. There is no single `dbo.Payments` table: membership and parking payments are stored separately.

## Run SQL separately in SSMS
Open `Database/SmartPark_SSMS_Database.sql` and execute it in SQL Server Management Studio. The script reports the total table count and table names at the end.

## Member allocation
- **Member 1:** Authentication, Users/Admin, Dashboard, Shared UI, database integration.
- **Member 2:** Parking Zones, Parking Slots/Spots, Parking Rates.
- **Member 3:** Vehicles, Parking Entry/Exit, Parking Sessions, Fee Calculation.
- **Member 4:** Membership Plans, Memberships, Payments, Notifications.

Shared files such as `Program.cs`, `Data/*DbContext`, `DatabaseInitializer.cs`, the database schema and shared UI remain under Member 1's coordination as described in the work-allocation document.

## GitHub workflow
Use the agreed feature branches:
- `feature/member1-core-ui`
- `feature/member2-parking-area`
- `feature/member3-vehicle-parking`
- `feature/member4-membership-payment`

Do not push `bin/`, `obj/`, local database files, passwords or private connection strings. Work in a feature branch and submit a Pull Request to `main` for review.

## Current implementation status
Customers can register their own account, register vehicles, and request an active membership plan for one of their vehicles. During membership request, Cash is the currently enabled payment option; the customer pays at the cashier, and the membership activates when the Cashier records the payment. KBZ Pay is intentionally disabled until the real merchant QR is provided. Parking zones and numbered spots can be generated in batches from Parking Zones → Quick setup.

The Cashier desk lists pending membership activations and parking sessions awaiting payment. Cashiers calculate parking fees from the session's saved hourly rate and configured billing unit (each started unit is prorated from the hourly rate), subtract free minutes, apply the membership discount, and add an approved lost-ticket fee. They collect cash, record the payment, and complete vehicle exit. Membership payment activates a pending membership exactly once. Staff handle vehicle entry, verify membership and license plates, and can choose a compatible available spot or use automatic assignment. The entry screen lists the matching spots' availability. Payment entries are immutable from the UI; receipt identifiers are internal references, not fiscal receipt numbering. No online payment gateway or KBZ QR verification is implemented.

`ApplicationDbContext` now derives from `IdentityDbContext<User, Role, string>` and maps Identity to the existing SQL tables (`Users`, `Roles`, `UserRoles`, `UserClaims`, `UserLogins`, `RoleClaims`, and `UserTokens`). It is registered with EF Core and ASP.NET Core Identity in `Program.cs`. Separate customer sign-in and customer self-registration are available; public registration assigns only the Customer role. Staff accounts remain administrator-provisioned, and the custom active-user check is applied at sign-in.

Anonymous requests to `/Payments` are redirected to the staff login page; signed-in users without the Admin or Cashier role see an Access Denied page. The clean-install SQL seed includes Cashier. Existing schema-versioned databases are not automatically altered, so add the role through the approved database process if needed. The cashier handles exit fees and manually received cash; payment provider verification remains unavailable.

The project builds with the installed .NET SDK. The SQL Server schema was not initialized or modified during implementation, so verify database connectivity and the payment workflows against a disposable/test database after the teammate-owned dependencies are integrated.
