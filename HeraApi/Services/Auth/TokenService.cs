using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HeraApi.Configuration;
using HeraApi.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HeraApi.Services;

public sealed class TokenService(IOptions<JwtOptions> jwtOptions, IClock clock) : ITokenService
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public (string AccessToken, DateTime ExpiresAtUtc) CreateToken(User user)
    {
        var expiresAtUtc = clock.UtcNow.AddMinutes(_jwtOptions.ExpirationMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
