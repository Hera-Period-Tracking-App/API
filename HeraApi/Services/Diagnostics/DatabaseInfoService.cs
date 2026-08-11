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
            command.CommandText = "SELECT CURRENT_TIMESTAMP";

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("The database returned no rows.");
            }

            return new DatabasePingResponse(
                "connected",
                connection.Database,
                dbContext.Database.ProviderName ?? "unknown",
                connection.ServerVersion,
                reader.GetFieldValue<DateTime>(0));
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }
}
