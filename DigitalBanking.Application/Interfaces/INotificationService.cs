namespace DigitalBanking.Application.Interfaces;

public interface INotificationService
{
    Task SendMoneyReceivedNotificationAsync(
        Guid toUserId, 
        decimal amount, 
        string fromUserName, 
        string currency,
        CancellationToken cancellationToken = default);
}
