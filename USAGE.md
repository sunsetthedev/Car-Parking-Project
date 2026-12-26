# SmartPark Usage Guide

## Start the application

1. Install the .NET 10 SDK and have a SQL Server instance available.
2. Configure `ConnectionStrings:SmartPark` for the application database and `ConnectionStrings:MasterConnection` for the SQL Server `master` database. Keep connection credentials in User Secrets or environment variables, not in tracked files.
3. Before first launch, configure the local Admin bootstrap credentials as described in [README.md](README.md#first-local-admin-account). The Admin account is created at startup; no default username or password is shipped with the project.
   If configuring a first-run Cashier account too, set its `BootstrapCashier:Email` along with its username and password; the project requires unique, valid emails for accounts.
4. From the project directory, run:

   ```sh
   dotnet run --project SmartPark.csproj
   ```

5. Open the HTTPS URL printed by `dotnet run` and sign in at `/Account/Login`.

Database auto-creation is controlled by `Database:AutoCreate`. When enabled, the app creates a new database from `Database/SmartPark_SSMS_Database.sql`; it refuses to overwrite an existing unrecognized schema. See [README.md](README.md#important-existing-smartparkdb-from-the-previous-sql-file) before using an existing database.

## Admin first-run setup

In the project directory, set the username and a strong, unique password in local User Secrets:

```sh
dotnet user-secrets set "BootstrapAdmin:UserName" "admin"
dotnet user-secrets set "BootstrapAdmin:Password" "<choose-a-strong-local-password>"
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com"
dotnet user-secrets set "BootstrapAdmin:FullName" "SmartPark Administrator"
```

The bootstrap requires a username, password, and email. It is idempotent for an already-active Admin account: it does not reset passwords or elevate an existing non-Admin account. If that Admin has no email yet, startup sets the configured email; if it has a different email, startup reports an error rather than replacing it. If the configured username is already in use by an inactive or non-Admin account, startup also reports an error. After confirming the Admin can sign in, remove these secrets if startup bootstrapping is no longer required:

```sh
dotnet user-secrets remove "BootstrapAdmin:UserName"
dotnet user-secrets remove "BootstrapAdmin:Password"
dotnet user-secrets remove "BootstrapAdmin:Email"
dotnet user-secrets remove "BootstrapAdmin:FullName"
```

Do not put real passwords in `appsettings.json`, SQL scripts, or source control.

## Main workflows

- **Admin:** Use the management navigation to maintain customers, drivers, vehicles, membership plans and memberships, parking floors/zones/spots, and parking rates. Use **User Management** and **Roles** to manage staff accounts and role assignments. Security Logs, notifications, and email logs are also available to Admin users.
- **Staff:** Use **Vehicle entry**, **Active sessions**, and **Session history** for parking operations. Staff accounts need the Staff role.
- **Cashier:** Use **Payments** to record parking and membership payments. Cashier accounts need the Cashier role.
- **All signed-in users:** The account menu provides profile editing, password changes, and notifications. Use the logout action when finished.

Before testing parking entry, configure an active parking rate, floors/zones, and available spots. Membership and payment workflows also require their related plans, records, and payment methods to be configured. See [README.md](README.md) for database setup details and module-specific constraints.
