using HeraApi.Contracts.Sync;
using HeraApi.Repositories;

namespace HeraApi.Services;

public sealed class EncryptedSyncService(
    IEncryptedSyncRepository encryptedSyncRepository,
    IEncryptedSyncRequestMapper encryptedSyncRequestMapper,
    IClock clock) : IEncryptedSyncService
{
    public async Task<EncryptedSyncResponse> SaveAsync(string userId, EncryptedSyncRequest request, CancellationToken cancellationToken)
    {
        var receivedAtUtc = clock.UtcNow;
        var items = encryptedSyncRequestMapper.Map(request);
        var result = await encryptedSyncRepository.UpsertAsync(userId, request.DeviceId, items, receivedAtUtc, cancellationToken);

        var nextCursor = BuildCursor(receivedAtUtc, int.MaxValue);
        return new EncryptedSyncResponse(result.AppliedItemCount, result.IgnoredItemCount, result.ConflictItemCount, nextCursor);
    }

    public async Task<EncryptedSyncPullResponse> GetAsync(string userId, string? cursor, string? deviceId, CancellationToken cancellationToken)
    {
        var parsedCursor = ParseCursor(cursor);
        var records = await encryptedSyncRepository.GetChangesAsync(
            userId,
            parsedCursor?.ReceivedAtUtc,
            parsedCursor?.RecordId,
            deviceId,
            cancellationToken);

        string? nextCursor = null;
        if (records.Count > 0)
        {
            var lastRecord = records[^1];
            nextCursor = BuildCursor(lastRecord.ReceivedAtUtc, lastRecord.Id);
        }

        return encryptedSyncRequestMapper.Map(records, nextCursor);
    }

    private static string BuildCursor(DateTime receivedAtUtc, int recordId)
    {
        return $"{receivedAtUtc.Ticks}:{recordId}";
    }

    private static (DateTime ReceivedAtUtc, int RecordId)? ParseCursor(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return null;
        }

        var parts = cursor.Split(':', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2 ||
            !long.TryParse(parts[0], out var ticks) ||
            !int.TryParse(parts[1], out var recordId))
        {
            throw new InvalidOperationException("Invalid sync cursor.");
        }

        return (new DateTime(ticks, DateTimeKind.Utc), recordId);
    }
}
