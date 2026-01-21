using System.Text;
using System.Text.Json;
using DigitalBanking.Web.Models;
using DigitalBanking.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DigitalBanking.Web.Controllers;

[Route("[controller]/[action]")]
public class HistoryController : Controller
{
    private readonly IApiClient _apiClient;

    public HistoryController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    // GET: /History/Index
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? from = null, DateTime? to = null)
    {
        // Ensure the user is authenticated (session contains JwtToken)
        var token = HttpContext.Session.GetString("JwtToken");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            // Build API URL with optional from/to
            var url = "/api/transactions/my";
            var queryParams = new List<string>();
            if (from.HasValue) queryParams.Add($"from={from.Value:yyyy-MM-dd}");
            if (to.HasValue) queryParams.Add($"to={to.Value:yyyy-MM-dd}");
            if (queryParams.Any()) url += "?" + string.Join("&", queryParams);

            var response = await _apiClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<TransactionsApiResponse>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var transactions = apiResponse?.Transactions ?? new List<TransactionViewModel>();

                ViewBag.UserName = HttpContext.Session.GetString("UserName");
                ViewBag.FromDate = from;
                ViewBag.ToDate = to;
                ViewBag.TotalCount = apiResponse?.Total ?? transactions.Count;
                ViewBag.CurrentUserId = EnsureCurrentUserId();

                return View(transactions);
            }

            var errorMessage = await response.GetErrorMessageAsync();
            ViewBag.ErrorMessage = errorMessage;
            return View(new List<TransactionViewModel>());
        }
        catch (Exception ex)
        {
            ViewBag.ErrorMessage = $"Failed to load transaction history: {ex.Message}";
            return View(new List<TransactionViewModel>());
        }
    }

    /// Скачать отчёт по транзакциям в текстовом формате (вместо PDF).
    /// 
    /// ПРИМЕЧАНИЕ: API возвращает текстовый файл (.txt), а не реальный PDF.
    /// Это упрощённая версия для учебного проекта.
    [HttpGet]
    public async Task<IActionResult> DownloadPdf(DateTime? from = null, DateTime? to = null)
    {
        var token = HttpContext.Session.GetString("JwtToken");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            var url = "/api/reports/transactions/pdf";
            var query = new List<string>();
            if (from.HasValue) query.Add($"from={from.Value:yyyy-MM-dd}");
            if (to.HasValue) query.Add($"to={to.Value:yyyy-MM-dd}");
            if (query.Any()) url += "?" + string.Join("&", query);

            var response = await _apiClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.GetErrorMessageAsync();
                TempData["ErrorMessage"] = err;
                return RedirectToAction(nameof(Index), new { from, to });
            }

            var bytes = await response.Content.ReadAsByteArrayAsync();
            
            // Возвращаем как текстовый файл (text/plain) с расширением .txt
            return File(bytes, "text/plain; charset=utf-8", $"transactions_report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt");
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to download report: {ex.Message}";
            return RedirectToAction(nameof(Index), new { from, to });
        }
    }

    /// Скачать отчёт по транзакциям в текстовом формате (вместо Word).
    /// 
    /// ПРИМЕЧАНИЕ: API возвращает текстовый файл (.txt), а не реальный DOCX.
    /// Это упрощённая версия для учебного проекта.
    [HttpGet]
    public async Task<IActionResult> DownloadWord(DateTime? from = null, DateTime? to = null)
    {
        var token = HttpContext.Session.GetString("JwtToken");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            var url = "/api/reports/transactions/word";
            var query = new List<string>();
            if (from.HasValue) query.Add($"from={from.Value:yyyy-MM-dd}");
            if (to.HasValue) query.Add($"to={to.Value:yyyy-MM-dd}");
            if (query.Any()) url += "?" + string.Join("&", query);

            var response = await _apiClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.GetErrorMessageAsync();
                TempData["ErrorMessage"] = err;
                return RedirectToAction(nameof(Index), new { from, to });
            }

            var bytes = await response.Content.ReadAsByteArrayAsync();
            
            // Возвращаем как текстовый файл (text/plain) с расширением .txt
            return File(bytes, "text/plain; charset=utf-8", $"transactions_report_table_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt");
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to download report: {ex.Message}";
            return RedirectToAction(nameof(Index), new { from, to });
        }
    }

    private string? EnsureCurrentUserId()
    {
        var userId = HttpContext.Session.GetString("UserId");
        if (!string.IsNullOrEmpty(userId))
        {
            return userId;
        }

        var jwtToken = HttpContext.Session.GetString("JwtToken");
        if (string.IsNullOrEmpty(jwtToken))
        {
            return null;
        }

        var extracted = ExtractUserIdFromJwt(jwtToken);
        if (!string.IsNullOrEmpty(extracted))
        {
            HttpContext.Session.SetString("UserId", extracted);
        }

        return extracted;
    }

    private static string? ExtractUserIdFromJwt(string? jwtToken)
    {
        if (string.IsNullOrWhiteSpace(jwtToken))
        {
            return null;
        }

        try
        {
            var parts = jwtToken.Split('.');
            if (parts.Length < 2)
            {
                return null;
            }

            var payload = DecodeBase64(parts[1]);
            if (payload == null)
            {
                return null;
            }

            using var doc = JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty("sub", out var subProp) && subProp.ValueKind == JsonValueKind.String)
            {
                return subProp.GetString();
            }

            if (doc.RootElement.TryGetProperty("nameid", out var nameIdProp) && nameIdProp.ValueKind == JsonValueKind.String)
            {
                return nameIdProp.GetString();
            }
        }
        catch
        {
            // ignored
        }

        return null;
    }

    private static string? DecodeBase64(string segment)
    {
        try
        {
            var base64 = segment.Replace('-', '+').Replace('_', '/');
            switch (base64.Length % 4)
            {
                case 2:
                    base64 += "==";
                    break;
                case 3:
                    base64 += "=";
                    break;
                case 0:
                    break;
                default:
                    return null;
            }

            var bytes = Convert.FromBase64String(base64);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return null;
        }
    }
}