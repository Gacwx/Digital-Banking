using System.ComponentModel.DataAnnotations;

namespace DigitalBanking.Application.DTOs;

/// DTO для запроса на пополнение баланса (депозит).
/// Используется при внесении средств на счёт пользователя через карту.
public class DepositRequest
{
    /// Сумма депозита
    [Required(ErrorMessage = "Amount is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal Amount { get; set; }

    /// Номер карты (опционально, для UI/логирования).
    /// Может содержать последние 4 цифры карты для отображения.
    [StringLength(4, ErrorMessage = "Card number should contain last 4 digits")]
    public string? CardNumber { get; set; }

    /// ID PaymentIntent из Stripe (опционально).
    /// Если указан, значит платёж уже создан и нужно только подтвердить его успех.
    public string? StripePaymentIntentId { get; set; }
}
