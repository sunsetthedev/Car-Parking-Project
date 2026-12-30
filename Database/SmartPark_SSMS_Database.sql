/*
    SmartPark Car Parking Management System
    FINAL SQL Server / SSMS schema
    Reference: SmartPark_Full_Final_ERD.drawio

    Schema contract:
      - 22 ERD business tables, with the ERD column names, keys and relationships.
      - 4 additional ASP.NET Core Identity support tables:
            UserClaims, UserLogins, RoleClaims, UserTokens.
      - Total expected tables: 28, including SecurityLogs and DailyCashHandoffs.
      - ParkingFloors -> ParkingZones -> ParkingSpots.
      - ParkingRates is a global hourly rate table (not linked to ParkingZones).
      - No Expenses / ExpenseCategories tables.

    Important:
      This is a clean-install script. It will NOT drop or overwrite an existing
      SmartParkDB. If an older SmartParkDB exists without this schema version,
      the script stops safely. Back up the old database first, then rename or
      remove the old database before running this clean installer.

    MembershipType: 1=Normal, 2=VIP, 3=Owned
    ParkingSpots.SpotType: 1=Standard, 2=VIP, 3=Owned
    ParkingSessions billing: use AppliedHourlyRate, AppliedFreeMinutes,
    AppliedDiscountPercent and AppliedLostTicketFee as immutable snapshots.
*/

IF DB_ID(N'SmartParkDB') IS NULL
BEGIN
    CREATE DATABASE SmartParkDB;
END;
GO

USE SmartParkDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;

DECLARE @ExpectedSchemaVersion nvarchar(128) = N'ERD-FINAL-2026.12.14-member2-v2';
DECLARE @InstalledSchemaVersion nvarchar(128);

SELECT @InstalledSchemaVersion = CONVERT(nvarchar(128), ep.value)
FROM sys.extended_properties AS ep
WHERE ep.class = 0 AND ep.name = N'SmartParkSchemaVersion';

IF @InstalledSchemaVersion = @ExpectedSchemaVersion
BEGIN
    PRINT N'SmartParkDB already has the ERD-aligned final schema. No changes were made.';
    RETURN;
END;

