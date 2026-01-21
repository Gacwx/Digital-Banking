using DigitalBanking.Domain.Entities;

namespace DigitalBanking.Api.Services;

public interface ITokenService
{
    string GenerateAccessToken(User user);
}
