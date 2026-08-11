using HeraApi.Contracts.Sync;
using HeraApi.Models;

namespace HeraApi.Services;

public sealed class EncryptedSyncRequestMapper : IEncryptedSyncRequestMapper
{
    public IReadOnlyCollection<EncryptedSyncItem> Map(EncryptedSyncRequest request)
    {
        var items = new Dictionary<(string EntityType, string EntityId), EncryptedSyncItem>();

        AddItems(items, "UserSettings", request.UserSettings);
        AddItems(items, "Cycle", request.Cycles);
        AddItems(items, "Note", request.Notes);
        AddItems(items, "AppSettings", request.AppSettings);

        return items.Values.ToList();
    }

    public EncryptedSyncPullResponse Map(IReadOnlyCollection<EncryptedSyncRecord> records, string? nextCursor)
    {
        var response = new EncryptedSyncPullResponse
        {
            NextCursor = nextCursor
        };

        foreach (var record in records)
        {
            var item = new EncryptedEntitySyncItem(
                record.EntityId,
                record.Ciphertext,
                record.UpdatedAtUtc,
                record.IsDeleted,
                record.OriginDeviceId);

            switch (record.EntityType)
            {
                case "UserSettings":
                    response.UserSettings.Add(item);
                    break;
                case "Cycle":
                    response.Cycles.Add(item);
                    break;
                case "Note":
                    response.Notes.Add(item);
                    break;
                case "AppSettings":
                    response.AppSettings.Add(item);
                    break;
            }
        }

        return response;
    }

    private static void AddItems(
        IDictionary<(string EntityType, string EntityId), EncryptedSyncItem> target,
        string entityType,
        IEnumerable<EncryptedEntitySyncItem> source)
    {
        foreach (var item in source)
        {
            var entityId = item.Id?.Trim();

            // Validate incoming item to provide a helpful 400 when the client sends malformed data
            if (string.IsNullOrWhiteSpace(entityId))
            {
                throw new InvalidOperationException($"Invalid item id for {entityType}: '{item.Id}'");
            }

            var normalizedItem = new EncryptedSyncItem(
                entityType,
                entityId,
                item.Ciphertext,
                item.UpdatedAtUtc,
                item.IsDeleted);

            var key = (entityType, entityId);
            if (!target.TryGetValue(key, out var existingItem) ||
                normalizedItem.UpdatedAtUtc >= existingItem.UpdatedAtUtc)
            {
                target[key] = normalizedItem;
            }
        }
    }
}
