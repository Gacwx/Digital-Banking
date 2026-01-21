namespace DigitalBanking.Api.Models.Account;

public class AvatarUploadResult
{
    public string AvatarUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}
