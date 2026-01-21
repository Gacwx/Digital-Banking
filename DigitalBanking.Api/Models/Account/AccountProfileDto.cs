namespace DigitalBanking.Api.Models.Account;

/// DTO для профиля пользователя с балансом
/// Используется для отображения информации об аккаунте
public class AccountProfileDto
{
    /// Уникальный идентификатор пользователя
    public Guid Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? MiddleName { get; set; }
    public string? Address { get; set; }
    public int? Age { get; set; }
    public decimal Balance { get; set; }
    public string? AvatarUrl { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
