namespace DigitalBanking.Application.DTOs;

/// DTO ответа на успешный депозит.
/// Возвращается после успешного пополнения баланса.
public class DepositResponse
{
    /// Новый баланс пользователя после депозита
    public decimal NewBalance { get; set; }

    /// Сумма депозита
    public decimal Amount { get; set; }

    /// Сообщение об успешном выполнении операции
    public string Message { get; set; } = string.Empty;

    /// ID созданной транзакции
    public long TransactionId { get; set; }

    /// Валюта
    public string Currency { get; set; } = "USD";

    /// Client Secret от Stripe (если платёж только создан, но не завершён).
    /// Используется клиентом для подтверждения оплаты через Stripe.js.
    public string? StripeClientSecret { get; set; }

    /// ID PaymentIntent в Stripe
    public string? StripePaymentIntentId { get; set; }

    /// Требуется ли дополнительное подтверждение платежа на клиенте
    public bool RequiresPaymentConfirmation { get; set; }
}
