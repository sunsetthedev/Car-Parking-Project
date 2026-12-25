/*
    SmartPark Member 2 additive database update
    Target database: SmartParkDB
    Previous schema: ERD-FINAL-2026.12.12-v1
    New schema:      ERD-FINAL-2026.12.14-member2-v2

    Run once against an existing SmartParkDB created from the previous v1
    SmartPark SQL installer. It adds an optional DriverId to each parking session and creates the
    SecurityLogs table if needed, preserving existing rows and all existing data.
*/

USE master;
IF DB_ID(N'SmartParkDB') IS NULL
BEGIN
    ;THROW 51010, 'SmartParkDB was not found. Run the full SmartPark SQL installer first.', 1;
END;

USE SmartParkDB;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @InstalledVersion nvarchar(128);
    SELECT @InstalledVersion = CONVERT(nvarchar(128), value)
    FROM sys.extended_properties
    WHERE class = 0 AND name = N'SmartParkSchemaVersion';

    IF @InstalledVersion IS NOT NULL
       AND @InstalledVersion NOT IN
           (N'ERD-FINAL-2026.12.12-v1', N'ERD-FINAL-2026.12.14-member2-v2')
    BEGIN
        ;THROW 51012, 'Unexpected SmartParkDB schema version. Do not apply this Member 2 update to an unknown schema.', 1;
    END;

    IF OBJECT_ID(N'dbo.ParkingSessions', N'U') IS NULL
       OR OBJECT_ID(N'dbo.Drivers', N'U') IS NULL
    BEGIN
        ;THROW 51011, 'ParkingSessions or Drivers table was not found. Check the installed SmartPark schema.', 1;
    END;

    IF COL_LENGTH(N'dbo.ParkingSessions', N'DriverId') IS NULL
    BEGIN
        ALTER TABLE dbo.ParkingSessions ADD DriverId int NULL;
    END;

    IF OBJECT_ID(N'dbo.SecurityLogs', N'U') IS NULL
    BEGIN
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
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.foreign_keys
        WHERE name = N'FK_ParkingSessions_Drivers'
          AND parent_object_id = OBJECT_ID(N'dbo.ParkingSessions')
    )
    BEGIN
        ALTER TABLE dbo.ParkingSessions
            ADD CONSTRAINT FK_ParkingSessions_Drivers
            FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(DriverId);
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_ParkingSessions_DriverId'
          AND object_id = OBJECT_ID(N'dbo.ParkingSessions')
    )
    BEGIN
        CREATE INDEX IX_ParkingSessions_DriverId ON dbo.ParkingSessions(DriverId);
    END;

    IF EXISTS
    (
        SELECT 1 FROM sys.extended_properties
        WHERE class = 0 AND name = N'SmartParkSchemaVersion'
    )
    BEGIN
        EXEC sys.sp_updateextendedproperty
            @name = N'SmartParkSchemaVersion',
            @value = N'ERD-FINAL-2026.12.14-member2-v2';
    END
    ELSE
    BEGIN
        EXEC sys.sp_addextendedproperty
            @name = N'SmartParkSchemaVersion',
            @value = N'ERD-FINAL-2026.12.14-member2-v2';
    END;

    COMMIT TRANSACTION;
    PRINT N'SmartPark Member 2 database update completed successfully.';
    SELECT COL_LENGTH(N'dbo.ParkingSessions', N'DriverId') AS ParkingSessions_DriverId_Exists;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