IF EXISTS (SELECT 1 FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo'))
/*
Throw is getting errors.
*/
BEGIN
    THROW 51001,
      'SmartParkDB already contains tables from another schema version. This clean installer will not overwrite them. Back up the database, rename/drop the old database only after confirming it is safe, then run this script again.',
      1;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    /* =========================================================
       1. USERS, ROLES AND ASP.NET CORE IDENTITY TABLES
       ERD business tables: Users, Roles, UserRoles.
       The four additional tables support standard Identity stores.
       ========================================================= */

    CREATE TABLE dbo.Users
    (
        Id                   nvarchar(450) NOT NULL,
        FullName             nvarchar(100) NOT NULL,
        UserName             nvarchar(256) NOT NULL,
        Email                nvarchar(256) NULL,
        PasswordHash         nvarchar(max) NOT NULL,
        IsActive             bit NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        CreatedAt            datetime2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt            datetime2(0) NULL,
        DeletedAt            datetime2(0) NULL,

        /* Standard ASP.NET Core Identity fields beyond the ERD's core fields. */
        NormalizedUserName   nvarchar(256) NULL,
        NormalizedEmail      nvarchar(256) NULL,
        EmailConfirmed       bit NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT (0),
        SecurityStamp        nvarchar(max) NULL,
        ConcurrencyStamp     nvarchar(max) NULL,
        PhoneNumber          nvarchar(30) NULL,
        PhoneNumberConfirmed bit NOT NULL CONSTRAINT DF_Users_PhoneNumberConfirmed DEFAULT (0),
        TwoFactorEnabled     bit NOT NULL CONSTRAINT DF_Users_TwoFactorEnabled DEFAULT (0),
        LockoutEnd           datetimeoffset NULL,
        LockoutEnabled       bit NOT NULL CONSTRAINT DF_Users_LockoutEnabled DEFAULT (1),
        AccessFailedCount    int NOT NULL CONSTRAINT DF_Users_AccessFailedCount DEFAULT (0),

        CONSTRAINT PK_Users PRIMARY KEY (Id)
    );
    CREATE UNIQUE INDEX UX_Users_UserName ON dbo.Users(UserName);
    CREATE UNIQUE INDEX UX_Users_NormalizedUserName
        ON dbo.Users(NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;
    CREATE INDEX IX_Users_NormalizedEmail ON dbo.Users(NormalizedEmail);

    CREATE TABLE dbo.Roles
    (
        Id               nvarchar(450) NOT NULL,
        Name             nvarchar(256) NOT NULL,
        NormalizedName   nvarchar(256) NOT NULL,
        ConcurrencyStamp nvarchar(max) NULL,
        IsActive         bit NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT (1),
        CreatedAt        datetime2(0) NOT NULL CONSTRAINT DF_Roles_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt        datetime2(0) NULL,
        DeletedAt        datetime2(0) NULL,
        CONSTRAINT PK_Roles PRIMARY KEY (Id)
    );
    CREATE UNIQUE INDEX UX_Roles_NormalizedName ON dbo.Roles(NormalizedName);

    CREATE TABLE dbo.UserRoles
    (
        UserId    nvarchar(450) NOT NULL,
        RoleId    nvarchar(450) NOT NULL,
        CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_UserRoles_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId),
        CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_UserRoles_RoleId ON dbo.UserRoles(RoleId);

    CREATE TABLE dbo.UserClaims
    (
        Id         int IDENTITY(1,1) NOT NULL,
        UserId     nvarchar(450) NOT NULL,
        ClaimType  nvarchar(max) NULL,
        ClaimValue nvarchar(max) NULL,
        CONSTRAINT PK_UserClaims PRIMARY KEY (Id),
        CONSTRAINT FK_UserClaims_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_UserClaims_UserId ON dbo.UserClaims(UserId);

    CREATE TABLE dbo.UserLogins
    (
        LoginProvider       nvarchar(128) NOT NULL,
        ProviderKey         nvarchar(128) NOT NULL,
        ProviderDisplayName nvarchar(max) NULL,
        UserId              nvarchar(450) NOT NULL,
        CONSTRAINT PK_UserLogins PRIMARY KEY (LoginProvider, ProviderKey),
        CONSTRAINT FK_UserLogins_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_UserLogins_UserId ON dbo.UserLogins(UserId);

    CREATE TABLE dbo.RoleClaims
    (
        Id         int IDENTITY(1,1) NOT NULL,
        RoleId     nvarchar(450) NOT NULL,
        ClaimType  nvarchar(max) NULL,
        ClaimValue nvarchar(max) NULL,
        CONSTRAINT PK_RoleClaims PRIMARY KEY (Id),
        CONSTRAINT FK_RoleClaims_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_RoleClaims_RoleId ON dbo.RoleClaims(RoleId);

    CREATE TABLE dbo.UserTokens
    (
        UserId        nvarchar(450) NOT NULL,
        LoginProvider nvarchar(128) NOT NULL,
        Name          nvarchar(128) NOT NULL,
        Value         nvarchar(max) NULL,
        CONSTRAINT PK_UserTokens PRIMARY KEY (UserId, LoginProvider, Name),
        CONSTRAINT FK_UserTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );

    /* =========================================================
       2. CUSTOMERS, DRIVERS, VEHICLES AND VEHICLE-DRIVER LINKS
       ========================================================= */

    CREATE TABLE dbo.Customers
    (
        CustomerId   int IDENTITY(1,1) NOT NULL,
        MemberNumber nvarchar(30) NOT NULL,
        CustomerName nvarchar(100) NOT NULL,
        NRCNumber    nvarchar(50) NULL,
        PhoneNumber  nvarchar(20) NOT NULL,
        Email        nvarchar(100) NULL,
        Address      nvarchar(300) NULL,
        CreatedAt    datetime2(0) NOT NULL CONSTRAINT DF_Customers_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt    datetime2(0) NULL,
        DeletedAt    datetime2(0) NULL,
        CONSTRAINT PK_Customers PRIMARY KEY (CustomerId)
    );
    CREATE UNIQUE INDEX UX_Customers_MemberNumber ON dbo.Customers(MemberNumber);
    CREATE INDEX IX_Customers_PhoneNumber ON dbo.Customers(PhoneNumber);

    CREATE TABLE dbo.Drivers
    (
        DriverId      int IDENTITY(1,1) NOT NULL,
        DriverName    nvarchar(100) NOT NULL,
        NRCNumber     nvarchar(50) NULL,
        PhoneNumber   nvarchar(20) NOT NULL,
        Email         nvarchar(100) NULL,
        LicenseNumber nvarchar(50) NOT NULL,
        CreatedAt     datetime2(0) NOT NULL CONSTRAINT DF_Drivers_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt     datetime2(0) NULL,
        DeletedAt     datetime2(0) NULL,
        CONSTRAINT PK_Drivers PRIMARY KEY (DriverId)
    );
    CREATE UNIQUE INDEX UX_Drivers_LicenseNumber ON dbo.Drivers(LicenseNumber);

    CREATE TABLE dbo.Vehicles
    (
        VehicleId   int IDENTITY(1,1) NOT NULL,
        CustomerId  int NULL,
        PlateNumber nvarchar(20) NOT NULL,
        VehicleType nvarchar(30) NULL,
        Brand       nvarchar(50) NULL,
        Model       nvarchar(50) NULL,
        Color       nvarchar(30) NULL,
        CreatedAt   datetime2(0) NOT NULL CONSTRAINT DF_Vehicles_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt   datetime2(0) NULL,
        DeletedAt   datetime2(0) NULL,
        CONSTRAINT PK_Vehicles PRIMARY KEY (VehicleId),
        CONSTRAINT FK_Vehicles_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(CustomerId)
    );
    CREATE UNIQUE INDEX UX_Vehicles_PlateNumber ON dbo.Vehicles(PlateNumber);
    CREATE INDEX IX_Vehicles_CustomerId ON dbo.Vehicles(CustomerId);

    CREATE TABLE dbo.VehicleDrivers
    (
        VehicleDriverId int IDENTITY(1,1) NOT NULL,
        VehicleId       int NOT NULL,
        DriverId        int NOT NULL,
        IsPrimary       bit NOT NULL CONSTRAINT DF_VehicleDrivers_IsPrimary DEFAULT (0),
        CreatedAt       datetime2(0) NOT NULL CONSTRAINT DF_VehicleDrivers_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt       datetime2(0) NULL,
        DeletedAt       datetime2(0) NULL,
        CONSTRAINT PK_VehicleDrivers PRIMARY KEY (VehicleDriverId),
        CONSTRAINT FK_VehicleDrivers_Vehicles FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(VehicleId),
        CONSTRAINT FK_VehicleDrivers_Drivers FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(DriverId)
    );
    CREATE UNIQUE INDEX UX_VehicleDrivers_Vehicle_Driver ON dbo.VehicleDrivers(VehicleId, DriverId);
    CREATE UNIQUE INDEX UX_VehicleDrivers_OnePrimary
        ON dbo.VehicleDrivers(VehicleId) WHERE IsPrimary = 1 AND DeletedAt IS NULL;
    CREATE INDEX IX_VehicleDrivers_DriverId ON dbo.VehicleDrivers(DriverId);

    /* =========================================================
       3. PARKING FLOORS, ZONES AND SPOTS
       ERD path: ParkingFloors -> ParkingZones -> ParkingSpots.
       ParkingSpots intentionally has no ParkingFloorId column.
       ========================================================= */

    CREATE TABLE dbo.ParkingFloors
    (
        ParkingFloorId int IDENTITY(1,1) NOT NULL,
        FloorName      nvarchar(50) NOT NULL,
        IsActive       bit NOT NULL CONSTRAINT DF_ParkingFloors_IsActive DEFAULT (1),
        CreatedAt      datetime2(0) NOT NULL CONSTRAINT DF_ParkingFloors_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(0) NULL,
        DeletedAt      datetime2(0) NULL,
        CONSTRAINT PK_ParkingFloors PRIMARY KEY (ParkingFloorId)
    );
    CREATE UNIQUE INDEX UX_ParkingFloors_FloorName ON dbo.ParkingFloors(FloorName);

    CREATE TABLE dbo.ParkingZones
    (
        ParkingZoneId  int IDENTITY(1,1) NOT NULL,
        ParkingFloorId int NOT NULL,
        ZoneName       nvarchar(50) NOT NULL,
        Description    nvarchar(200) NULL,
        IsActive       bit NOT NULL CONSTRAINT DF_ParkingZones_IsActive DEFAULT (1),
        CreatedAt      datetime2(0) NOT NULL CONSTRAINT DF_ParkingZones_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(0) NULL,
        DeletedAt      datetime2(0) NULL,
        CONSTRAINT PK_ParkingZones PRIMARY KEY (ParkingZoneId),
        CONSTRAINT FK_ParkingZones_ParkingFloors FOREIGN KEY (ParkingFloorId) REFERENCES dbo.ParkingFloors(ParkingFloorId)
    );
    CREATE UNIQUE INDEX UX_ParkingZones_Floor_ZoneName ON dbo.ParkingZones(ParkingFloorId, ZoneName);
    CREATE INDEX IX_ParkingZones_ParkingFloorId ON dbo.ParkingZones(ParkingFloorId);

    CREATE TABLE dbo.ParkingSpots
    (
        ParkingSpotId     int IDENTITY(1,1) NOT NULL,
        ParkingZoneId     int NOT NULL,
        SpotNumber        nvarchar(20) NOT NULL,
        SpotType          tinyint NOT NULL,
        SpotStatus        nvarchar(20) NOT NULL CONSTRAINT DF_ParkingSpots_SpotStatus DEFAULT (N'Available'),
        IsAvailableForUse bit NOT NULL CONSTRAINT DF_ParkingSpots_IsAvailableForUse DEFAULT (1),
        CreatedAt         datetime2(0) NOT NULL CONSTRAINT DF_ParkingSpots_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt         datetime2(0) NULL,
        DeletedAt         datetime2(0) NULL,
        CONSTRAINT PK_ParkingSpots PRIMARY KEY (ParkingSpotId),
        CONSTRAINT FK_ParkingSpots_ParkingZones FOREIGN KEY (ParkingZoneId) REFERENCES dbo.ParkingZones(ParkingZoneId),
        CONSTRAINT CK_ParkingSpots_SpotType CHECK (SpotType IN (1,2,3)),
        CONSTRAINT CK_ParkingSpots_SpotStatus CHECK (SpotStatus IN (N'Available',N'Occupied',N'Reserved',N'Maintenance'))
    );
    CREATE UNIQUE INDEX UX_ParkingSpots_Zone_SpotNumber ON dbo.ParkingSpots(ParkingZoneId, SpotNumber);
    CREATE INDEX IX_ParkingSpots_Zone_Status ON dbo.ParkingSpots(ParkingZoneId, SpotStatus);

    /* =========================================================
       4. MEMBERSHIP PLANS AND GLOBAL PARKING RATES
       ========================================================= */

    CREATE TABLE dbo.MembershipPlans
    (
        MembershipPlanId int IDENTITY(1,1) NOT NULL,
        PlanName         nvarchar(100) NOT NULL,
        MembershipType   tinyint NOT NULL,
        DurationMonths   int NOT NULL,
        MembershipFee    decimal(18,2) NOT NULL,
        FreeMinutes      int NOT NULL,
        DiscountPercent  decimal(5,2) NOT NULL,
        IsActive         bit NOT NULL CONSTRAINT DF_MembershipPlans_IsActive DEFAULT (1),
        CreatedAt        datetime2(0) NOT NULL CONSTRAINT DF_MembershipPlans_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt        datetime2(0) NULL,
        DeletedAt        datetime2(0) NULL,
        CONSTRAINT PK_MembershipPlans PRIMARY KEY (MembershipPlanId),
        CONSTRAINT CK_MembershipPlans_MembershipType CHECK (MembershipType IN (1,2,3)),
        CONSTRAINT CK_MembershipPlans_Duration CHECK (DurationMonths > 0),
        CONSTRAINT CK_MembershipPlans_Fee CHECK (MembershipFee >= 0),
        CONSTRAINT CK_MembershipPlans_FreeMinutes CHECK (FreeMinutes >= 0),
        CONSTRAINT CK_MembershipPlans_Discount CHECK (DiscountPercent BETWEEN 0 AND 100)
    );
    CREATE UNIQUE INDEX UX_MembershipPlans_PlanName ON dbo.MembershipPlans(PlanName);

    CREATE TABLE dbo.ParkingRates
    (
        ParkingRateId     int IDENTITY(1,1) NOT NULL,
        HourlyRate        decimal(18,2) NOT NULL,
        BillingUnitMinutes int NOT NULL CONSTRAINT DF_ParkingRates_BillingUnitMinutes DEFAULT (60),
        LostTicketFee     decimal(18,2) NOT NULL,
        IsActive          bit NOT NULL CONSTRAINT DF_ParkingRates_IsActive DEFAULT (1),
        CreatedAt         datetime2(0) NOT NULL CONSTRAINT DF_ParkingRates_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt         datetime2(0) NULL,
        DeletedAt         datetime2(0) NULL,
        CONSTRAINT PK_ParkingRates PRIMARY KEY (ParkingRateId),
        CONSTRAINT CK_ParkingRates_HourlyRate CHECK (HourlyRate >= 0),
        CONSTRAINT CK_ParkingRates_BillingUnit CHECK (BillingUnitMinutes > 0),
        CONSTRAINT CK_ParkingRates_LostTicketFee CHECK (LostTicketFee >= 0)
    );
    CREATE UNIQUE INDEX UX_ParkingRates_OneActiveGlobalRate ON dbo.ParkingRates(IsActive) WHERE IsActive = 1;

    /* =========================================================
       5. PARKING MEMBERSHIPS AND PARKING SESSIONS
       ========================================================= */

    CREATE TABLE dbo.ParkingMemberships
    (
        ParkingMembershipId   int IDENTITY(1,1) NOT NULL,
        VehicleId             int NOT NULL,
        MembershipPlanId      int NOT NULL,
        ReservedParkingSpotId int NULL,
        AgreedFee             decimal(18,2) NOT NULL,
        AgreedFreeMinutes     int NOT NULL,
        AgreedDiscountPercent decimal(5,2) NOT NULL,
        StartDate             datetime2(0) NOT NULL,
        ExpiryDate            datetime2(0) NOT NULL,
        MembershipStatus      nvarchar(20) NOT NULL,
        CreatedAt             datetime2(0) NOT NULL CONSTRAINT DF_ParkingMemberships_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt             datetime2(0) NULL,
        SoldByUserId          nvarchar(450) NOT NULL,
        CancelledAt           datetime2(0) NULL,
        CancelledByUserId     nvarchar(450) NULL,
        CancellationReason    nvarchar(250) NULL,
        CONSTRAINT PK_ParkingMemberships PRIMARY KEY (ParkingMembershipId),
        CONSTRAINT FK_ParkingMemberships_Vehicles FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(VehicleId),
        CONSTRAINT FK_ParkingMemberships_MembershipPlans FOREIGN KEY (MembershipPlanId) REFERENCES dbo.MembershipPlans(MembershipPlanId),
        CONSTRAINT FK_ParkingMemberships_ReservedParkingSpots FOREIGN KEY (ReservedParkingSpotId) REFERENCES dbo.ParkingSpots(ParkingSpotId),
        CONSTRAINT FK_ParkingMemberships_SoldByUsers FOREIGN KEY (SoldByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT FK_ParkingMemberships_CancelledByUsers FOREIGN KEY (CancelledByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_ParkingMemberships_Status CHECK (MembershipStatus IN (N'Pending',N'Active',N'Expired',N'Cancelled',N'Suspended')),
        CONSTRAINT CK_ParkingMemberships_Dates CHECK (ExpiryDate >= StartDate),
        CONSTRAINT CK_ParkingMemberships_Discount CHECK (AgreedDiscountPercent BETWEEN 0 AND 100)
    );
    CREATE INDEX IX_ParkingMemberships_Vehicle_Status ON dbo.ParkingMemberships(VehicleId, MembershipStatus, ExpiryDate);
    CREATE INDEX IX_ParkingMemberships_PlanId ON dbo.ParkingMemberships(MembershipPlanId);
    CREATE INDEX IX_ParkingMemberships_ReservedSpotId ON dbo.ParkingMemberships(ReservedParkingSpotId);

    CREATE TABLE dbo.ParkingSessions
    (
        ParkingSessionId             int IDENTITY(1,1) NOT NULL,
        TicketNumber                 nvarchar(50) NOT NULL,
        VehicleId                    int NOT NULL,
        DriverId                     int NULL,
        ParkingSpotId                 int NOT NULL,
        ParkingMembershipId           int NULL,
        ParkingRateId                 int NOT NULL,
        EntryCheckerUserId            nvarchar(450) NOT NULL,
        CashierUserId                 nvarchar(450) NULL,
        EntryTime                     datetime2(0) NOT NULL,
        ExitTime                      datetime2(0) NULL,
        AppliedHourlyRate             decimal(18,2) NOT NULL,
        AppliedFreeMinutes            int NOT NULL,
        AppliedDiscountPercent        decimal(5,2) NOT NULL,
        ParkingFee                    decimal(18,2) NULL,
        IsTicketLost                  bit NOT NULL CONSTRAINT DF_ParkingSessions_IsTicketLost DEFAULT (0),
        AppliedLostTicketFee          decimal(18,2) NOT NULL,
        LostTicketApprovedByUserId    nvarchar(450) NULL,
        LostTicketApprovedAt          datetime2(0) NULL,
        SessionStatus                 nvarchar(20) NOT NULL,
        CreatedAt                     datetime2(0) NOT NULL CONSTRAINT DF_ParkingSessions_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt                     datetime2(0) NULL,
        CONSTRAINT PK_ParkingSessions PRIMARY KEY (ParkingSessionId),
        CONSTRAINT FK_ParkingSessions_Vehicles FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(VehicleId),
        CONSTRAINT FK_ParkingSessions_Drivers FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(DriverId),
        CONSTRAINT FK_ParkingSessions_ParkingSpots FOREIGN KEY (ParkingSpotId) REFERENCES dbo.ParkingSpots(ParkingSpotId),
        CONSTRAINT FK_ParkingSessions_ParkingMemberships FOREIGN KEY (ParkingMembershipId) REFERENCES dbo.ParkingMemberships(ParkingMembershipId),
        CONSTRAINT FK_ParkingSessions_ParkingRates FOREIGN KEY (ParkingRateId) REFERENCES dbo.ParkingRates(ParkingRateId),
        CONSTRAINT FK_ParkingSessions_EntryCheckerUsers FOREIGN KEY (EntryCheckerUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT FK_ParkingSessions_CashierUsers FOREIGN KEY (CashierUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT FK_ParkingSessions_LostTicketApprovedByUsers FOREIGN KEY (LostTicketApprovedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_ParkingSessions_Discount CHECK (AppliedDiscountPercent BETWEEN 0 AND 100),
        CONSTRAINT CK_ParkingSessions_Fee CHECK (ParkingFee IS NULL OR ParkingFee >= 0),
        CONSTRAINT CK_ParkingSessions_ExitTime CHECK (ExitTime IS NULL OR ExitTime >= EntryTime),
        CONSTRAINT CK_ParkingSessions_Status CHECK (SessionStatus IN (N'Active',N'Completed',N'Cancelled'))
    );
    CREATE UNIQUE INDEX UX_ParkingSessions_TicketNumber ON dbo.ParkingSessions(TicketNumber);
    CREATE INDEX IX_ParkingSessions_Vehicle_EntryTime ON dbo.ParkingSessions(VehicleId, EntryTime DESC);
    CREATE INDEX IX_ParkingSessions_DriverId ON dbo.ParkingSessions(DriverId);
    CREATE INDEX IX_ParkingSessions_Spot_ExitTime ON dbo.ParkingSessions(ParkingSpotId, ExitTime);
    CREATE INDEX IX_ParkingSessions_EntryChecker ON dbo.ParkingSessions(EntryCheckerUserId);

    CREATE TABLE dbo.ParkingSpotHistories
    (
        ParkingSpotHistoryId int IDENTITY(1,1) NOT NULL,
        ParkingSessionId     int NOT NULL,
        PreviousSpotId       int NOT NULL,
        NewSpotId            int NOT NULL,
        ChangedAt            datetime2(0) NOT NULL CONSTRAINT DF_ParkingSpotHistories_ChangedAt DEFAULT (SYSUTCDATETIME()),
        Reason               nvarchar(200) NULL,
        CONSTRAINT PK_ParkingSpotHistories PRIMARY KEY (ParkingSpotHistoryId),
        CONSTRAINT FK_ParkingSpotHistories_ParkingSessions FOREIGN KEY (ParkingSessionId) REFERENCES dbo.ParkingSessions(ParkingSessionId),
        CONSTRAINT FK_ParkingSpotHistories_PreviousSpots FOREIGN KEY (PreviousSpotId) REFERENCES dbo.ParkingSpots(ParkingSpotId),
        CONSTRAINT FK_ParkingSpotHistories_NewSpots FOREIGN KEY (NewSpotId) REFERENCES dbo.ParkingSpots(ParkingSpotId),
        CONSTRAINT CK_ParkingSpotHistories_DifferentSpots CHECK (PreviousSpotId <> NewSpotId)
    );
    CREATE INDEX IX_ParkingSpotHistories_Session_ChangedAt ON dbo.ParkingSpotHistories(ParkingSessionId, ChangedAt);

    /* =========================================================
       6. PAYMENT METHODS, MEMBERSHIP PAYMENTS, PARKING PAYMENTS
          AND PARKING REFUNDS
       ========================================================= */

    CREATE TABLE dbo.PaymentMethods
    (
        PaymentMethodId int IDENTITY(1,1) NOT NULL,
        MethodName      nvarchar(50) NOT NULL,
        IsActive        bit NOT NULL CONSTRAINT DF_PaymentMethods_IsActive DEFAULT (1),
        CreatedAt       datetime2(0) NOT NULL CONSTRAINT DF_PaymentMethods_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt       datetime2(0) NULL,
        DeletedAt       datetime2(0) NULL,
        CONSTRAINT PK_PaymentMethods PRIMARY KEY (PaymentMethodId)
    );
    CREATE UNIQUE INDEX UX_PaymentMethods_MethodName ON dbo.PaymentMethods(MethodName);

    CREATE TABLE dbo.MembershipPayments
    (
        MembershipPaymentId int IDENTITY(1,1) NOT NULL,
        ReceiptId            nvarchar(50) NOT NULL,
        ParkingMembershipId  int NOT NULL,
        PaymentMethodId      int NOT NULL,
        Amount               decimal(18,2) NOT NULL,
        PaymentDate          datetime2(0) NOT NULL CONSTRAINT DF_MembershipPayments_PaymentDate DEFAULT (SYSUTCDATETIME()),
        PaymentStatus        nvarchar(20) NOT NULL,
        TransactionReference nvarchar(100) NULL,
        ReceivedByUserId     nvarchar(450) NOT NULL,
        CONSTRAINT PK_MembershipPayments PRIMARY KEY (MembershipPaymentId),
        CONSTRAINT FK_MembershipPayments_ParkingMemberships FOREIGN KEY (ParkingMembershipId) REFERENCES dbo.ParkingMemberships(ParkingMembershipId),
        CONSTRAINT FK_MembershipPayments_PaymentMethods FOREIGN KEY (PaymentMethodId) REFERENCES dbo.PaymentMethods(PaymentMethodId),
        CONSTRAINT FK_MembershipPayments_ReceivedByUsers FOREIGN KEY (ReceivedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_MembershipPayments_Amount CHECK (Amount > 0),
        CONSTRAINT CK_MembershipPayments_Status CHECK (PaymentStatus IN (N'Pending',N'Paid',N'Failed',N'Refunded'))
    );
    CREATE UNIQUE INDEX UX_MembershipPayments_ReceiptId ON dbo.MembershipPayments(ReceiptId);
    CREATE UNIQUE INDEX UX_MembershipPayments_MembershipId ON dbo.MembershipPayments(ParkingMembershipId);
    CREATE INDEX IX_MembershipPayments_PaymentDate ON dbo.MembershipPayments(PaymentDate);

    CREATE TABLE dbo.ParkingPayments
    (
        ParkingPaymentId     int IDENTITY(1,1) NOT NULL,
        ReceiptId            nvarchar(50) NOT NULL,
        ParkingSessionId     int NOT NULL,
        PaymentMethodId      int NOT NULL,
        Amount               decimal(18,2) NOT NULL,
        PaymentDate          datetime2(0) NOT NULL CONSTRAINT DF_ParkingPayments_PaymentDate DEFAULT (SYSUTCDATETIME()),
        PaymentStatus        nvarchar(20) NOT NULL,
        TransactionReference nvarchar(100) NULL,
        ReceivedByUserId     nvarchar(450) NOT NULL,
        CONSTRAINT PK_ParkingPayments PRIMARY KEY (ParkingPaymentId),
        CONSTRAINT FK_ParkingPayments_ParkingSessions FOREIGN KEY (ParkingSessionId) REFERENCES dbo.ParkingSessions(ParkingSessionId),
        CONSTRAINT FK_ParkingPayments_PaymentMethods FOREIGN KEY (PaymentMethodId) REFERENCES dbo.PaymentMethods(PaymentMethodId),
        CONSTRAINT FK_ParkingPayments_ReceivedByUsers FOREIGN KEY (ReceivedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_ParkingPayments_Amount CHECK (Amount > 0),
        CONSTRAINT CK_ParkingPayments_Status CHECK (PaymentStatus IN (N'Pending',N'Paid',N'Failed',N'Refunded'))
    );
    CREATE UNIQUE INDEX UX_ParkingPayments_ReceiptId ON dbo.ParkingPayments(ReceiptId);
    CREATE UNIQUE INDEX UX_ParkingPayments_SessionId ON dbo.ParkingPayments(ParkingSessionId);
    CREATE INDEX IX_ParkingPayments_PaymentDate ON dbo.ParkingPayments(PaymentDate);

    CREATE TABLE dbo.DailyCashHandoffs
    (
        DailyCashHandoffId int IDENTITY(1,1) NOT NULL,
        HandoffDate        datetime2(0) NOT NULL,
        ParkingIncome      decimal(18,2) NOT NULL CONSTRAINT DF_DailyCashHandoffs_ParkingIncome DEFAULT (0),
        MembershipIncome   decimal(18,2) NOT NULL CONSTRAINT DF_DailyCashHandoffs_MembershipIncome DEFAULT (0),
        TotalIncome        decimal(18,2) NOT NULL CONSTRAINT DF_DailyCashHandoffs_TotalIncome DEFAULT (0),
        SubmittedByUserId  nvarchar(450) NOT NULL,
        SubmittedByName    nvarchar(100) NOT NULL,
        SubmittedAt        datetime2(0) NOT NULL CONSTRAINT DF_DailyCashHandoffs_SubmittedAt DEFAULT (SYSUTCDATETIME()),
        Status             nvarchar(20) NOT NULL,
        ConfirmedByUserId  nvarchar(450) NULL,
        ConfirmedByName    nvarchar(100) NULL,
        ConfirmedAt        datetime2(0) NULL,
        CONSTRAINT PK_DailyCashHandoffs PRIMARY KEY (DailyCashHandoffId),
        CONSTRAINT FK_DailyCashHandoffs_SubmittedByUsers FOREIGN KEY (SubmittedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT FK_DailyCashHandoffs_ConfirmedByUsers FOREIGN KEY (ConfirmedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_DailyCashHandoffs_Amounts CHECK (ParkingIncome >= 0 AND MembershipIncome >= 0 AND TotalIncome >= 0),
        CONSTRAINT CK_DailyCashHandoffs_Status CHECK (Status IN (N'Pending',N'Confirmed'))
    );
    CREATE UNIQUE INDEX UX_DailyCashHandoffs_HandoffDate ON dbo.DailyCashHandoffs(HandoffDate);

    CREATE TABLE dbo.ParkingRefunds
    (
        ParkingRefundId      int IDENTITY(1,1) NOT NULL,
        ParkingPaymentId     int NOT NULL,
        RefundAmount         decimal(18,2) NOT NULL,
        RefundReason         nvarchar(250) NOT NULL,
        RefundStatus         nvarchar(20) NOT NULL,
        RequestedByUserId    nvarchar(450) NOT NULL,
        ApprovedByUserId     nvarchar(450) NULL,
        RefundedByUserId     nvarchar(450) NULL,
        RequestedAt          datetime2(0) NOT NULL CONSTRAINT DF_ParkingRefunds_RequestedAt DEFAULT (SYSUTCDATETIME()),
        ApprovedAt           datetime2(0) NULL,
        RefundedAt           datetime2(0) NULL,
        TransactionReference nvarchar(100) NULL,
        CONSTRAINT PK_ParkingRefunds PRIMARY KEY (ParkingRefundId),
        CONSTRAINT FK_ParkingRefunds_ParkingPayments FOREIGN KEY (ParkingPaymentId) REFERENCES dbo.ParkingPayments(ParkingPaymentId),
        CONSTRAINT FK_ParkingRefunds_RequestedByUsers FOREIGN KEY (RequestedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT FK_ParkingRefunds_ApprovedByUsers FOREIGN KEY (ApprovedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT FK_ParkingRefunds_RefundedByUsers FOREIGN KEY (RefundedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_ParkingRefunds_Amount CHECK (RefundAmount > 0),
        CONSTRAINT CK_ParkingRefunds_Status CHECK (RefundStatus IN (N'Pending',N'Approved',N'Rejected',N'Processed'))
    );
    CREATE UNIQUE INDEX UX_ParkingRefunds_ParkingPaymentId ON dbo.ParkingRefunds(ParkingPaymentId);
    CREATE INDEX IX_ParkingRefunds_Status_RequestedAt ON dbo.ParkingRefunds(RefundStatus, RequestedAt);

    /* =========================================================
       7. EMAIL LOGS, NOTIFICATIONS AND AUDIT LOGS
       ========================================================= */

    CREATE TABLE dbo.EmailLogs
    (
        EmailLogId          int IDENTITY(1,1) NOT NULL,
        CustomerId          int NULL,
        ParkingMembershipId int NULL,
        EmailType           nvarchar(50) NOT NULL,
        RecipientEmail      nvarchar(256) NOT NULL,
        Subject             nvarchar(200) NOT NULL,
        EmailStatus         nvarchar(20) NOT NULL,
        SentAt              datetime2(0) NULL,
        ErrorMessage        nvarchar(1000) NULL,
        CreatedAt           datetime2(0) NOT NULL CONSTRAINT DF_EmailLogs_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_EmailLogs PRIMARY KEY (EmailLogId),
        CONSTRAINT FK_EmailLogs_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(CustomerId),
        CONSTRAINT FK_EmailLogs_ParkingMemberships FOREIGN KEY (ParkingMembershipId) REFERENCES dbo.ParkingMemberships(ParkingMembershipId),
        CONSTRAINT CK_EmailLogs_EmailStatus CHECK (EmailStatus IN (N'Pending',N'Sent',N'Failed'))
    );
    CREATE INDEX IX_EmailLogs_Customer_CreatedAt ON dbo.EmailLogs(CustomerId, CreatedAt DESC);
    CREATE INDEX IX_EmailLogs_Membership_CreatedAt ON dbo.EmailLogs(ParkingMembershipId, CreatedAt DESC);

    CREATE TABLE dbo.Notifications
    (
        NotificationId int IDENTITY(1,1) NOT NULL,
        UserId         nvarchar(450) NOT NULL,
        Title          nvarchar(100) NOT NULL,
        Message        nvarchar(500) NOT NULL,
        CreatedAt      datetime2(0) NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      datetime2(0) NULL,
        IsRead         bit NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT (0),
        ReadAt         datetime2(0) NULL,
        DeletedAt      datetime2(0) NULL,
        CONSTRAINT PK_Notifications PRIMARY KEY (NotificationId),
        CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
    );
    CREATE INDEX IX_Notifications_User_IsRead_CreatedAt ON dbo.Notifications(UserId, IsRead, CreatedAt DESC);

    CREATE TABLE dbo.SecurityLogs
    (
        SecurityLogId int IDENTITY(1,1) NOT NULL,
        UserId nvarchar(max) NULL,
        UserName nvarchar(100) NULL,
        Action nvarchar(50) NOT NULL,
        Description nvarchar(500) NULL,
        CreatedAt datetime2 NOT NULL,
        CONSTRAINT PK_SecurityLogs PRIMARY KEY (SecurityLogId)
    );

    CREATE TABLE dbo.AuditLogs
    (
        AuditLogId  bigint IDENTITY(1,1) NOT NULL,
        UserId      nvarchar(450) NULL,
        ActionType  nvarchar(50) NOT NULL,
        EntityName  nvarchar(128) NOT NULL,
        EntityId    nvarchar(100) NULL,
        Description nvarchar(500) NULL,
        OldValues   nvarchar(max) NULL,
        NewValues   nvarchar(max) NULL,
        IpAddress   nvarchar(45) NULL,
        CreatedAt   datetime2(0) NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_AuditLogs PRIMARY KEY (AuditLogId),
        CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
    );
    CREATE INDEX IX_AuditLogs_Entity_CreatedAt ON dbo.AuditLogs(EntityName, CreatedAt DESC);
    CREATE INDEX IX_AuditLogs_User_CreatedAt ON dbo.AuditLogs(UserId, CreatedAt DESC);

    /* =========================================================
       8. INITIAL REFERENCE DATA
       Role names follow the group allocation. No user account is
       created here; the initial Admin should be created securely
       through ASP.NET Core UserManager by Member 1.
       ========================================================= */

    INSERT INTO dbo.Roles (Id, Name, NormalizedName, ConcurrencyStamp, IsActive)
    VALUES
      (CONVERT(nvarchar(450), NEWID()), N'Admin',  N'ADMIN',  CONVERT(nvarchar(36), NEWID()), 1),
      (CONVERT(nvarchar(450), NEWID()), N'Staff',  N'STAFF',  CONVERT(nvarchar(36), NEWID()), 1),
      (CONVERT(nvarchar(450), NEWID()), N'Member', N'MEMBER', CONVERT(nvarchar(36), NEWID()), 1),
      (CONVERT(nvarchar(450), NEWID()), N'Owner',  N'OWNER',  CONVERT(nvarchar(36), NEWID()), 1),
      (CONVERT(nvarchar(450), NEWID()), N'Cashier', N'CASHIER', CONVERT(nvarchar(36), NEWID()), 1);

    INSERT INTO dbo.PaymentMethods (MethodName, IsActive)
    VALUES
      (N'Cash', 1),
      (N'Card', 1),
      (N'QR Pay', 1),
      (N'KPay', 1),
      (N'WavePay', 1),
      (N'AYA Pay', 1),
      (N'CB Pay', 1),
      (N'Bank Transfer', 1);

    /* Membership plans and hourly rates are intentionally not seeded:
       Admin should enter the real approved fees through the management UI. */

    /* Stamp the database so the application can verify the exact schema. */
    EXEC sys.sp_addextendedproperty
        @name = N'SmartParkSchemaVersion',
        @value = @ExpectedSchemaVersion;

    COMMIT TRANSACTION;

    PRINT N'SmartParkDB ERD-aligned schema installed successfully.';
    PRINT N'Expected tables: 22 ERD business tables + 4 Identity support tables + SecurityLogs + DailyCashHandoffs = 28.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

/* Verification query */
SELECT COUNT(*) AS TotalTables
FROM sys.tables
WHERE schema_id = SCHEMA_ID(N'dbo');

SELECT t.name AS TableName
FROM sys.tables AS t
JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE s.name = N'dbo'
ORDER BY t.name;
