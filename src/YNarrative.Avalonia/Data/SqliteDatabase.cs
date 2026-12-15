using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace YNarrative.Avalonia.Data;

public static class SqliteDatabase
{
    public static SqliteConnection Open(string databasePath, SqliteOpenMode mode = SqliteOpenMode.ReadWrite)
    {
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = databasePath,
            Mode = mode
        };
        
        SqliteConnection connection = new(builder.ConnectionString);
        
        try 
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}