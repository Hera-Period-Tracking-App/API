namespace HeraApi.Contracts.Sync;

public sealed record EncryptedSyncResponse(
    int SavedItemCount,
    DateTime ReceivedAtUtc);
