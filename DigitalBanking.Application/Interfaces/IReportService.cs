namespace DigitalBanking.Application.Interfaces;

public interface IReportService
{
    Task<byte[]> GenerateTransactionsPdfAsync(Guid userId, DateTime? from = null, DateTime? to = null);
    Task<byte[]> GenerateTransactionsWordAsync(Guid userId, DateTime? from = null, DateTime? to = null);
}
