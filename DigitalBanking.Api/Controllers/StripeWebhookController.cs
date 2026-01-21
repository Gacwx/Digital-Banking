using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;

namespace DigitalBanking.Api.Controllers;

/// Контроллер для обработки webhook событий от Stripe.
/// Stripe отправляет события о статусе платежей (успех, отмена и т.д.)
[Route("api/[controller]")]
[ApiController]
public class StripeWebhookController : ControllerBase
{
    private readonly IGenericRepository<Transaction> _transactionRepository;
    private readonly IGenericRepository<User> _userRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly ILogger<StripeWebhookController> _logger;

    private const string DefaultCurrency = "USD";

    public StripeWebhookController(
        IGenericRepository<Transaction> transactionRepository,
        IGenericRepository<User> userRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        ILogger<StripeWebhookController> logger)
    {
        _transactionRepository = transactionRepository;
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _logger = logger;
    }

    /// Endpoint для обработки webhook событий от Stripe.
    /// ВАЖНО: URL этого endpoint должен быть зарегистрирован в Stripe Dashboard.
    [HttpPost]
    public async Task<IActionResult> HandleWebhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var webhookSecret = _configuration["Stripe:WebhookSecret"];

        try
        {
            var stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                webhookSecret
            );

            _logger.LogInformation($"Stripe webhook received: {stripeEvent.Type}");

            // Обработка различных типов событий
            switch (stripeEvent.Type)
            {
                case "payment_intent.succeeded":
                    await HandlePaymentIntentSucceededAsync(stripeEvent);
                    break;

                case "payment_intent.payment_failed":
                    await HandlePaymentIntentFailedAsync(stripeEvent);
                    break;

                case "payment_intent.canceled":
                    await HandlePaymentIntentCanceledAsync(stripeEvent);
                    break;

                default:
                    _logger.LogInformation($"Unhandled event type: {stripeEvent.Type}");
                    break;
            }

            return Ok();
        }
        catch (StripeException ex)
        {
            _logger.LogError($"Stripe webhook error: {ex.Message}");
            return BadRequest();
        }
        catch (Exception ex)
        {
            _logger.LogError($"Webhook processing error: {ex.Message}");
            return StatusCode(500);
        }
    }

    /// Обработка успешного платежа.
    /// Автоматически пополняет баланс пользователя при подтверждении оплаты.
    private async Task HandlePaymentIntentSucceededAsync(Event stripeEvent)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return;

        // Проверка: уже обработан?
        var existingTransaction = await _transactionRepository.Query()
            .FirstOrDefaultAsync(t => t.StripePaymentIntentId == paymentIntent.Id);

        if (existingTransaction != null)
        {
            _logger.LogInformation($"PaymentIntent {paymentIntent.Id} already processed");
            return;
        }

        // Извлечение userId из metadata
        if (!paymentIntent.Metadata.TryGetValue("userId", out var userIdString) ||
            !Guid.TryParse(userIdString, out var userId))
        {
            _logger.LogWarning($"UserId not found in PaymentIntent metadata: {paymentIntent.Id}");
            return;
        }

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            _logger.LogWarning($"User {userId} not found for PaymentIntent {paymentIntent.Id}");
            return;
        }

        // Пополнение баланса
        var amount = paymentIntent.Amount / 100m; // Stripe хранит в центах
        user.Balance += amount;
        user.UpdatedAt = DateTime.UtcNow;
        _userRepository.Update(user);

        // Создание транзакции
        var transaction = new Transaction
        {
            FromUserId = null,
            ToUserId = userId,
            Amount = amount,
            Currency = paymentIntent.Currency.ToUpper(),
            Status = "Completed",
            Type = "Deposit",
            Description = "Deposit via Stripe (auto-processed)",
            StripePaymentIntentId = paymentIntent.Id,
            CreatedAt = DateTime.UtcNow
        };

        await _transactionRepository.AddAsync(transaction);

        // Аудит-лог
        var auditLog = new AuditLog
        {
            UserId = userId,
            ActionType = "Deposit",
            EntityName = "Transaction",
            EntityId = paymentIntent.Id,
            Details = $"Auto-deposit via Stripe webhook: {amount} {paymentIntent.Currency.ToUpper()}",
            CreatedAt = DateTime.UtcNow,
            IpAddress = "Stripe Webhook"
        };

        await _auditLogRepository.AddAsync(auditLog);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation($"Deposit completed for user {userId}: {amount} {paymentIntent.Currency.ToUpper()}");
    }

    /// Обработка неудачного платежа.
    private async Task HandlePaymentIntentFailedAsync(Event stripeEvent)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return;

        _logger.LogWarning($"PaymentIntent failed: {paymentIntent.Id}");

        // Логирование для аудита
        if (paymentIntent.Metadata.TryGetValue("userId", out var userIdString) &&
            Guid.TryParse(userIdString, out var userId))
        {
            var auditLog = new AuditLog
            {
                UserId = userId,
                ActionType = "DepositFailed",
                EntityName = "PaymentIntent",
                EntityId = paymentIntent.Id,
                Details = $"Payment failed: {paymentIntent.LastPaymentError?.Message ?? "Unknown error"}",
                CreatedAt = DateTime.UtcNow,
                IpAddress = "Stripe Webhook"
            };

            await _auditLogRepository.AddAsync(auditLog);
            await _unitOfWork.SaveChangesAsync();
        }
    }

    /// Обработка отменённого платежа.
    private async Task HandlePaymentIntentCanceledAsync(Event stripeEvent)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return;

        _logger.LogInformation($"PaymentIntent canceled: {paymentIntent.Id}");

        if (paymentIntent.Metadata.TryGetValue("userId", out var userIdString) &&
            Guid.TryParse(userIdString, out var userId))
        {
            var auditLog = new AuditLog
            {
                UserId = userId,
                ActionType = "DepositCanceled",
                EntityName = "PaymentIntent",
                EntityId = paymentIntent.Id,
                Details = "Payment canceled by user or system",
                CreatedAt = DateTime.UtcNow,
                IpAddress = "Stripe Webhook"
            };

            await _auditLogRepository.AddAsync(auditLog);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}