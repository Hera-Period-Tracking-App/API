using HeraApi.Contracts.Sync;

namespace HeraApi.Services;

public interface IEncryptedSyncRequestMapper
{
    IReadOnlyCollection<EncryptedSyncItem> Map(EncryptedSyncRequest request);
}
