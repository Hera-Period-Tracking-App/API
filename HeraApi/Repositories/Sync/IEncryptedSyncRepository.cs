using HeraApi.Contracts.Sync;

namespace HeraApi.Repositories;

public interface IEncryptedSyncRepository
{
    Task UpsertAsync(
        int userId,
        IReadOnlyCollection<EncryptedSyncItem> items,
        DateTime receivedAtUtc,
        CancellationToken cancellationToken);
}
