namespace DigitalBanking.Domain.Entities;

public class FileResource
{
    public long Id { get; set; }
    public Guid? UserId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Type { get; set; } = string.Empty;

    public User? User { get; set; }
}
