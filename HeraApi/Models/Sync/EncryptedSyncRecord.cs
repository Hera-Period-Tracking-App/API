namespace HeraApi.Models;

public sealed class EncryptedSyncRecord
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string? Ciphertext { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public string? OriginDeviceId { get; set; }

    public User User { get; set; } = null!;
}
