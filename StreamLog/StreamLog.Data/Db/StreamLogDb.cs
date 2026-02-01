using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Data.Db;

public sealed class StreamLogDb
{
    private readonly string _dbPath;

    public StreamLogDb(string? dbPath = null)
    {
        _dbPath = string.IsNullOrWhiteSpace(dbPath)
            ? StreamLogDbPaths.GetDefaultDbPath()
            : dbPath;

        var dir = Path.GetDirectoryName(_dbPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);
    }

    public string DbPath => _dbPath;

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection;
    }

    public async Task EnsureCreatedAsync(CancellationToken ct)
    {
        await using var connection = OpenConnection();
        await using var cmd = connection.CreateCommand();

        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS watchlist_items (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                tmdb_id INTEGER NOT NULL,
                media_type TEXT NOT NULL,
                title TEXT NOT NULL,
                year INTEGER NULL,
                poster_url TEXT NULL,
                sort_index INTEGER NOT NULL,
                added_at TEXT NOT NULL,
                UNIQUE (tmdb_id, media_type)
            );
            
            CREATE INDEX IF NOT EXISTS idx_watchlist_sort ON watchlist_items(sort_index);
            ";

        await cmd.ExecuteNonQueryAsync(ct);
    }
}