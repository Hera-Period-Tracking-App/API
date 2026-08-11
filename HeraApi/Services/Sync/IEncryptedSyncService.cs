using HeraApi.Contracts.Sync;

namespace HeraApi.Services;

public interface IEncryptedSyncService
{
    Task<EncryptedSyncResponse> SaveAsync(string userId, EncryptedSyncRequest request, CancellationToken cancellationToken);
    Task<EncryptedSyncPullResponse> GetAsync(string userId, string? cursor, string? deviceId, CancellationToken cancellationToken);
}
