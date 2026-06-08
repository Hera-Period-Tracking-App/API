namespace HeraApi.Contracts.Sync;

public sealed record EncryptedSyncItem(
    string EntityType,
    int EntityId,
    string? Ciphertext,
    DateTime UpdatedAtUtc,
    bool IsDeleted);
