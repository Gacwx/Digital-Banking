using System.Text;
using DigitalBanking.Application.Interfaces;
using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Application.Services;

/// Сервис для генерации отчётов по транзакциям.
/// 
/// ВАЖНО: Данные берутся из таблицы TRANSACTIONS в Oracle, созданной через EF Core миграции.
/// 
/// Примечание: Отчёты генерируются в формате обычного текста (Plain Text), 
/// а не в реальных форматах PDF/DOCX. Для учебных целей это упрощённая версия.
/// В продакшн-версии использовались бы библиотеки типа iTextSharp (PDF) или OpenXML (Word).
public class ReportService : IReportService
{
    private readonly IGenericRepository<Transaction> _transactionRepository;

    public ReportService(IGenericRepository<Transaction> transactionRepository)
    {
        _transactionRepository = transactionRepository;
    }

    public async Task<byte[]> GenerateTransactionsPdfAsync(Guid userId, DateTime? from = null, DateTime? to = null)
    {
        // Получаем транзакции из Oracle
        var transactions = await GetUserTransactionsAsync(userId, from, to);

        // Формируем текстовый отчёт
        var report = new StringBuilder();
        
        // ЗАГОЛОВОК - явно указываем формат
        report.AppendLine("TRANSACTION REPORT (Plain Text Format)");
        report.AppendLine();
        report.AppendLine("NOTE: This is a simplified text-based report for educational purposes.");
        report.AppendLine("In a production environment, this would be a real PDF document generated");
        report.AppendLine("using libraries like iTextSharp or PdfSharp.");
        report.AppendLine();
        report.AppendLine("=".PadRight(80, '='));
        report.AppendLine("TRANSACTION REPORT");
        report.AppendLine("=".PadRight(80, '='));
        report.AppendLine();
        report.AppendLine($"User ID: {userId}");
        report.AppendLine($"Report Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        
        if (from.HasValue)
            report.AppendLine($"From Date: {from.Value:yyyy-MM-dd}");
        if (to.HasValue)
            report.AppendLine($"To Date: {to.Value:yyyy-MM-dd}");
        
        report.AppendLine();
        report.AppendLine($"Total Transactions: {transactions.Count}");
        report.AppendLine("=".PadRight(80, '='));
        report.AppendLine();

        // Детализация транзакций в таблице
        if (transactions.Count == 0)
        {
            report.AppendLine("No transactions found for the specified period.");
        }
        else
        {
            foreach (var transaction in transactions)
            {
                report.AppendLine($"Date: {transaction.CreatedAt:yyyy-MM-dd HH:mm:ss}");
                report.AppendLine($"Transaction ID: {transaction.Id}");
                report.AppendLine($"Type: {transaction.Type}");
                report.AppendLine($"Amount: {transaction.Amount} {transaction.Currency}");
                report.AppendLine($"Status: {transaction.Status}");
                
                if (transaction.FromUserId == userId)
                    report.AppendLine($"Direction: Outgoing (To User: {transaction.ToUserId})");
                else
                    report.AppendLine($"Direction: Incoming (From User: {transaction.FromUserId})");
                
                if (!string.IsNullOrEmpty(transaction.Description))
                    report.AppendLine($"Description: {transaction.Description}");
                
                report.AppendLine("-".PadRight(80, '-'));
            }
        }

        report.AppendLine();
        report.AppendLine("=".PadRight(80, '='));
        report.AppendLine("END OF REPORT");
        report.AppendLine("=".PadRight(80, '='));

        // Конвертация в byte[]
        return Encoding.UTF8.GetBytes(report.ToString());
    }

    public async Task<byte[]> GenerateTransactionsWordAsync(Guid userId, DateTime? from = null, DateTime? to = null)
    {
        // Получаем транзакции из Oracle
        var transactions = await GetUserTransactionsAsync(userId, from, to);

        // Формируем текстовый отчёт в формате Word (упрощённо)
        var report = new StringBuilder();
        
        // ЗАГОЛОВОК - явно указываем формат
        report.AppendLine("TRANSACTION REPORT (Plain Text Format)");
        report.AppendLine();
        report.AppendLine("NOTE: This is a simplified text-based report for educational purposes.");
        report.AppendLine("In a production environment, this would be a real Microsoft Word document");
        report.AppendLine("generated using libraries like OpenXML SDK or Aspose.Words.");
        report.AppendLine();
        report.AppendLine("=".PadRight(80, '='));
        report.AppendLine();
        
        report.AppendLine($"User ID: {userId}");
        report.AppendLine($"Report Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        
        if (from.HasValue)
            report.AppendLine($"From Date: {from.Value:yyyy-MM-dd}");
        if (to.HasValue)
            report.AppendLine($"To Date: {to.Value:yyyy-MM-dd}");
        
        report.AppendLine();
        report.AppendLine($"Total Transactions: {transactions.Count}");
        report.AppendLine();

        // Таблица транзакций
        report.AppendLine("| Date                | ID      | Type              | Amount       | Status    | Direction |");
        report.AppendLine("|---------------------|---------|-------------------|--------------|-----------|-----------|");

        if (transactions.Count == 0)
        {
            report.AppendLine("| No transactions found for the specified period.                                       |");
        }
        else
        {
            foreach (var transaction in transactions)
            {
                var date = transaction.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                var id = transaction.Id.ToString().PadRight(7);
                var type = transaction.Type.PadRight(17);
                var amount = $"{transaction.Amount} {transaction.Currency}".PadRight(12);
                var status = transaction.Status.PadRight(9);
                var direction = transaction.FromUserId == userId ? "Outgoing" : "Incoming";

                report.AppendLine($"| {date} | {id} | {type} | {amount} | {status} | {direction.PadRight(9)} |");
            }
        }

        report.AppendLine();
        report.AppendLine("Detailed Information:");
        report.AppendLine();

        foreach (var transaction in transactions)
        {
            report.AppendLine($"Transaction #{transaction.Id}");
            report.AppendLine($"  - Date: {transaction.CreatedAt:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"  - Type: {transaction.Type}");
            report.AppendLine($"  - Amount: {transaction.Amount} {transaction.Currency}");
            report.AppendLine($"  - Status: {transaction.Status}");
            report.AppendLine($"  - From: {transaction.FromUserId}");
            report.AppendLine($"  - To: {transaction.ToUserId}");
            
            if (!string.IsNullOrEmpty(transaction.Description))
                report.AppendLine($"  - Description: {transaction.Description}");
            
            report.AppendLine();
        }

        report.AppendLine("--- End of Report ---");

        // Конвертация в byte[]
        return Encoding.UTF8.GetBytes(report.ToString());
    }

    /// Получить транзакции пользователя из Oracle с фильтрацией по датам.
    private async Task<List<Transaction>> GetUserTransactionsAsync(Guid userId, DateTime? from, DateTime? to)
    {
        // Базовый запрос: все транзакции пользователя (отправленные и полученные)
        var query = _transactionRepository.Query()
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
        return await query
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }
}
