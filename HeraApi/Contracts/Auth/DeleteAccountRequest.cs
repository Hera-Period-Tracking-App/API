namespace HeraApi.Contracts.Auth;

public sealed class DeleteAccountRequest
{
    public string CurrentPassword { get; init; } = string.Empty;
}
