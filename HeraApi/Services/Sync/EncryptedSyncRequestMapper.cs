using HeraApi.Contracts.Sync;

namespace HeraApi.Services;

public sealed class EncryptedSyncRequestMapper : IEncryptedSyncRequestMapper
{
    public IReadOnlyCollection<EncryptedSyncItem> Map(EncryptedSyncRequest request)
    {
        var items = new List<EncryptedSyncItem>(
            request.UserSettings.Count +
            request.Cycles.Count +
            request.Notes.Count +
            request.AppSettings.Count);

        AddItems(items, "UserSettings", request.UserSettings);
        AddItems(items, "Cycle", request.Cycles);
        AddItems(items, "Note", request.Notes);
        AddItems(items, "AppSettings", request.AppSettings);

        return items;
    }

    private static void AddItems(
        ICollection<EncryptedSyncItem> target,
        string entityType,
        IEnumerable<EncryptedEntitySyncItem> source)
    {
        foreach (var item in source)
        {
            target.Add(new EncryptedSyncItem(
                entityType,
                item.Id,
                item.Ciphertext,
                item.UpdatedAtUtc));
        }
    }
}
