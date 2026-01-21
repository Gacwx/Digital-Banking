namespace DigitalBanking.Web.Models;

/// Модель представления транзакции для отображения в UI
public class TransactionViewModel
{
    public long TransactionId { get; set; }
    
    public Guid? FromUserId { get; set; }
    
    public Guid? ToUserId { get; set; }
    
    public string? FromUserEmail { get; set; }
    
    public string? ToUserEmail { get; set; }
    
    public decimal Amount { get; set; }
    
    public string Currency { get; set; } = "USD";
    
    public DateTime CreatedAt { get; set; }
    
    public string Status { get; set; } = string.Empty;
    
    public string Type { get; set; } = string.Empty;
    
    public string? Description { get; set; }

    /// Вспомогательное свойство для определения направления транзакции
    public string GetDirection(string? currentUserId)
    {
        if (!string.IsNullOrWhiteSpace(currentUserId))
        {
            if (FromUserId?.ToString().Equals(currentUserId, StringComparison.OrdinalIgnoreCase) == true)
                return "Outgoing";
            if (ToUserId?.ToString().Equals(currentUserId, StringComparison.OrdinalIgnoreCase) == true)
                return "Incoming";
        }

        if (!FromUserId.HasValue && ToUserId.HasValue)
            return "Incoming";
        if (FromUserId.HasValue && !ToUserId.HasValue)
            return "Outgoing";

        return "Unknown";
    }

    /// Форматированная сумма с валютой
    public string FormattedAmount => $"{Amount:N2} {Currency}";
}
