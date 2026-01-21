using DigitalBanking.Application.DTOs;
using DigitalBanking.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;

namespace DigitalBanking.Application.Services;

/// Сервис для интеграции с платёжной системой Stripe.
/// Поддерживает создание PaymentIntent и проверку статуса платежа.
public class StripePaymentService : IStripePaymentService
{
    private readonly string? _secretKey;
    private readonly ILogger<StripePaymentService> _logger;
    private readonly bool _isEnabled;

    public StripePaymentService(IConfiguration configuration, ILogger<StripePaymentService> logger)
    {
        _logger = logger;
        _secretKey = configuration["Stripe:SecretKey"];
        bool? explicitFlag = null;
        var flagValue = configuration["Stripe:IsEnabled"];
        if (bool.TryParse(flagValue, out var parsedFlag))
        {
            explicitFlag = parsedFlag;
        }

        var desiredLiveMode = explicitFlag ?? (!LooksLikePlaceholder(_secretKey));

        if (desiredLiveMode && !string.IsNullOrWhiteSpace(_secretKey))
        {
            _isEnabled = true;
            StripeConfiguration.ApiKey = _secretKey;
            _logger.LogInformation("StripePaymentService running in live mode (API key configured).");
        }
        else
        {
            _isEnabled = false;
            _logger.LogWarning("StripePaymentService running in simulated mode. Configure Stripe:IsEnabled=true and valid keys to enable live payments.");
        }
    }

    /// Создать платёжное намерение (PaymentIntent) в Stripe.
    public async Task<StripePaymentIntentDto> CreatePaymentIntentAsync(
        decimal amount,
        string currency,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (!_isEnabled)
        {
            return new StripePaymentIntentDto
            {
                PaymentIntentId = $"simulated_pi_{Guid.NewGuid():N}",
                ClientSecret = $"simulated_secret_{Guid.NewGuid():N}",
                Status = "succeeded",
                Amount = amount,
                Currency = currency,
                IsSimulated = true
            };
        }

        try
        {
            var options = new PaymentIntentCreateOptions
            {
                // Stripe принимает в минимальных денежных единицах (центы для USD)
                Amount = (long)(amount * 100),
                Currency = currency.ToLower(),
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                {
                    Enabled = true,
                },
                Metadata = new Dictionary<string, string>
                {
                    { "userId", userId.ToString() },
                    { "transactionType", "Deposit" }
                }
            };

            var service = new PaymentIntentService();
            var paymentIntent = await service.CreateAsync(options, cancellationToken: cancellationToken);

            return new StripePaymentIntentDto
            {
                PaymentIntentId = paymentIntent.Id,
                ClientSecret = paymentIntent.ClientSecret,
                Status = paymentIntent.Status,
                Amount = amount,
                Currency = currency,
                IsSimulated = false
            };
        }
        catch (StripeException ex)
        {
            throw new InvalidOperationException($"Stripe error: {ex.Message}", ex);
        }
    }

    /// Проверить статус PaymentIntent в Stripe.
    public async Task<string> GetPaymentIntentStatusAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default)
    {
        if (!_isEnabled)
        {
            return "succeeded";
        }

        try
        {
            var service = new PaymentIntentService();
            var paymentIntent = await service.GetAsync(paymentIntentId, cancellationToken: cancellationToken);
            
            return paymentIntent.Status;
        }
        catch (StripeException ex)
        {
            throw new InvalidOperationException($"Stripe error: {ex.Message}", ex);
        }
    }

    private static bool LooksLikePlaceholder(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return true;
        }

        return key.Contains("YOUR_SECRET", StringComparison.OrdinalIgnoreCase)
               || key.Contains("YOUR_PUBLISHABLE", StringComparison.OrdinalIgnoreCase)
               || key.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase);
    }
}
