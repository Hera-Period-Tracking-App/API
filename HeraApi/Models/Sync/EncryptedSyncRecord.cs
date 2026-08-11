
namespace HeraApi.Models;

public sealed class EncryptedSyncRecord
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? Ciphertext { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public string? OriginDeviceId { get; set; }

    public User User { get; set; } = null!;
}
