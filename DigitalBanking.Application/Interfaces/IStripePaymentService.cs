using DigitalBanking.Application.DTOs;

namespace DigitalBanking.Application.Interfaces;

/// Сервис для интеграции с платёжной системой Stripe.
/// Обрабатывает создание PaymentIntent и подтверждение платежей.
public interface IStripePaymentService
{
    /// Создать намерение платежа (PaymentIntent) в Stripe.
    /// Клиент использует client_secret для подтверждения платежа на фронтенде.
    /// returns-DTO с данными PaymentIntent
    Task<StripePaymentIntentDto> CreatePaymentIntentAsync(
        decimal amount,
        string currency,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// Проверить статус PaymentIntent в Stripe.
    /// Используется для подтверждения успешной оплаты.
    /// returns-Статус платежа (succeeded, processing, requires_payment_method и т.д.)
    Task<string> GetPaymentIntentStatusAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default);
}
