namespace DigitalBanking.Application.DTOs;

public record TransferRequestDto(
    Guid ToUserId,
    decimal Amount,
    string? Description
);
