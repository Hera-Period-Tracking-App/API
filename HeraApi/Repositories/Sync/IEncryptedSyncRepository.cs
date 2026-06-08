using HeraApi.Contracts.Sync;
using HeraApi.Models;

namespace HeraApi.Repositories;

public interface IEncryptedSyncRepository
{
    Task<SyncWriteResult> UpsertAsync(
        int userId,
        string? deviceId,
        IReadOnlyCollection<EncryptedSyncItem> items,
        DateTime receivedAtUtc,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EncryptedSyncRecord>> GetChangesAsync(
        int userId,
        DateTime? cursorReceivedAtUtc,
        int? cursorRecordId,
        string? excludedDeviceId,
        CancellationToken cancellationToken);
}
