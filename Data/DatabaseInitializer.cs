using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;

namespace SmartPark.Data;

public static class DatabaseInitializer
{
    private const string DatabaseName = "SmartParkDB";
    private const string ExpectedSchemaVersion = "ERD-FINAL-2026.12.14-member2-v2";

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
            return;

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
      AND CONVERT(nvarchar(128), ep.value) = @SchemaVersion
) THEN 1 ELSE 0 END;";

        await using (var versionCheck = new SqlCommand(versionSql, connection))
        {
            versionCheck.Parameters.AddWithValue("@SchemaVersion", ExpectedSchemaVersion);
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
