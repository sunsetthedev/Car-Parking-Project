using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;

namespace SmartPark.Data;

public static class DatabaseInitializer
{
    private const string DatabaseName = "SmartParkDB";
    private const string ExpectedSchemaVersion = "ERD-FINAL-2026.12.14-member2-v2";
    private const string PreviousSchemaVersion = "ERD-FINAL-2026.12.12-v1";

    public static async Task InitializeAsync(string masterConnectionString, string contentRoot)
    {
        var scriptPath = Path.Combine(contentRoot, "Database", "SmartPark_SSMS_Database.sql");
        if (!File.Exists(scriptPath))
            throw new FileNotFoundException("Database creation script was not found.", scriptPath);

        await using var connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync();

        // Do not assume that dbo.Users exists means that the current schema is correct.
        var state = await GetDatabaseStateAsync(connection);
        if (state == 1)
        {
            await EnsureCurrentSchemaAsync(connection);
            return;
        }

        if (state == -1)
        {
            throw new InvalidOperationException(
                "SmartParkDB already contains tables, but it does not have the expected ERD-final schema version. " +
                "The initializer will not drop or overwrite existing data. Back up the database, then follow the " +
                "clean-install instructions in README.md before starting the application.");
        }

        var script = await File.ReadAllTextAsync(scriptPath);
        var batches = Regex.Split(
            script,
            @"^\s*GO\s*(?:--.*)?$",
            RegexOptions.IgnoreCase | RegexOptions.Multiline);

        foreach (var batch in batches)
        {
            if (string.IsNullOrWhiteSpace(batch))
                continue;

            await using var command = new SqlCommand(batch, connection)
            {
                CommandTimeout = 120
            };
            await command.ExecuteNonQueryAsync();
        }

        var installedState = await GetDatabaseStateAsync(connection);
        if (installedState != 1)
        {
            throw new InvalidOperationException(
                "The SQL script finished without installing the expected SmartPark ERD schema marker. " +
                "Check the SQL Server output and database permissions.");
        }

        await EnsureCurrentSchemaAsync(connection);
    }

    private static async Task EnsureCurrentSchemaAsync(SqlConnection connection)
    {
        const string sql = """
            USE SmartParkDB;
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;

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

            IF OBJECT_ID(N'dbo.DailyCashHandoffs', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.DailyCashHandoffs
                (
                    DailyCashHandoffId int IDENTITY(1,1) NOT NULL,
                    HandoffDate datetime2(0) NOT NULL,
                    ParkingIncome decimal(18,2) NOT NULL,
                    MembershipIncome decimal(18,2) NOT NULL,
                    TotalIncome decimal(18,2) NOT NULL,
                    SubmittedByUserId nvarchar(450) NOT NULL,
                    SubmittedByName nvarchar(100) NOT NULL,
                    SubmittedAt datetime2(0) NOT NULL,
                    Status nvarchar(20) NOT NULL,
                    ConfirmedByUserId nvarchar(450) NULL,
                    ConfirmedByName nvarchar(100) NULL,
                    ConfirmedAt datetime2(0) NULL,
                    CONSTRAINT PK_DailyCashHandoffs PRIMARY KEY (DailyCashHandoffId),
                    CONSTRAINT UX_DailyCashHandoffs_Date UNIQUE (HandoffDate)
                );
            END;

            IF OBJECT_ID(N'dbo.ParkingSessions', N'U') IS NULL
               OR OBJECT_ID(N'dbo.Drivers', N'U') IS NULL
            BEGIN
                ;THROW 51020, 'The recognized SmartPark schema is missing parking session or driver tables.', 1;
            END;

            IF COL_LENGTH(N'dbo.ParkingSessions', N'DriverId') IS NULL
                ALTER TABLE dbo.ParkingSessions ADD DriverId int NULL;

            IF NOT EXISTS
            (
                SELECT 1 FROM sys.foreign_keys
                WHERE name = N'FK_ParkingSessions_Drivers'
                  AND parent_object_id = OBJECT_ID(N'dbo.ParkingSessions')
            )
                ALTER TABLE dbo.ParkingSessions
                    ADD CONSTRAINT FK_ParkingSessions_Drivers
                    FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(DriverId);

            IF NOT EXISTS
            (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_ParkingSessions_DriverId'
                  AND object_id = OBJECT_ID(N'dbo.ParkingSessions')
            )
                CREATE INDEX IX_ParkingSessions_DriverId ON dbo.ParkingSessions(DriverId);

            IF EXISTS
            (
                SELECT 1 FROM sys.extended_properties
                WHERE class = 0 AND name = N'SmartParkSchemaVersion'
            )
                EXEC sys.sp_updateextendedproperty
                    @name = N'SmartParkSchemaVersion',
                    @value = N'ERD-FINAL-2026.12.14-member2-v2';
            ELSE
                EXEC sys.sp_addextendedproperty
                    @name = N'SmartParkSchemaVersion',
                    @value = N'ERD-FINAL-2026.12.14-member2-v2';

            COMMIT TRANSACTION;
            """;

        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    // 1 = expected schema installed; 0 = database absent/empty and ready;
    // -1 = existing database contains a different schema and must not be overwritten.
    private static async Task<int> GetDatabaseStateAsync(SqlConnection connection)
    {
        await using (var databaseCheck = new SqlCommand(
            "SELECT CASE WHEN DB_ID(@DatabaseName) IS NULL THEN 0 ELSE 1 END;", connection))
        {
            databaseCheck.Parameters.AddWithValue("@DatabaseName", DatabaseName);
            if (Convert.ToInt32(await databaseCheck.ExecuteScalarAsync()) == 0)
                return 0;
        }

        const string versionSql = @"
SELECT CASE WHEN EXISTS
(
    SELECT 1
    FROM SmartParkDB.sys.extended_properties AS ep
    WHERE ep.class = 0
      AND ep.name = N'SmartParkSchemaVersion'
      AND CONVERT(nvarchar(128), ep.value) IN (@SchemaVersion, @PreviousSchemaVersion)
) THEN 1 ELSE 0 END;";

        await using (var versionCheck = new SqlCommand(versionSql, connection))
        {
            versionCheck.Parameters.AddWithValue("@SchemaVersion", ExpectedSchemaVersion);
            versionCheck.Parameters.AddWithValue("@PreviousSchemaVersion", PreviousSchemaVersion);
            if (Convert.ToInt32(await versionCheck.ExecuteScalarAsync()) == 1)
                return 1;
        }

        const string tablesSql = @"
SELECT CASE WHEN EXISTS
(
    SELECT 1
    FROM SmartParkDB.sys.tables AS t
    INNER JOIN SmartParkDB.sys.schemas AS s ON s.schema_id = t.schema_id
    WHERE s.name = N'dbo'
) THEN 1 ELSE 0 END;";

        await using var tablesCheck = new SqlCommand(tablesSql, connection);
        return Convert.ToInt32(await tablesCheck.ExecuteScalarAsync()) == 1 ? -1 : 0;
    }
}
