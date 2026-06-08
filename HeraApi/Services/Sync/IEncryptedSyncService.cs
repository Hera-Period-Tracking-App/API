using HeraApi.Contracts.Sync;

namespace HeraApi.Services;

public interface IEncryptedSyncService
{
    Task<EncryptedSyncResponse> SaveAsync(int userId, EncryptedSyncRequest request, CancellationToken cancellationToken);
    Task<EncryptedSyncPullResponse> GetAsync(int userId, string? cursor, string? deviceId, CancellationToken cancellationToken);
}
