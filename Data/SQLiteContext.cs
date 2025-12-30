using Microsoft.Data.Sqlite;

namespace Data;

public class SQLiteContext : IDisposable
{
    private readonly SqliteConnection _connection;

    public SQLiteContext()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dbPath = Path.Combine(appData, "DataWatchPro", "usage.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        _connection = new SqliteConnection($"Data Source={dbPath}");
        _connection.Open();
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS NetworkUsage (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                ProcessName TEXT NOT NULL,
                BytesReceived INTEGER NOT NULL,
                BytesSent INTEGER NOT NULL,
                ProcessId INTEGER NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_NetworkUsage_Timestamp ON NetworkUsage(Timestamp);
            CREATE INDEX IF NOT EXISTS IX_NetworkUsage_ProcessName ON NetworkUsage(ProcessName);
        ";
        command.ExecuteNonQuery();
    }

    public SqliteConnection Connection => _connection;

    public void Dispose()
    {
        _connection.Dispose();
    }
}