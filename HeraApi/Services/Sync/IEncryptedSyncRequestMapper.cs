using HeraApi.Contracts.Sync;
using HeraApi.Models;

namespace HeraApi.Services;

public interface IEncryptedSyncRequestMapper
{
    IReadOnlyCollection<EncryptedSyncItem> Map(EncryptedSyncRequest request);
    EncryptedSyncPullResponse Map(IReadOnlyCollection<EncryptedSyncRecord> records, string? nextCursor);
}
