namespace DigitalBanking.Api.Models;

public class SendChatMessageRequest
{
    public string ToUserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
