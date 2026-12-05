using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Npgsql;
using NpgsqlTypes;

// ProBix data migrator: SQL Server (old) -> PostgreSQL (new).
//
// Prerequisite: the PostgreSQL schema already exists (dotnet ef database update with the InitialPostgres migration).
// Copies every table of the EF model, column by column (matched by name, case-insensitively), inside ONE transaction:
// either everything is copied or nothing is. Afterwards all identity sequences are moved past MAX(Id) and the row
// counts of source and target are compared.
//
// Connection strings: --source / --target, or (preferred, keeps passwords out of shell history)
// the environment variables PROBIX_SOURCE and PROBIX_TARGET.
//
// Options:
//   --dry-run    validate schemas and show row counts; writes nothing
//   --truncate   empty the target tables first (needed if the API was already started on the target, since its seeders insert rows)

var options = MigratorOptions.Parse(args);
if (options == null)
{
    Console.Error.WriteLine("""
        Usage: ProBix.DataMigrator [--source "<SQL Server connection string>"] [--target "<PostgreSQL connection string>"] [--dry-run] [--truncate]
               (or set PROBIX_SOURCE / PROBIX_TARGET)
        """);
    return 2;
}

try
{
    return await new Migrator(options).RunAsync();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.Error.WriteLine($"FAILED: {ex.Message}");
    Console.ResetColor();
    Console.Error.WriteLine(ex);
    return 1;
}

internal sealed record MigratorOptions(string Source, string Target, bool DryRun, bool Truncate)
{
    public static MigratorOptions? Parse(string[] args)
    {
        string? Value(string name)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        var source = Value("--source") ?? Environment.GetEnvironmentVariable("PROBIX_SOURCE");
        var target = Value("--target") ?? Environment.GetEnvironmentVariable("PROBIX_TARGET");
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(target)) return null;
        return new MigratorOptions(source, target, args.Contains("--dry-run"), args.Contains("--truncate"));
    }
}

internal sealed record TargetColumn(string Name, string UdtName, bool IsNullable, bool HasDefault);

internal sealed record TablePlan(string Table, List<(TargetColumn Target, string Source)> Columns);

internal sealed class Migrator
{
    private const string MigrationsHistory = "__EFMigrationsHistory";
    private readonly MigratorOptions _o;
    private int _nulCharsStripped;

    public Migrator(MigratorOptions options) => _o = options;

