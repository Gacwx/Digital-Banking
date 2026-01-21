using System.Security.Claims;
using DigitalBanking.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigitalBanking.Api.Controllers;

/// Контроллер для генерации отчётов по транзакциям.
/// 
/// ВАЖНО: Отчёты генерируются в формате обычного текста (Plain Text), 
/// а не в реальных форматах PDF/DOCX. Для учебных целей это упрощённая версия.
/// 
/// В продакшн-версии использовались бы библиотеки:
/// - PDF: iTextSharp, PdfSharp, QuestPDF
/// - Word: OpenXML SDK, Aspose.Words, NPOI
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// Генерация отчёта по транзакциям в текстовом формате (вместо PDF).
    /// 
    /// ПРИМЕЧАНИЕ: Для учебного проекта отчёт возвращается как обычный текстовый файл (.txt).
    /// В реальном банковском приложении использовалась бы библиотека для генерации PDF.
    /// returns-Текстовый файл с отчётом
    [HttpGet("transactions/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerateTransactionsPdf(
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

            // Генерация текстового отчёта
            var reportBytes = await _reportService.GenerateTransactionsPdfAsync(userId, from, to);

            // Возврат файла как обычного текста (text/plain) с расширением .txt
            return File(
                reportBytes, 
                "text/plain; charset=utf-8", 
                $"transactions_report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                Message = "Internal server error while generating report",
                Details = ex.Message
            });
        }
    }

    /// Генерация отчёта по транзакциям в текстовом формате (вместо Word).
    /// 
    /// ПРИМЕЧАНИЕ: Для учебного проекта отчёт возвращается как обычный текстовый файл (.txt).
    /// В реальном банковском приложении использовалась бы библиотека для генерации DOCX.
    /// returns-Текстовый файл с отчётом
    [HttpGet("transactions/word")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerateTransactionsWord(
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

            // Генерация текстового отчёта
            var reportBytes = await _reportService.GenerateTransactionsWordAsync(userId, from, to);

            // Возврат файла как обычного текста (text/plain) с расширением .txt
            return File(
                reportBytes, 
                "text/plain; charset=utf-8", 
                $"transactions_report_table_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                Message = "Internal server error while generating report",
                Details = ex.Message
            });
        }
    }
}
