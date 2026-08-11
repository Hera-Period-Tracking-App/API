using HeraApi.Contracts.Auth;
using HeraApi.Models;
using HeraApi.Repositories;
using Microsoft.AspNetCore.Identity;

namespace HeraApi.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService,
    IClock clock) : IAuthService
{
    public async Task<AuthResponse> SignupAsync(SignupRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        ValidateCredentials(normalizedEmail, request.Password);

        var existingUser = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (existingUser is not null)
        {
            throw new InvalidOperationException("A user with this email already exists.");
        }

        var now = clock.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid().ToString("N"),
            Email = normalizedEmail,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await userRepository.AddAsync(user, cancellationToken);

        var token = tokenService.CreateToken(user);
        return new AuthResponse
        {
            AccessToken = token.AccessToken,
            ExpiresAtUtc = token.ExpiresAtUtc,
            UserId = user.Id,
            Email = user.Email
        };
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        ValidateCredentials(normalizedEmail, request.Password);

        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return null;
        }

        var token = tokenService.CreateToken(user);
        return new AuthResponse
        {
            AccessToken = token.AccessToken,
            ExpiresAtUtc = token.ExpiresAtUtc,
            UserId = user.Id,
            Email = user.Email
        };
    }

    public async Task<AuthResponse> UpdateAccountAsync(string userId, UpdateAccountRequest request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("User account was not found.");

        RequirePassword(request.CurrentPassword, "Current password is required.");

        var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("The current password is incorrect.");
        }

        var hasEmailChange = !string.IsNullOrWhiteSpace(request.Email);
        var hasPasswordChange = !string.IsNullOrWhiteSpace(request.NewPassword);

        if (!hasEmailChange && !hasPasswordChange)
        {
            throw new InvalidOperationException("Provide a new email or a new password.");
        }

        if (hasEmailChange)
        {
            var normalizedEmail = NormalizeEmail(request.Email!);
            ValidateEmail(normalizedEmail);

            if (!string.Equals(user.Email, normalizedEmail, StringComparison.Ordinal))
            {
                var existingUser = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
                if (existingUser is not null && !string.Equals(existingUser.Id, user.Id, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("A user with this email already exists.");
                }

                user.Email = normalizedEmail;
            }
        }

        if (hasPasswordChange)
        {
            ValidatePassword(request.NewPassword!);
            user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword!);
        }

        user.UpdatedAtUtc = clock.UtcNow;
        await userRepository.UpdateAsync(user, cancellationToken);

        var token = tokenService.CreateToken(user);
        return new AuthResponse
        {
            AccessToken = token.AccessToken,
            ExpiresAtUtc = token.ExpiresAtUtc,
            UserId = user.Id,
            Email = user.Email
        };
    }

    public async Task DeleteAccountAsync(string userId, DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("User account was not found.");

        RequirePassword(request.CurrentPassword, "Current password is required.");

        var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("The current password is incorrect.");
        }

        await userRepository.DeleteAsync(user, cancellationToken);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static void ValidateCredentials(string email, string password)
    {
        ValidateEmail(email);
        ValidatePassword(password);
    }

    private static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("Email is required.");
        }
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            throw new InvalidOperationException("Password must be at least 8 characters long.");
        }
    }

    private static void RequirePassword(string password, string message)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(message);
        }
    }
}
