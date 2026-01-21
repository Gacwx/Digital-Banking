using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DigitalBanking.Api.Hubs;

[Authorize]
public class NotificationHub : Hub
{
    // Хаб для отправки уведомлений от сервера клиенту
}