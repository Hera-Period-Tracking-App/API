namespace HeraApi.Models;

public sealed record DatabasePingResponse(
    string Status,
    string Database,
    string User,
    string ServerVersion,
    DateTime ServerTimeUtc);
