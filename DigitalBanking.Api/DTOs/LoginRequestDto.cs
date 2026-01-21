namespace DigitalBanking.Api.DTOs;

public record LoginRequestDto(
    string UserNameOrEmail,
    string Password
);
