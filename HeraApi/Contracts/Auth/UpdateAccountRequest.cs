namespace HeraApi.Contracts.Auth;

public sealed class UpdateAccountRequest
{
    public string CurrentPassword { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? NewPassword { get; init; }
}
