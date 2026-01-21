using DigitalBanking.Api.Hubs;
using DigitalBanking.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace DigitalBanking.Api.Services;

/// Сервис для отправки real-time уведомлений через SignalR.
/// 
/// Примечание: SignalR не зависит от Oracle, но данные о транзакции берутся из Oracle,
/// куда мы пишем через EF Core и миграции (таблица TRANSACTIONS).
public class NotificationService : INotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public NotificationService(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendMoneyReceivedNotificationAsync(
        Guid toUserId,
        decimal amount,
        string fromUserName,
        string currency,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.User(toUserId.ToString())
            .SendAsync("MoneyReceived", new
            {
                amount,
                fromUserName,
                currency
            }, cancellationToken);
    }
}
