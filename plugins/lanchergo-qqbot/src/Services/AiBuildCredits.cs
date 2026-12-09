using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LauncherGo.QQBot.Services;

internal sealed class AiBuildCredits
{
    internal sealed record Account(long Qq, int Balance);
    internal sealed record CreditCode(string Code, int Credits, long? RedeemedBy, DateTimeOffset? RedeemedAt);
    private static readonly Regex CodeLinePattern = new(@"^(?<code>.+)[\s,，;；=：:|]+(?<credits>[0-9]+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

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

    public IReadOnlyList<Account> Accounts()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT qq,balance FROM accounts ORDER BY qq";
        using var reader = command.ExecuteReader();
        var result = new List<Account>();
        while (reader.Read()) result.Add(new(reader.GetInt64(0), reader.GetInt32(1)));
        return result;
    }

    public IReadOnlyList<CreditCode> Codes()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT code,credits,redeemed_by,redeemed_at FROM codes ORDER BY rowid DESC";
        using var reader = command.ExecuteReader();
        var result = new List<CreditCode>();
        while (reader.Read()) result.Add(new(reader.GetString(0), reader.GetInt32(1),
            reader.IsDBNull(2) ? null : reader.GetInt64(2),
            reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3))));
        return result;
    }

    public static IReadOnlyList<(string Code, int Credits)> ParseCodes(string text)
    {
        var result = new List<(string Code, int Credits)>();
        foreach (var (line, index) in text.Split('\n').Select((line, index) => (line.Trim(), index + 1)))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var match = CodeLinePattern.Match(line);
            if (!match.Success || !int.TryParse(match.Groups["credits"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) || amount is < 1 or > 1_000_000)
                throw new InvalidDataException(string.Format(CultureInfo.CurrentCulture,
                    "第 {0} 行格式无效。请在兑换码末尾填写积分数，例如：活动兑换 2026! 10。", index));
            var code = match.Groups["code"].Value.Trim();
            if (code.Length is < 1 or > 200 || code.Any(char.IsWhiteSpace))
                throw new InvalidDataException(string.Format(CultureInfo.CurrentCulture, "第 {0} 行兑换码不能为空、超过 200 个字符或包含空格。", index));
            if (result.Any(item => item.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException(string.Format(CultureInfo.CurrentCulture, "第 {0} 行兑换码重复。", index));
            result.Add((code, amount));
        }
        if (result.Count == 0) throw new InvalidDataException("请输入至少一个兑换码。");
        return result;
    }

    public void SetBalance(long qq, int balance)
    {
        if (qq <= 0 || balance is < 0 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(balance));
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO accounts(qq,balance) VALUES($qq,$balance) ON CONFLICT(qq) DO UPDATE SET balance=excluded.balance";
        command.Parameters.AddWithValue("$qq", qq);
        command.Parameters.AddWithValue("$balance", balance);
        command.ExecuteNonQuery();
    }

    public bool TryCharge(long qq, string requestId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM requests WHERE created_at < $expiry;
            INSERT INTO accounts(qq,balance) VALUES($qq,0) ON CONFLICT(qq) DO NOTHING;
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

    public void AddCodes(IReadOnlyList<(string Code, int Credits)> codes)
    {
        if (codes.Count == 0) throw new ArgumentException("请输入至少一个兑换码。", nameof(codes));
        foreach (var (code, credits) in codes)
        {
            if (code.Trim().Length is < 1 or > 200 || code.Any(char.IsWhiteSpace)) throw new ArgumentException("兑换码不能为空、超过 200 个字符或包含空格。", nameof(codes));
            if (credits is < 1 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(codes));
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        foreach (var (code, credits) in codes)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO codes(code,credits,created_by) VALUES($code,$credits,0)";
            command.Parameters.AddWithValue("$code", code.Trim());
            command.Parameters.AddWithValue("$credits", credits);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public bool Redeem(long qq, string code)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO accounts(qq,balance) VALUES($qq,0) ON CONFLICT(qq) DO NOTHING;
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
