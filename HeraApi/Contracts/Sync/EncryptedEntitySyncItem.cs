namespace HeraApi.Contracts.Sync;

public sealed record EncryptedEntitySyncItem(
    int Id,
    string Ciphertext,
    DateTime UpdatedAtUtc);
