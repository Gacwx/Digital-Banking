using DigitalBanking.Application.DTOs;
using DigitalBanking.Application.Interfaces;
using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using DigitalBanking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Application.Services;

/// Сервис для обработки финансовых транзакций между пользователями.
public class TransactionService : ITransactionService
{
    private readonly IGenericRepository<User> _usersRepository;
    private readonly IGenericRepository<Transaction> _transactionsRepository;
    private readonly IGenericRepository<AuditLog> _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DigitalBankingDbContext _dbContext;
    private readonly INotificationService _notificationService;

    private const string DefaultCurrency = "USD";

    public TransactionService(
        IGenericRepository<User> usersRepository,
        IGenericRepository<Transaction> transactionsRepository,
        IGenericRepository<AuditLog> auditLogRepository,
        IUnitOfWork unitOfWork,
        DigitalBankingDbContext dbContext,
        INotificationService notificationService)
    {
        _usersRepository = usersRepository;
        _transactionsRepository = transactionsRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _dbContext = dbContext;
        _notificationService = notificationService;
    }

    public async Task<TransactionResultDto> TransferAsync(
        Guid fromUserId,
        TransferRequestDto request,
        CancellationToken cancellationToken = default)
    {
        // Валидация суммы перевода
        if (request.Amount <= 0)
        {
            throw new InvalidOperationException("Transfer amount must be greater than zero");
        }

        // Поиск отправителя
        var fromUser = await _usersRepository.GetByIdAsync(fromUserId);
        if (fromUser == null)
        {
            throw new InvalidOperationException($"Sender user with ID {fromUserId} not found");
        }

        // Поиск получателя
        var toUser = await _usersRepository.GetByIdAsync(request.ToUserId);
        if (toUser == null)
        {
            throw new InvalidOperationException($"Recipient user with ID {request.ToUserId} not found");
        }

        // Проверка на блокировку отправителя
        if (fromUser.IsBlocked)
        {
            throw new InvalidOperationException("Sender user is blocked");
        }

        // Проверка на блокировку получателя
        if (toUser.IsBlocked)
        {
            throw new InvalidOperationException("Recipient user is blocked");
        }

        // Проверка достаточности средств
        if (fromUser.Balance < request.Amount)
        {
            throw new InvalidOperationException(
                $"Insufficient funds. Available: {fromUser.Balance}, required: {request.Amount}");
        }

        // Начало транзакции базы данных
        using var dbTransaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Списание средств с отправителя
            fromUser.Balance -= request.Amount;
            fromUser.UpdatedAt = DateTime.UtcNow;
            _usersRepository.Update(fromUser);

            // Зачисление средств получателю
            toUser.Balance += request.Amount;
            toUser.UpdatedAt = DateTime.UtcNow;
            _usersRepository.Update(toUser);

            // Создание записи транзакции
            var transaction = new Transaction
            {
                FromUserId = fromUserId,
                ToUserId = request.ToUserId,
                Amount = request.Amount,
                Currency = DefaultCurrency,
                CreatedAt = DateTime.UtcNow,
                Status = "Completed",
                Description = request.Description ?? "Transfer between users",
                Type = "InternalTransfer"
            };
            await _transactionsRepository.AddAsync(transaction);

            // Создание записи аудита
            var auditLog = new AuditLog
            {
                UserId = fromUserId,
                ActionType = "TransferCreated",
                EntityName = "Transaction",
                EntityId = transaction.Id.ToString(),
                Details = $"Transfer {request.Amount} {DefaultCurrency} from {fromUser.UserName} to {toUser.UserName}",
                CreatedAt = DateTime.UtcNow,
                IpAddress = "127.0.0.1" // В реальном приложении получать из HttpContext
            };
            await _auditLogRepository.AddAsync(auditLog);

            // Сохранение всех изменений
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Коммит транзакции
            await dbTransaction.CommitAsync(cancellationToken);

            // Отправка real-time уведомления получателю через SignalR
            // Не прерываем выполнение, если уведомление не отправилось
            try
            {
                await _notificationService.SendMoneyReceivedNotificationAsync(
                    request.ToUserId,
                    request.Amount,
                    fromUser.UserName,
                    DefaultCurrency,
                    cancellationToken);
            }
            catch
            {
                // Логируем ошибку, но не прерываем выполнение
                // Транзакция уже закоммичена в БД
            }

            // Возврат результата
            return new TransactionResultDto(
                TransactionId: transaction.Id,
                FromUserId: transaction.FromUserId,
                ToUserId: transaction.ToUserId,
                Amount: transaction.Amount,
                Currency: transaction.Currency,
                CreatedAt: transaction.CreatedAt,
                Status: transaction.Status
            );
        }
        catch
        {
            // Откат транзакции при ошибке
            await dbTransaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
