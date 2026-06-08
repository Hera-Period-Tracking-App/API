namespace HeraApi.Contracts.Sync;

public sealed record EncryptedSyncResponse(
    int AppliedItemCount,
    int IgnoredItemCount,
    int ConflictItemCount,
    string NextCursor);
