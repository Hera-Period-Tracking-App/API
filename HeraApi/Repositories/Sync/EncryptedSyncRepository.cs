using HeraApi.Contracts.Sync;
using HeraApi.Data;
using HeraApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HeraApi.Repositories;

public sealed class EncryptedSyncRepository(HeraDbContext dbContext) : IEncryptedSyncRepository
{
    public async Task<SyncWriteResult> UpsertAsync(
        string userId,
        string? deviceId,
        IReadOnlyCollection<EncryptedSyncItem> items,
        DateTime receivedAtUtc,
        CancellationToken cancellationToken)
    {
        var appliedItemCount = 0;
        var ignoredItemCount = 0;
        var conflictItemCount = 0;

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
                    IsDeleted = item.IsDeleted,
                    UpdatedAtUtc = item.UpdatedAtUtc,
                    ReceivedAtUtc = receivedAtUtc,
                    OriginDeviceId = deviceId
                });
                appliedItemCount++;

                continue;
            }

            if (item.UpdatedAtUtc < existingRecord.UpdatedAtUtc)
            {
                ignoredItemCount++;
                conflictItemCount++;
                continue;
            }

            if (item.UpdatedAtUtc == existingRecord.UpdatedAtUtc &&
                item.Ciphertext == existingRecord.Ciphertext &&
                item.IsDeleted == existingRecord.IsDeleted)
            {
                ignoredItemCount++;
                continue;
            }

            if (item.UpdatedAtUtc == existingRecord.UpdatedAtUtc)
            {
                ignoredItemCount++;
                conflictItemCount++;
                continue;
            }

            existingRecord.Ciphertext = item.Ciphertext;
            existingRecord.IsDeleted = item.IsDeleted;
            existingRecord.UpdatedAtUtc = item.UpdatedAtUtc;
            existingRecord.ReceivedAtUtc = receivedAtUtc;
            existingRecord.OriginDeviceId = deviceId;
            appliedItemCount++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new SyncWriteResult(appliedItemCount, ignoredItemCount, conflictItemCount);
    }

    public async Task<IReadOnlyList<EncryptedSyncRecord>> GetChangesAsync(
        string userId,
        DateTime? cursorReceivedAtUtc,
        int? cursorRecordId,
        string? excludedDeviceId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.EncryptedSyncRecords
            .Where(x => x.UserId == userId);

        if (!string.IsNullOrWhiteSpace(excludedDeviceId))
        {
            query = query.Where(x => x.OriginDeviceId != excludedDeviceId);
        }

        if (cursorReceivedAtUtc.HasValue)
        {
            var recordId = cursorRecordId ?? 0;
            query = query.Where(x =>
                x.ReceivedAtUtc > cursorReceivedAtUtc.Value ||
                (x.ReceivedAtUtc == cursorReceivedAtUtc.Value && x.Id > recordId));
        }

        return await query
            .OrderBy(x => x.ReceivedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }
}
