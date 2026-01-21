using DigitalBanking.Application.DTOs;

namespace DigitalBanking.Application.Interfaces;

public interface ITransactionService
{
    Task<TransactionResultDto> TransferAsync(
        Guid fromUserId, 
        TransferRequestDto request, 
        CancellationToken cancellationToken = default);
}
