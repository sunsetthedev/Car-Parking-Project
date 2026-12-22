# Member 2 – Customer, Vehicle, Driver & Parking Operations

This folder contains the completed Member 2 module for the SmartPark ASP.NET Core MVC project. It uses the shared `SmartParkDB` schema from SSMS.

## Included responsibilities

- Customer registration, automatic Member Number, search, details, edit and soft delete (Admin only).
- Vehicle CRUD and plate search (Admin only). A vehicle can belong to one Customer; `CustomerId = NULL` is used for Walk-in vehicles.
- Driver CRUD and Vehicle–Driver assignment (Admin only), including multiple drivers per vehicle and one optional primary driver.
- Staff vehicle entry and exit, ticket generation/printing, spot transfer and parking operations. Admin can review active sessions, history and lost-ticket reports.
- Membership verification by vehicle plate. Active membership uses the assigned membership plan; an expired or non-member vehicle uses the Walk-in rate.
- Lost-ticket reporting by Staff and approval by Admin. A lost-ticket session cannot exit until it has been approved.
- Parking-session records save the selected `DriverId` as well as the Vehicle, Membership, Parking Spot, Staff account and immutable rate/free-time/discount snapshots.
- Exit is protected by the shared Member 4 payment tables: `ParkingSessions.ParkingFee` must be calculated first, and a positive fee requires a `ParkingPayments` row with `PaymentStatus = 'Paid'`. A zero-fee session can exit without a payment row. Lost-ticket approval is also required before exit.

## Important database change

Member 2 now records the actual driver for each parking entry. The shared SQL schema therefore adds a nullable `DriverId` column and a foreign key on `dbo.ParkingSessions`. It is nullable because Walk-in vehicles may have no driver profile in the system.

### If installing SmartParkDB for the first time

1. Open `Database/SmartPark_SSMS_Database.sql` in SSMS.
2. Select the `SmartParkDB` connection and execute the script.
3. The script creates the database and all shared tables. It does not seed parking floors, zones, spots, membership plans or the active parking rate. Those reference records must be set up by the relevant Admin / group member.

### If SmartParkDB already exists from the previous v1 script

1. Back up `SmartParkDB` first.
2. Open `Database/Member2_Database_Update.sql` in SSMS and execute it against the existing database.
3. This is an additive update: it adds `ParkingSessions.DriverId`, its foreign key and index, and advances the schema-version marker. It does not delete existing records.
4. Do not re-run the clean-install script against a database that already contains tables.

## Required setup data before testing entry

- At least one active row in `dbo.ParkingRates`.
- A Walk-in zone whose `ParkingZones.ZoneName` contains `Walk-in`, `Walkin` or `Walk In`, with available Standard spots (`ParkingSpots.SpotType = 1`). Walk-in and expired-membership entries use this zone.
- A non-Walk-in Standard zone with Standard spots for active Normal memberships.
- VIP spots (`SpotType = 2`) for VIP memberships. The allocator prefers VIP spots and can use Standard spots if a VIP spot is unavailable.
- Owned membership must have a reserved spot (`SpotType = 3`) in `ParkingMemberships.ReservedParkingSpotId`.
- Membership plans and memberships must be configured by the Membership module. `AgreedFreeMinutes` is read from the membership record; set the Normal plan's agreed free minutes to 120 to apply the current two-hour benefit.
- Member 4's payment workflow must write the calculated amount to `ParkingSessions.ParkingFee` and record successful payments in `ParkingPayments` with `PaymentStatus = N'Paid'`. The Member 2 exit service checks these values again on the server before releasing a spot. For an approved lost ticket, Member 4 should include the saved `AppliedLostTicketFee` in the amount due.
- The SQL installer seeds the Admin, Staff, Member and Owner roles. User accounts are created by the Identity / user-security module.

The Parking Zone and Spot module must mark a spot `Available`, `IsAvailableForUse = 1`, and its zone `IsActive = 1` for the allocator to use it.

## Run in Visual Studio

1. Open `Car-Parking-Project.slnx` (or the `.csproj`) in Visual Studio.
2. Confirm that the connection string in `appsettings.json` points to the SQL Server / LocalDB instance where `SmartParkDB` was installed.
3. Restore NuGet packages and build the solution.
4. Sign in with an account that has the `Admin` or `Staff` role.
5. Admin maintains Customers, Vehicles, Drivers and their relationships. Staff uses Parking Operations for Entry, Active Parking and Exit.

The supplied database is created by the SSMS script. The old EF Identity migration files have been removed because they targeted the default `AspNetUsers` schema and did not match the shared `dbo.Users` / `dbo.Roles` database. Do **not** run `Update-Database` for this project; use the SQL scripts above.

## Git branch handover

The uploaded repository was on branch `feature/vehicle-parking-op`. This repaired ZIP intentionally excludes `.git` metadata to avoid carrying the unfinished merge state into another working copy. If you already have the repository cloned, keep its existing `.git` folder and copy these project files into that clone; do not overwrite the `.git` folder. Then review the changes and run:

```powershell
git status
git branch --show-current
git add Controllers/CustomersController.cs Controllers/DriversController.cs Controllers/ParkingSessionsController.cs Controllers/VehiclesController.cs Data/ApplicationDbContext.cs Models/ApplicationUser.cs Models/Customer.cs Models/Driver.cs Models/ParkingSession.cs Models/ParkingSpotHistory.cs Models/Vehicle.cs Models/VehicleDriver.cs Program.cs appsettings.json Database Interfaces Services ViewModels Views/Customers Views/Drivers Views/ParkingSessions Views/Vehicles Views/Shared/_Layout.cshtml Views/Shared/_LoginPartial.cshtml README-MEMBER2.md
git add -A -- Data/Migrations
git status --short
git diff --cached --stat
git commit -m "Complete Member 2 vehicle and parking operations"
git push origin feature/vehicle-parking-op
```

If your branch has a different name, use the name shown by `git branch --show-current` in the final push command. Review the staged files before committing so you do not include unrelated edits from other members.

## Verification note

The source has been reviewed for consistency with the uploaded SQL schema and Member 2 requirements. The current execution environment does not have the .NET SDK / MSBuild installed, so a local `dotnet build` could not be run here. Run **Build > Build Solution** in Visual Studio after applying the SQL update.

## UI/UX refresh

The Member 2 screens now use a responsive SmartPark workspace layout with a role-aware navigation sidebar, mobile navigation, clearer directory summaries, improved search toolbars, consistent form controls, parking workflow guidance, more readable active-session tables and a print-focused entry ticket.

The refresh is isolated in `wwwroot/css/smartpark-refresh.css` and `wwwroot/js/smartpark-refresh.js`. The existing `wwwroot/css/site.css` and `wwwroot/js/site.js` placeholders are intentionally retained because they are shared UI ownership files. The shared layout references the new refresh assets to apply the workspace shell consistently. Coordinate the `_Layout.cshtml` change with the member responsible for shared UI before merging into `main`.