    public async Task<int> RunAsync()
    {
        await using var pg = new NpgsqlConnection(_o.Target);
        await pg.OpenAsync();
        await using var sql = new SqlConnection(_o.Source);
        await sql.OpenAsync();
        Console.WriteLine($"Source: {sql.DataSource}/{sql.Database}   Target: {pg.Host}:{pg.Port}/{pg.Database}");

        // 1. The target schema must come from the EF migration.
        var applied = await ScalarAsync<long>(pg, $"SELECT COUNT(*) FROM \"{MigrationsHistory}\" WHERE \"MigrationId\" LIKE '%InitialPostgres'");
        if (applied == 0)
            throw new InvalidOperationException("Target has no InitialPostgres migration. Run 'dotnet ef database update' against it first.");

        // 2. Schemas.
        var targetTables = await LoadTargetColumnsAsync(pg);
        var sourceTables = await LoadSourceColumnsAsync(sql);

        // 3. Plan + validation (nothing is written if anything is wrong).
        var (plans, errors) = BuildPlans(targetTables, sourceTables);
        if (errors.Count > 0)
        {
            foreach (var e in errors) Console.Error.WriteLine($"ERROR: {e}");
            throw new InvalidOperationException($"{errors.Count} schema problem(s); nothing was copied.");
        }

        var nonEmpty = new List<string>();
        foreach (var p in plans)
            if (await ScalarAsync<bool>(pg, $"SELECT EXISTS (SELECT 1 FROM {Q(p.Table)})")) nonEmpty.Add(p.Table);

        if (_o.DryRun)
        {
            Console.WriteLine($"\nDry run: {plans.Count} tables would be copied.");
            foreach (var p in plans)
                Console.WriteLine($"  {p.Table,-45} {await SourceCountAsync(sql, p.Table),10} rows{(nonEmpty.Contains(p.Table) ? "   (target NOT empty)" : "")}");
            return 0;
        }

        if (nonEmpty.Count > 0 && !_o.Truncate)
            throw new InvalidOperationException(
                $"Target tables already contain rows ({string.Join(", ", nonEmpty.Take(10))}{(nonEmpty.Count > 10 ? ", ..." : "")}). " +
                "Re-run with --truncate to empty them first.");

        // 4. Foreign keys: switch them off for this session if allowed, otherwise copy parents before children.
        var fkChecksOff = await TryDisableForeignKeyChecksAsync(pg);
        var ordered = fkChecksOff ? plans : await OrderByForeignKeysAsync(pg, plans);

        // 5. Copy everything in one transaction.
        await using (var tx = await pg.BeginTransactionAsync())
        {
            if (_o.Truncate)
            {
                Console.WriteLine("Emptying target tables...");
                // No RESTART IDENTITY (it needs sequence ownership): the sequences are reset with setval after the copy anyway.
                await ExecAsync(pg, $"TRUNCATE {string.Join(", ", plans.Select(p => Q(p.Table)))} CASCADE", tx);
            }

            foreach (var plan in ordered)
            {
                var copied = await CopyTableAsync(sql, pg, plan);
                Console.WriteLine($"  {plan.Table,-45} {copied,10} rows");
            }

            // 6. Identity sequences past MAX(id), or the next insert by the app fails with a duplicate key.
            var identities = await LoadIdentityColumnsAsync(pg, tx);
            foreach (var (table, column) in identities)
                await ExecAsync(pg,
                    $"SELECT setval(pg_get_serial_sequence('{Q(table).Replace("'", "''")}', '{column.Replace("'", "''")}'), " +
                    $"COALESCE(MAX({Q(column)}), 1), MAX({Q(column)}) IS NOT NULL) FROM {Q(table)}", tx);
            Console.WriteLine($"Reset {identities.Count} identity sequences.");

            await tx.CommitAsync();
        }

        if (fkChecksOff) await ExecAsync(pg, "SET session_replication_role = DEFAULT");

        // 7. Verify.
        var mismatches = 0;
        foreach (var p in plans)
        {
            var s = await SourceCountAsync(sql, p.Table);
            var t = await ScalarAsync<long>(pg, $"SELECT COUNT(*) FROM {Q(p.Table)}");
            if (s != t) { mismatches++; Console.Error.WriteLine($"MISMATCH {p.Table}: source {s}, target {t}"); }
        }
        if (_nulCharsStripped > 0)
            Console.WriteLine($"Note: {_nulCharsStripped} text value(s) contained NUL (\\0) characters, which PostgreSQL cannot store; they were removed.");

        if (mismatches > 0) { Console.Error.WriteLine($"{mismatches} table(s) differ."); return 1; }
        Console.WriteLine($"\nDone: {plans.Count} tables copied, row counts match.");
        return 0;
    }

    // ── schema ──────────────────────────────────────────────────────────────

