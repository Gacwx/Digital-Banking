using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace DigitalBanking.Api.Infrastructure;

public class JwtUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        var user = connection.User;
        return user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? user?.FindFirst("sub")?.Value;
    }
}
