namespace HeraApi.Contracts.Auth;

public sealed class SignupRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}
