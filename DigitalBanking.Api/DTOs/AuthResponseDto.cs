namespace DigitalBanking.Api.DTOs;

public record AuthResponseDto(
    string Token,
    string UserName,
    string Email,
    string Role
);
