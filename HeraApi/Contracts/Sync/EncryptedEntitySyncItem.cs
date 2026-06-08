namespace HeraApi.Contracts.Sync;

public sealed record EncryptedEntitySyncItem(
    int Id,
    string? Ciphertext,
    DateTime UpdatedAtUtc,
    bool IsDeleted,
    string? OriginDeviceId = null);
