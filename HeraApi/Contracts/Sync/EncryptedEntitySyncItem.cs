namespace HeraApi.Contracts.Sync;

public sealed record EncryptedEntitySyncItem(
    string Id,
    string? Ciphertext,
    DateTime UpdatedAtUtc,
    bool IsDeleted,
    string? OriginDeviceId = null);