    private static async Task<Dictionary<string, List<TargetColumn>>> LoadTargetColumnsAsync(NpgsqlConnection pg)
    {
        const string q = """
            SELECT c.table_name, c.column_name, c.udt_name, c.is_nullable = 'YES',
                   (c.column_default IS NOT NULL OR c.is_identity = 'YES')
            FROM information_schema.columns c
            JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name
            WHERE c.table_schema = 'public' AND t.table_type = 'BASE TABLE'
            ORDER BY c.table_name, c.ordinal_position
            """;
        var result = new Dictionary<string, List<TargetColumn>>(StringComparer.Ordinal);
        await using var cmd = new NpgsqlCommand(q, pg);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            var table = r.GetString(0);
            if (table == MigrationsHistory) continue;
            if (!result.TryGetValue(table, out var cols)) result[table] = cols = new List<TargetColumn>();
            cols.Add(new TargetColumn(r.GetString(1), r.GetString(2), r.GetBoolean(3), r.GetBoolean(4)));
        }
        return result;
    }

    private static async Task<Dictionary<string, List<string>>> LoadSourceColumnsAsync(SqlConnection sql)
    {
        const string q = """
            SELECT c.TABLE_NAME, c.COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS c
            JOIN INFORMATION_SCHEMA.TABLES t ON t.TABLE_SCHEMA = c.TABLE_SCHEMA AND t.TABLE_NAME = c.TABLE_NAME
            WHERE c.TABLE_SCHEMA = 'dbo' AND t.TABLE_TYPE = 'BASE TABLE'
            ORDER BY c.TABLE_NAME, c.ORDINAL_POSITION
            """;
        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        await using var cmd = new SqlCommand(q, sql);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            var table = r.GetString(0);
            if (!result.TryGetValue(table, out var cols)) result[table] = cols = new List<string>();
            cols.Add(r.GetString(1));
        }
        return result;
    }

    private static (List<TablePlan> Plans, List<string> Errors) BuildPlans(
        Dictionary<string, List<TargetColumn>> target, Dictionary<string, List<string>> source)
    {
        var plans = new List<TablePlan>();
        var errors = new List<string>();

        foreach (var (table, targetCols) in target.OrderBy(t => t.Key, StringComparer.Ordinal))
        {
            if (!source.TryGetValue(table, out var sourceCols))
            {
                Console.WriteLine($"WARN: {table} does not exist in the source; left empty.");
                continue;
            }

            var cols = new List<(TargetColumn, string)>();
            foreach (var tc in targetCols)
            {
                var match = sourceCols.FirstOrDefault(s => string.Equals(s, tc.Name, StringComparison.OrdinalIgnoreCase));
                if (match == null)
                {
                    if (!tc.IsNullable && !tc.HasDefault)
                        errors.Add($"{table}.{tc.Name} is required in the target but missing in the source.");
                    else
                        Console.WriteLine($"WARN: {table}.{tc.Name} missing in the source; target default/NULL is used.");
                    continue;
                }
                if (!TypeMap.IsSupported(tc.UdtName))
                {
                    errors.Add($"{table}.{tc.Name}: target type '{tc.UdtName}' is not handled by this tool.");
                    continue;
                }
                cols.Add((tc, match));
            }

            foreach (var extra in sourceCols.Where(s => !targetCols.Any(t => string.Equals(t.Name, s, StringComparison.OrdinalIgnoreCase))))
                Console.WriteLine($"WARN: source column {table}.{extra} has no target column; its data is NOT copied.");

            plans.Add(new TablePlan(table, cols));
        }

        foreach (var table in source.Keys.Where(s => !target.ContainsKey(s) && !s.Equals(MigrationsHistory, StringComparison.OrdinalIgnoreCase)))
            Console.WriteLine($"INFO: source table {table} is not part of the model; skipped.");

        return (plans, errors);
    }

    private static async Task<bool> TryDisableForeignKeyChecksAsync(NpgsqlConnection pg)
    {
        try
        {
            await ExecAsync(pg, "SET session_replication_role = replica");
            Console.WriteLine("Foreign key checks are off for this session (session_replication_role = replica).");
            return true;
        }
        catch (PostgresException ex)
        {
            Console.WriteLine($"Cannot switch off foreign key checks ({ex.MessageText}); copying parent tables before child tables.");
            return false;
        }
    }

    private static async Task<List<TablePlan>> OrderByForeignKeysAsync(NpgsqlConnection pg, List<TablePlan> plans)
    {
        const string q = """
            SELECT DISTINCT child.relname, parent.relname
            FROM pg_constraint c
            JOIN pg_class child ON child.oid = c.conrelid
            JOIN pg_class parent ON parent.oid = c.confrelid
            JOIN pg_namespace n ON n.oid = child.relnamespace
            WHERE c.contype = 'f' AND n.nspname = 'public' AND c.conrelid <> c.confrelid
            """;
        var parents = plans.ToDictionary(p => p.Table, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.Ordinal);
        await using (var cmd = new NpgsqlCommand(q, pg))
        await using (var r = await cmd.ExecuteReaderAsync())
            while (await r.ReadAsync())
                if (parents.TryGetValue(r.GetString(0), out var set) && parents.ContainsKey(r.GetString(1)))
                    set.Add(r.GetString(1));

        // Kahn's algorithm: a table is copied once all tables it references are copied.
        var byName = plans.ToDictionary(p => p.Table, StringComparer.Ordinal);
        var ordered = new List<TablePlan>();
        var done = new HashSet<string>(StringComparer.Ordinal);
        while (done.Count < plans.Count)
        {
            var ready = parents.Where(kv => !done.Contains(kv.Key) && kv.Value.All(done.Contains)).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (ready.Count == 0)
                throw new InvalidOperationException(
                    "Foreign keys form a cycle between: " + string.Join(", ", parents.Keys.Where(k => !done.Contains(k))) +
                    ". Run the tool as a user allowed to SET session_replication_role (superuser), or copy these tables by hand.");
            foreach (var t in ready) { done.Add(t); ordered.Add(byName[t]); }
        }
        return ordered;
    }

    private static async Task<List<(string Table, string Column)>> LoadIdentityColumnsAsync(NpgsqlConnection pg, NpgsqlTransaction tx)
    {
        var list = new List<(string, string)>();
        await using var cmd = new NpgsqlCommand(
            "SELECT table_name, column_name FROM information_schema.columns WHERE table_schema = 'public' AND is_identity = 'YES'", pg, tx);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add((r.GetString(0), r.GetString(1)));
        return list;
    }

    // ── copy ────────────────────────────────────────────────────────────────

    private async Task<long> CopyTableAsync(SqlConnection sql, NpgsqlConnection pg, TablePlan plan)
    {
        if (plan.Columns.Count == 0) return 0;

        var select = $"SELECT {string.Join(", ", plan.Columns.Select(c => $"[{c.Source}]"))} FROM [dbo].[{plan.Table}]";
        var copy = $"COPY {Q(plan.Table)} ({string.Join(", ", plan.Columns.Select(c => Q(c.Target.Name)))}) FROM STDIN (FORMAT BINARY)";

        await using var cmd = new SqlCommand(select, sql) { CommandTimeout = 0 };
        await using var reader = await cmd.ExecuteReaderAsync();
        await using var importer = await pg.BeginBinaryImportAsync(copy);

        long rows = 0;
        while (await reader.ReadAsync())
        {
            await importer.StartRowAsync();
            for (var i = 0; i < plan.Columns.Count; i++)
            {
                var column = plan.Columns[i].Target;
                var value = reader.GetValue(i);
                if (value is DBNull)
                {
                    await importer.WriteNullAsync();
                    continue;
                }
                object converted;
                try { converted = Convert(value, column.UdtName); }
                catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or JsonException)
                {
                    throw new InvalidOperationException($"{plan.Table}.{column.Name}, row {rows + 1}: cannot convert '{value}' to {column.UdtName}: {ex.Message}", ex);
                }
                await importer.WriteAsync(converted, TypeMap.DbType(column.UdtName));
            }
            rows++;
        }
        await importer.CompleteAsync();
        return rows;
    }

    private object Convert(object value, string udt)
    {
        var inv = CultureInfo.InvariantCulture;
        switch (udt)
        {
            case "int2": return System.Convert.ToInt16(value, inv);
            case "int4": return System.Convert.ToInt32(value, inv);
            case "int8": return System.Convert.ToInt64(value, inv);
            case "bool": return System.Convert.ToBoolean(value, inv);
            case "numeric": return System.Convert.ToDecimal(value, inv);
            case "float4": return System.Convert.ToSingle(value, inv);
            case "float8": return System.Convert.ToDouble(value, inv);
            case "citext":
            case "text":
            case "varchar":
                var s = value as string ?? System.Convert.ToString(value, inv) ?? string.Empty;
                if (s.Contains('\0')) { _nulCharsStripped++; s = s.Replace("\0", string.Empty); }
                return s;
            case "timestamptz":
                // The app writes these with DateTime.UtcNow; SQL Server's datetime2 lost the Kind, so mark them UTC again.
                return value switch
                {
                    DateTimeOffset dto => dto.UtcDateTime,
                    DateTime dt => DateTime.SpecifyKind(dt, DateTimeKind.Utc),
                    _ => throw new InvalidCastException($"{value.GetType().Name} is not a date/time")
                };
            case "timestamp":
                return value is DateTime t ? DateTime.SpecifyKind(t, DateTimeKind.Unspecified) : throw new InvalidCastException("not a DateTime");
            case "date":
                return value is DateTime d ? DateOnly.FromDateTime(d) : throw new InvalidCastException("not a DateTime");
            case "bytea": return (byte[])value;
            case "uuid": return value is Guid g ? g : Guid.Parse(System.Convert.ToString(value, inv)!);
            // EF Core 8 stored primitive collections (List<int>, List<string>) on SQL Server as JSON text; PostgreSQL uses native arrays.
            case "_int4": return ParseJsonArray<int>(value);
            case "_int8": return ParseJsonArray<long>(value);
            case "_text": return ParseJsonArray<string>(value);
            default: throw new InvalidCastException($"unsupported target type {udt}");
        }
    }

    private static T[] ParseJsonArray<T>(object value)
    {
        var json = value as string ?? throw new InvalidCastException("expected JSON text");
        return string.IsNullOrWhiteSpace(json) ? Array.Empty<T>() : JsonSerializer.Deserialize<T[]>(json) ?? Array.Empty<T>();
    }

    // ── helpers ─────────────────────────────────────────────────────────────

    private static string Q(string identifier) => "\"" + identifier.Replace("\"", "\"\"") + "\"";

    private static async Task<long> SourceCountAsync(SqlConnection sql, string table)
    {
        await using var cmd = new SqlCommand($"SELECT COUNT_BIG(*) FROM [dbo].[{table.Replace("]", "]]")}]", sql) { CommandTimeout = 0 };
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection pg, string q)
    {
        await using var cmd = new NpgsqlCommand(q, pg);
        return (T)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task ExecAsync(NpgsqlConnection pg, string q, NpgsqlTransaction? tx = null)
    {
        await using var cmd = new NpgsqlCommand(q, pg, tx) { CommandTimeout = 0 };
        await cmd.ExecuteNonQueryAsync();
    }
}

