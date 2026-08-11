using HeraApi.Contracts.Auth;

namespace HeraApi.Services;

public interface IAuthService
{
    Task<AuthResponse> SignupAsync(SignupRequest request, CancellationToken cancellationToken);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> UpdateAccountAsync(string userId, UpdateAccountRequest request, CancellationToken cancellationToken);
    Task DeleteAccountAsync(string userId, DeleteAccountRequest request, CancellationToken cancellationToken);
}
