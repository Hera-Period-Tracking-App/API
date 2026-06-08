using HeraApi.Contracts.Sync;
using HeraApi.Data;
using HeraApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HeraApi.Repositories;

public sealed class EncryptedSyncRepository(HeraDbContext dbContext) : IEncryptedSyncRepository
{
    public async Task UpsertAsync(
        int userId,
        IReadOnlyCollection<EncryptedSyncItem> items,
        DateTime receivedAtUtc,
        CancellationToken cancellationToken)
    {
        foreach (var item in items)
        {
            var existingRecord = await dbContext.EncryptedSyncRecords
                .SingleOrDefaultAsync(
                    x => x.UserId == userId && x.EntityType == item.EntityType && x.EntityId == item.EntityId,
                    cancellationToken);

            if (existingRecord is null)
            {
                dbContext.EncryptedSyncRecords.Add(new EncryptedSyncRecord
                {
                    UserId = userId,
                    EntityType = item.EntityType,
                    EntityId = item.EntityId,
                    Ciphertext = item.Ciphertext,
                    UpdatedAtUtc = item.UpdatedAtUtc,
                    ReceivedAtUtc = receivedAtUtc
                });

                continue;
            }

            existingRecord.Ciphertext = item.Ciphertext;
            existingRecord.UpdatedAtUtc = item.UpdatedAtUtc;
            existingRecord.ReceivedAtUtc = receivedAtUtc;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
