using HeraApi.Models;

namespace HeraApi.Services;

public interface ITokenService
{
    (string AccessToken, DateTime ExpiresAtUtc) CreateToken(User user);
}