internal static class TypeMap
{
    private static readonly Dictionary<string, NpgsqlDbType> Map = new(StringComparer.Ordinal)
    {
        ["int2"] = NpgsqlDbType.Smallint,
        ["int4"] = NpgsqlDbType.Integer,
        ["int8"] = NpgsqlDbType.Bigint,
        ["bool"] = NpgsqlDbType.Boolean,
        ["numeric"] = NpgsqlDbType.Numeric,
        ["float4"] = NpgsqlDbType.Real,
        ["float8"] = NpgsqlDbType.Double,
        ["citext"] = NpgsqlDbType.Citext,
        ["text"] = NpgsqlDbType.Text,
        ["varchar"] = NpgsqlDbType.Varchar,
        ["timestamptz"] = NpgsqlDbType.TimestampTz,
        ["timestamp"] = NpgsqlDbType.Timestamp,
        ["date"] = NpgsqlDbType.Date,
        ["bytea"] = NpgsqlDbType.Bytea,
        ["uuid"] = NpgsqlDbType.Uuid,
        ["_int4"] = NpgsqlDbType.Array | NpgsqlDbType.Integer,
        ["_int8"] = NpgsqlDbType.Array | NpgsqlDbType.Bigint,
        ["_text"] = NpgsqlDbType.Array | NpgsqlDbType.Text,
    };

    public static bool IsSupported(string udt) => Map.ContainsKey(udt);
    public static NpgsqlDbType DbType(string udt) => Map[udt];
}
