namespace DigitalBanking.Application.DTOs;

public record TransactionListItemDto(
    long TransactionId,
    Guid? FromUserId,
    Guid? ToUserId,
    string? FromUserEmail,
    string? ToUserEmail,
    decimal Amount,
    string Currency,
    DateTime CreatedAt,
    string Status,
    string Type,
    string? Description
);
