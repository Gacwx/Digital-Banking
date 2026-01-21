namespace DigitalBanking.Application.DTOs;

/// DTO для данных Stripe PaymentIntent.
/// Возвращается клиенту для завершения оплаты на фронтенде.
public class StripePaymentIntentDto
{
    /// ID PaymentIntent в Stripe
    public string PaymentIntentId { get; set; } = string.Empty;

    /// Client Secret для подтверждения платежа на клиенте (через Stripe.js)
    public string ClientSecret { get; set; } = string.Empty;

    /// Статус платежа (requires_payment_method, requires_confirmation, succeeded и т.д.)
    public string Status { get; set; } = string.Empty;

    /// Сумма платежа
    public decimal Amount { get; set; }

    /// Валюта
    public string Currency { get; set; } = string.Empty;

    /// Флаг, указывающий, что PaymentIntent смоделирован для мокирования (тестирования)
    public bool IsSimulated { get; set; } = false;
}
