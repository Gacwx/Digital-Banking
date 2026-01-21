namespace DigitalBanking.Api.DTOs;

public record RegisterRequestDto(
    string UserName,
    string Email,
    string Password,
    string FirstName,
    string LastName
);
