using HeraApi.Contracts.Sync;
using HeraApi.Repositories;

namespace HeraApi.Services;

public sealed class EncryptedSyncService(
    IEncryptedSyncRepository encryptedSyncRepository,
    IEncryptedSyncRequestMapper encryptedSyncRequestMapper,
    IClock clock) : IEncryptedSyncService
{
    public async Task<EncryptedSyncResponse> SaveAsync(int userId, EncryptedSyncRequest request, CancellationToken cancellationToken)
    {
        var receivedAtUtc = clock.UtcNow;
        var items = encryptedSyncRequestMapper.Map(request);

        await encryptedSyncRepository.UpsertAsync(userId, items, receivedAtUtc, cancellationToken);

        return new EncryptedSyncResponse(items.Count, receivedAtUtc);
    }
}
