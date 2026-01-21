namespace DigitalBanking.Application.DTOs;

public record TransactionResultDto(
    long TransactionId,
    Guid? FromUserId,
    Guid? ToUserId,
    decimal Amount,
    string Currency,
    DateTime CreatedAt,
    string Status
);
