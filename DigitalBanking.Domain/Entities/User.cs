namespace DigitalBanking.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string? Address { get; set; }
    public int? Age { get; set; }
    public string? AvatarUrl { get; set; }
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsBlocked { get; set; }
    public string Role { get; set; } = string.Empty;

    public ICollection<Transaction> TransactionsFrom { get; set; } = new List<Transaction>();
    public ICollection<Transaction> TransactionsTo { get; set; } = new List<Transaction>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<ChatMessage> ChatMessagesFrom { get; set; } = new List<ChatMessage>();
    public ICollection<ChatMessage> ChatMessagesTo { get; set; } = new List<ChatMessage>();
    public ICollection<FileResource> FileResources { get; set; } = new List<FileResource>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
