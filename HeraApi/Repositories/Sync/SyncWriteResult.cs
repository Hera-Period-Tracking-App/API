namespace HeraApi.Repositories;

public sealed record SyncWriteResult(
    int AppliedItemCount,
    int IgnoredItemCount,
    int ConflictItemCount);
