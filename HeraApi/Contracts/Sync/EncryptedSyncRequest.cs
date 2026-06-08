namespace HeraApi.Contracts.Sync;

public sealed class EncryptedSyncRequest
{
    public string? DeviceId { get; init; }
    public List<EncryptedEntitySyncItem> UserSettings { get; init; } = [];
    public List<EncryptedEntitySyncItem> Cycles { get; init; } = [];
    public List<EncryptedEntitySyncItem> Notes { get; init; } = [];
    public List<EncryptedEntitySyncItem> AppSettings { get; init; } = [];
}
