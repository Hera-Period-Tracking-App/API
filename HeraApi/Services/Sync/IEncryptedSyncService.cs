using HeraApi.Contracts.Sync;

namespace HeraApi.Services;

public interface IEncryptedSyncService
{
    Task<EncryptedSyncResponse> SaveAsync(int userId, EncryptedSyncRequest request, CancellationToken cancellationToken);
}
