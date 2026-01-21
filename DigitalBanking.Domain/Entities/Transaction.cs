namespace DigitalBanking.Domain.Entities;

public class Transaction
{
    public long Id { get; set; }
    public Guid? FromUserId { get; set; }
    public Guid? ToUserId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? StripePaymentIntentId { get; set; }
    public string Type { get; set; } = string.Empty;

    public User? FromUser { get; set; }
    public User? ToUser { get; set; }
}
