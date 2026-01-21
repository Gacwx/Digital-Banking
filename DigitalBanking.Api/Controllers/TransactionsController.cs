using System.Security.Claims;
using DigitalBanking.Api.Models;
using DigitalBanking.Application.DTOs;
using DigitalBanking.Application.Interfaces;
using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Api.Controllers;


/// Контроллер для управления транзакциями пользователей.

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;
    private readonly IGenericRepository<Transaction> _transactionRepository;
    private readonly IGenericRepository<User> _userRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStripePaymentService _stripePaymentService;
    private readonly IGenericRepository<ChatMessage> _chatMessagesRepository;

    private const string DefaultCurrency = "USD";
    private const decimal MaxDepositAmount = 100000m;

    public TransactionsController(
        ITransactionService transactionService,
        IGenericRepository<Transaction> transactionRepository,
        IGenericRepository<User> userRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork,
        IStripePaymentService stripePaymentService,
        IGenericRepository<ChatMessage> chatMessagesRepository)
    {
        _transactionService = transactionService;
        _transactionRepository = transactionRepository;
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _stripePaymentService = stripePaymentService;
        _chatMessagesRepository = chatMessagesRepository;
    }


    /// Пополнение баланса пользователя (депозит через карту с использованием Stripe).
    /// 
    /// Процесс работы:
    /// 1. Если StripePaymentIntentId не указан - создаётся новый PaymentIntent в Stripe,
    ///    клиенту возвращается client_secret для подтверждения оплаты на фронтенде.
    /// 2. Если StripePaymentIntentId указан - проверяется статус платежа в Stripe.
    ///    Если платёж успешен (succeeded) - баланс пополняется, создаётся транзакция.
    /// 
    /// ВАЖНО: Клиент должен использовать Stripe.js или Stripe SDK для подтверждения платежа
    /// после получения client_secret, затем вызвать этот endpoint повторно с paymentIntentId.
    /// returns-Результат операции с новым балансом или client_secret для подтверждения
    [HttpPost("deposit")]
    [ProducesResponseType(typeof(DepositResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deposit(
        [FromBody] DepositRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Валидация модели
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Получение ID текущего пользователя из JWT токена
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                           ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { Message = "Invalid user token" });
            }

            // Поиск пользователя
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                return NotFound(new { Message = $"User with ID {userId} not found" });
            }

            // Проверка: сумма должна быть больше 0
            if (request.Amount <= 0)
            {
                return BadRequest(new { Message = "Deposit amount must be greater than zero" });
            }

            // Проверка: сумма не должна превышать разумный лимит
            if (request.Amount > MaxDepositAmount)
            {
                return BadRequest(new 
                { 
                    Message = $"Deposit amount exceeds maximum allowed limit of {MaxDepositAmount} {DefaultCurrency}" 
                });
            }

            // Проверка: пользователь не заблокирован
            if (user.IsBlocked)
            {
                return BadRequest(new { Message = "User account is blocked" });
            }

            // Проверяем, нужно ли пропускать Stripe-проверки (для учебного режима)
            var skipStripeValidation = false;

            // Шаг 1: Создание PaymentIntent в Stripe
            if (string.IsNullOrEmpty(request.StripePaymentIntentId))
            {
                var paymentIntent = await _stripePaymentService.CreatePaymentIntentAsync(
                    request.Amount,
                    DefaultCurrency,
                    userId,
                    cancellationToken);

                if (paymentIntent.IsSimulated)
                {
                    // В учебном режиме считаем платёж успешным сразу
                    request.StripePaymentIntentId = paymentIntent.PaymentIntentId;
                    skipStripeValidation = true;
                }
                else
                {
                    // Возвращаем client_secret, чтобы клиент подтвердил платёж
                    return Ok(new DepositResponse
                    {
                        Message = "Payment intent created. Please confirm payment on client side.",
                        StripeClientSecret = paymentIntent.ClientSecret,
                        StripePaymentIntentId = paymentIntent.PaymentIntentId,
                        RequiresPaymentConfirmation = true,
                        Amount = request.Amount,
                        Currency = DefaultCurrency
                    });
                }
            }

            // Шаг 2: валидируем статус платежа в Stripe, если это не симуляция
            if (!skipStripeValidation)
            {
                var paymentStatus = await _stripePaymentService.GetPaymentIntentStatusAsync(
                    request.StripePaymentIntentId!,
                    cancellationToken);

                if (!string.Equals(paymentStatus, "succeeded", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        Message = $"Payment not completed. Current status: {paymentStatus}"
                    });
                }
            }

            // Проверка: транзакция с таким PaymentIntent уже существует?
            var existingTransaction = await _transactionRepository.Query()
                .FirstOrDefaultAsync(t => t.StripePaymentIntentId == request.StripePaymentIntentId,
                    cancellationToken);

            if (existingTransaction != null)
            {
                return BadRequest(new
                {
                    Message = "This payment has already been processed",
                    TransactionId = existingTransaction.Id
                });
            }

            // Увеличение баланса
            user.Balance += request.Amount;
            user.UpdatedAt = DateTime.UtcNow;
            _userRepository.Update(user);

            // Создание транзакции
            var transaction = new Transaction
            {
                FromUserId = null, // Внешний источник (Stripe)
                ToUserId = userId,
                Amount = request.Amount,
                Currency = DefaultCurrency,
                Status = "Completed",
                Type = "Deposit",
                Description = string.IsNullOrEmpty(request.CardNumber)
                    ? "Deposit via Stripe"
                    : $"Deposit via card ending {request.CardNumber}",
                StripePaymentIntentId = request.StripePaymentIntentId,
                CreatedAt = DateTime.UtcNow
            };

            await _transactionRepository.AddAsync(transaction);

            // Создание записи аудита
            var pendingEntityId = $"pending-{Guid.NewGuid():N}";
            var auditLog = new AuditLog
            {
                UserId = userId,
                ActionType = "Deposit",
                EntityName = "Transaction",
                EntityId = pendingEntityId, // временное значение до получения ID транзакции
                Details = $"User deposited {request.Amount} {DefaultCurrency} via Stripe (PaymentIntent: {request.StripePaymentIntentId})",
                CreatedAt = DateTime.UtcNow,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
            };

            await _auditLogRepository.AddAsync(auditLog);

            // Сохранение изменений
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Обновление EntityId в аудит-логе после получения ID транзакции
            auditLog.EntityId = transaction.Id.ToString();
            _auditLogRepository.Update(auditLog);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Формирование ответа
            var response = new DepositResponse
            {
                NewBalance = user.Balance,
                Message = $"Successfully deposited {request.Amount} {DefaultCurrency}",
                TransactionId = transaction.Id,
                Currency = DefaultCurrency,
                StripePaymentIntentId = request.StripePaymentIntentId,
                RequiresPaymentConfirmation = false
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new 
            { 
                Message = "Internal server error during deposit execution", 
                Details = ex.Message 
            });
        }
    }


    /// Перевод денег другому пользователю
    /// Данные для перевода
    /// Токен отмены
    /// returns Результат транзакции
    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer(
        [FromBody] TransferRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Получение ID текущего пользователя из JWT токена
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                           ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var fromUserId))
            {
                return Unauthorized(new { Message = "Invalid user token" });
            }

            // Выполнение перевода через сервис
            var result = await _transactionService.TransferAsync(
                fromUserId,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            // Бизнес-ошибки (недостаточно средств, пользователь заблокирован и т.д.)
            return BadRequest(new { Message = ex.Message });
        }
        catch (Exception ex)
        {
            // Непредвиденные ошибки
            return StatusCode(500, new 
            { 
                Message = "Internal server error during transfer execution", 
                Details = ex.Message 
            });
        }
    }


    /// Получить список транзакций текущего пользователя
    /// Начальная дата для фильтрации (опционально)
    /// Конечная дата для фильтрации (опционально)
    /// returns Список транзакций
    [HttpGet("my")]
    public async Task<IActionResult> GetMyTransactions(
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        try
        {
            // Получение ID текущего пользователя из JWT токена
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                           ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { Message = "Invalid user token" });
            }

            // Базовый запрос: все транзакции пользователя (отправленные и полученные)
            var query = _transactionRepository.Query()
                .Include(t => t.FromUser)
                .Include(t => t.ToUser)
                .Where(t => t.FromUserId == userId || t.ToUserId == userId);

            // Фильтрация по дате начала
            if (from.HasValue)
            {
                query = query.Where(t => t.CreatedAt >= from.Value);
            }

            // Фильтрация по дате окончания
            if (to.HasValue)
            {
                query = query.Where(t => t.CreatedAt <= to.Value);
            }

            // Сортировка по дате создания (новые первыми)
            var transactions = await query
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            var result = transactions.Select(t => new TransactionListItemDto(
                t.Id,
                t.FromUserId,
                t.ToUserId,
                t.FromUser?.Email,
                t.ToUser?.Email,
                t.Amount,
                t.Currency,
                t.CreatedAt,
                t.Status,
                t.Type,
                t.Description
            )).ToList();

            return Ok(new
            {
                Total = result.Count,
                From = from,
                To = to,
                Transactions = result
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new 
            { 
                Message = "Internal server error while retrieving transactions", 
                Details = ex.Message 
            });
        }
    }

    /// Получить данные конкретной транзакции

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTransactionById(long id)
    {
        try
        {
            // Получение ID текущего пользователя из JWT токена
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                           ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { Message = "Invalid user token" });
            }

            // Поиск транзакции
            var transaction = await _transactionRepository.Query()
                .Include(t => t.FromUser)
                .Include(t => t.ToUser)
                .Where(t => t.Id == id && (t.FromUserId == userId || t.ToUserId == userId))
                .FirstOrDefaultAsync();

            if (transaction == null)
            {
                return NotFound(new { Message = $"Transaction with ID {id} not found or inaccessible" });
            }

            // Формирование результата
            var result = new TransactionListItemDto(
                transaction.Id,
                transaction.FromUserId,
                transaction.ToUserId,
                transaction.FromUser?.Email,
                transaction.ToUser?.Email,
                transaction.Amount,
                transaction.Currency,
                transaction.CreatedAt,
                transaction.Status,
                transaction.Type,
                transaction.Description
            );

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new 
            { 
                Message = "Internal server error while retrieving transaction", 
                Details = ex.Message 
            });
        }
    }


    /// Отправить сообщение
    [HttpPost("chat/send")]
    [Authorize]
    public async Task<IActionResult> SendChatMessage([FromBody] SendChatMessageRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { message = "Message text is required" });
        }

        var fromUserIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                               ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(fromUserIdString) || !Guid.TryParse(fromUserIdString, out var fromUserId))
        {
            return Unauthorized();
        }

        if (!Guid.TryParse(request.ToUserId, out var toUserGuid))
        {
            return BadRequest(new { message = "Invalid recipient ID" });
        }

        var chatMessage = new ChatMessage
        {
            FromUserId = fromUserId,
            ToUserId = toUserGuid,
            Text = request.Message,
            CreatedAt = DateTime.UtcNow
        };

        await _chatMessagesRepository.AddAsync(chatMessage);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { message = "Message sent", id = chatMessage.Id });
    }

    /// Получить сообщения с пользователем
    [HttpGet("chat/messages")]
    [Authorize]
    public async Task<IActionResult> GetChatMessages([FromQuery] string withUserId)
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                           ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(userIdString) || !Guid.TryParse(userIdString, out var userId))
        {
            return Unauthorized();
        }

        if (!Guid.TryParse(withUserId, out var withUserGuid))
        {
            return BadRequest(new { message = "Invalid user ID" });
        }

        var messages = await _chatMessagesRepository.Query()
            .Where(m =>
                (m.FromUserId == userId && m.ToUserId == withUserGuid) ||
                (m.FromUserId == withUserGuid && m.ToUserId == userId))
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

        var dtos = messages.Select(m => new
        {
            id = m.Id,
            fromUserId = m.FromUserId,
            toUserId = m.ToUserId,
            text = m.Text,
            createdAt = m.CreatedAt,
            isMine = m.FromUserId == userId
        });

        return Ok(dtos);
    }
}
