# SmartPark – Four-Member Starter Project

This ZIP keeps the agreed folder/file allocation for all four members. Module controllers, business models, services, ViewModels and module views remain starter placeholders; feature logic has not been implemented.

## Requirements
- .NET 10 SDK (x64)
- ASP.NET Core Runtime 10 (x64) is included with the SDK
- SQL Server / SQL Server Express / LocalDB
- A SQL Server login with permission to create a database and tables

## Database source of truth
`Database/SmartPark_SSMS_Database.sql` is the current SQL Server schema and is aligned to `SmartPark_Full_Final_ERD.drawio`:
- 22 business tables represented in the ERD.
- 4 additional ASP.NET Core Identity support tables: `UserClaims`, `UserLogins`, `RoleClaims`, `UserTokens`.
- 26 tables expected in total.
- The parking-area relationship is `ParkingFloors -> ParkingZones -> ParkingSpots`.
- `ParkingSpots` stores `ParkingZoneId`; it does not duplicate `ParkingFloorId`.
- `ParkingRates` is the global parking rate table and has no `ParkingZoneId`.
- No `Expenses` or `ExpenseCategories` tables are created.

The SQL script includes the ERD columns, primary keys, foreign keys and unique keys, plus identity-store support columns required by ASP.NET Core Identity. It seeds role names and payment methods only. An Admin login account, membership fees, and the actual global hourly rate must be configured by the project team; no password or unapproved fee is hard-coded.

## First run
1. Open `SmartPark.sln` or `SmartPark.csproj` in Visual Studio.
2. Update `ConnectionStrings:MasterConnection` in `appsettings.json` for your SQL Server instance.
3. Keep `Database:AutoCreate` set to `true`.
4. Run the project.

On first start, `Data/DatabaseInitializer.cs` runs the SQL file. It verifies the database extended-property marker `SmartParkSchemaVersion = ERD-FINAL-2026.12.12-v1`; it does not assume that the presence of `dbo.Users` proves the database is correct.

## Important: existing SmartParkDB from the previous SQL file
The earlier SQL file created a different schema. This updated clean installer will not alter, drop or overwrite that existing database. If `SmartParkDB` already contains tables without the expected schema marker, the application stops with a clear error rather than silently using the wrong schema.

Before moving to the new schema:
1. Back up the existing `SmartParkDB` in SSMS.
2. Confirm the old database contains no data your team needs.
3. Only after the backup is verified and the team confirms the old data is not needed, delete the old `SmartParkDB` database in SSMS.
4. Run the new SQL file in SSMS, or start the application with database auto-creation enabled.

Do not run this clean-install script over an existing older schema. It is not an in-place data migration script.

## ERD-to-model file mapping
The file names in the group allocation are retained. Where the C# model name differs from the physical SQL table name, Member 1 should configure the EF Core table mapping accordingly:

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
| `Models/Business/ParkingSlot.cs` | `dbo.ParkingSpots` |
| `Models/Business/ParkingRate.cs` | `dbo.ParkingRates` |
| `Models/Business/MembershipPlan.cs` | `dbo.MembershipPlans` |
| `Models/Business/Membership.cs` | `dbo.ParkingMemberships` |
| `Models/Business/ParkingSession.cs` | `dbo.ParkingSessions` |
| `Models/Business/ParkingSpotHistory.cs` | `dbo.ParkingSpotHistories` |
| `Models/Business/MembershipPayment.cs` | `dbo.MembershipPayments` |
| `Models/Business/ParkingPayment.cs` | `dbo.ParkingPayments` |
| `Models/Business/ParkingRefund.cs` | `dbo.ParkingRefunds` |
| `Models/Business/PaymentMethod.cs` | `dbo.PaymentMethods` |
| `Models/Business/Notification.cs` | `dbo.Notifications` |
| `Models/Business/EmailLog.cs` | `dbo.EmailLogs` |
| `Models/Business/AuditLog.cs` | `dbo.AuditLogs` |

`UserRoles` and the four Identity support tables are managed through the Identity configuration. There is no single `dbo.Payments` table: membership payments, parking payments and refunds are stored separately. `Payment.cs` remains in the requested file structure as a shared payment abstraction/DTO placeholder unless the team decides to remove or repurpose it.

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
This is still a starter structure, not a completed application. Login, CRUD, EF Core mappings, migrations, fee calculation, payment processing and notification logic must be implemented by the assigned members. The SQL installer and ZIP structure were reviewed in this environment, but the .NET application could not be built or run here because the .NET SDK / SQL Server runtime is not available in the working environment.
