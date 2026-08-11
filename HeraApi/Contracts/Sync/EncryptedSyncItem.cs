namespace HeraApi.Contracts.Sync;

public sealed record EncryptedSyncItem(
    string EntityType,
    string EntityId,
    string? Ciphertext,
    DateTime UpdatedAtUtc,
    bool IsDeleted);
