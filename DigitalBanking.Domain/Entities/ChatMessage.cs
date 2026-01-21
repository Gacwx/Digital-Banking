namespace DigitalBanking.Domain.Entities;

public class ChatMessage
{
    public long Id { get; set; }
    public Guid FromUserId { get; set; }
    public Guid? ToUserId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public User FromUser { get; set; } = null!;
    public User? ToUser { get; set; }
}
