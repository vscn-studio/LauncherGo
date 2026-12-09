using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace LauncherGo.QQBot.Services;

internal sealed class AiBuildCredits
{
    private readonly string _connectionString;

    public AiBuildCredits(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(dataDirectory, "aibuild-credits.db"),
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS accounts (qq INTEGER PRIMARY KEY, balance INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS codes (code TEXT PRIMARY KEY COLLATE NOCASE, credits INTEGER NOT NULL, created_by INTEGER NOT NULL, redeemed_by INTEGER, redeemed_at TEXT);
            CREATE TABLE IF NOT EXISTS requests (message_id TEXT PRIMARY KEY, qq INTEGER NOT NULL, created_at TEXT NOT NULL);
            """;
        command.ExecuteNonQuery();
    }

    public int Balance(long qq)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT balance FROM accounts WHERE qq=$qq";
        command.Parameters.AddWithValue("$qq", qq);
        var result = command.ExecuteScalar();
        return result is null or DBNull ? 0 : Convert.ToInt32(result);
    }

    public int EnsureInitialBalance(long qq)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR IGNORE INTO accounts(qq,balance) VALUES($qq,3); SELECT balance FROM accounts WHERE qq=$qq;";
        command.Parameters.AddWithValue("$qq", qq);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public bool TryCharge(long qq, string requestId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM requests WHERE created_at < $expiry;
            INSERT INTO accounts(qq,balance) VALUES($qq,3) ON CONFLICT(qq) DO NOTHING;
            INSERT INTO requests(message_id,qq,created_at) VALUES($request,$qq,$now);
            UPDATE accounts SET balance=balance-1 WHERE qq=$qq AND balance>0;
            SELECT changes();
            """;
        command.Parameters.AddWithValue("$qq", qq);
        command.Parameters.AddWithValue("$request", requestId);
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$expiry", DateTimeOffset.UtcNow.AddDays(-30).ToString("O"));
        try
        {
            var charged = Convert.ToInt32(command.ExecuteScalar()) == 1;
            if (charged) transaction.Commit(); else transaction.Rollback();
            return charged;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            transaction.Rollback();
            return false;
        }
    }

    public void Refund(long qq, string requestId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE accounts SET balance=balance+1 WHERE qq=$qq
              AND EXISTS(SELECT 1 FROM requests WHERE message_id=$request AND qq=$qq);
            DELETE FROM requests WHERE message_id=$request AND qq=$qq;
            """;
        command.Parameters.AddWithValue("$qq", qq);
        command.Parameters.AddWithValue("$request", requestId);
        command.ExecuteNonQuery();
    }

    public string IssueCode(long admin, int credits)
    {
        if (credits is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(credits));
        var bytes = RandomNumberGenerator.GetBytes(10);
        var code = "AIB-" + Convert.ToHexString(bytes);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO codes(code,credits,created_by) VALUES($code,$credits,$admin)";
        command.Parameters.AddWithValue("$code", code);
        command.Parameters.AddWithValue("$credits", credits);
        command.Parameters.AddWithValue("$admin", admin);
        command.ExecuteNonQuery();
        return code;
    }

    public bool Redeem(long qq, string code)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO accounts(qq,balance) VALUES($qq,3) ON CONFLICT(qq) DO NOTHING;
            UPDATE codes SET redeemed_by=$qq, redeemed_at=$now WHERE code=$code AND redeemed_by IS NULL;
            SELECT credits FROM codes WHERE code=$code AND redeemed_by=$qq AND redeemed_at=$now;
            """;
        command.Parameters.AddWithValue("$qq", qq);
        command.Parameters.AddWithValue("$code", code.Trim());
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        var credits = command.ExecuteScalar();
        if (credits is null or DBNull)
        {
            transaction.Rollback();
            return false;
        }
        using var credit = connection.CreateCommand();
        credit.Transaction = transaction;
        credit.CommandText = "UPDATE accounts SET balance=balance+$credits WHERE qq=$qq";
        credit.Parameters.AddWithValue("$qq", qq);
        credit.Parameters.AddWithValue("$credits", Convert.ToInt32(credits));
        credit.ExecuteNonQuery();
        transaction.Commit();
        return true;
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
