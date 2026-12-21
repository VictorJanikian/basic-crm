using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service.Backups;
using BasicCrm.Service.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BasicCrm.Infrastructure.Backups;

public class SqliteDatabaseSnapshot(DatabaseOptions options, IServiceScopeFactory scopeFactory) : IDatabaseSnapshot
{
    public async Task CreateAsync(string destinationFile, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "VACUUM INTO $path";
        command.Parameters.AddWithValue("$path", destinationFile);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RestoreAsync(string sourceFile, CancellationToken cancellationToken)
    {
        var sourceConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = sourceFile,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString();

        await using (var source = new SqliteConnection(sourceConnectionString))
        {
            await source.OpenAsync(cancellationToken);
            await EnsureIsCompatibleBackupAsync(source, cancellationToken);

            await using var live = new SqliteConnection(options.ConnectionString);
            await live.OpenAsync(cancellationToken);
            source.BackupDatabase(live);
        }

        SqliteConnection.ClearAllPools();

        // Um backup de uma versão anterior volta com o esquema antigo; as migrações o atualizam.
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CrmDbContext>().Database.MigrateAsync(cancellationToken);
    }

    private async Task EnsureIsCompatibleBackupAsync(SqliteConnection source, CancellationToken cancellationToken)
    {
        List<string> appliedMigrations;
        try
        {
            if (await ScalarAsync(source, "PRAGMA integrity_check", cancellationToken) is not "ok")
                throw new BusinessRuleException("O banco de dados dentro do backup está corrompido.");

            appliedMigrations = await ListAsync(source, "SELECT MigrationId FROM __EFMigrationsHistory", cancellationToken);
        }
        catch (SqliteException)
        {
            throw new BusinessRuleException("Este arquivo não é um backup do Basic CRM.");
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var knownMigrations = scope.ServiceProvider.GetRequiredService<CrmDbContext>().Database.GetMigrations().ToHashSet();
        if (appliedMigrations.Count == 0)
            throw new BusinessRuleException("Este arquivo não é um backup do Basic CRM.");
        if (appliedMigrations.Any(migration => !knownMigrations.Contains(migration)))
            throw new BusinessRuleException("Este backup foi feito por uma versão mais nova do Basic CRM. Atualize o sistema antes de restaurá-lo.");
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    private static async Task<List<string>> ListAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var values = new List<string>();
        while (await reader.ReadAsync(cancellationToken)) values.Add(reader.GetString(0));
        return values;
    }
}
