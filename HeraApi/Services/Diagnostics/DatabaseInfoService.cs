using HeraApi.Data;
using HeraApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HeraApi.Services;

public sealed class DatabaseInfoService(HeraDbContext dbContext)
{
    public async Task<DatabasePingResponse> GetServerInfoAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            var connection = dbContext.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT sqlite_version(), datetime('now')
                """;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("The SQLite database returned no rows.");
            }

            return new DatabasePingResponse(
                "connected",
                connection.Database,
                "sqlite",
                reader.GetString(0),
                DateTime.Parse(reader.GetString(1)));
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }
}
