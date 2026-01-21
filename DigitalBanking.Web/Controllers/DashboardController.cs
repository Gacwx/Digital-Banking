using System.Text;
using DigitalBanking.Web.Models;
using DigitalBanking.Web.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DigitalBanking.Web.Controllers;

/// Контроллер для управления дашбордом пользователя:
/// - Просмотр транзакций
/// - Перевод денег
/// - История транзакций
public class DashboardController : Controller
{
    private readonly IApiClient _apiClient;

    public DashboardController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// GET: /Dashboard/Index
    /// Главная страница дашборда с формой перевода и списком транзакций
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Проверка авторизации
        var token = HttpContext.Session.GetString("JwtToken");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            // Получение списка транзакций от API
            var response = await _apiClient.GetAsync("/api/transactions/my");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<TransactionsApiResponse>(content, 
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var transactions = apiResponse?.Transactions ?? new List<TransactionViewModel>();

                // Передача данных в View
                ViewBag.UserName = HttpContext.Session.GetString("UserName");
                ViewBag.UserEmail = HttpContext.Session.GetString("UserEmail");
                ViewBag.CurrentUserId = EnsureCurrentUserId();
                
                // Ensure Transfer model uses new ReceiverEmail field
                ViewBag.TransferModel = new TransferViewModel { ReceiverEmail = string.Empty };

                return View(transactions);
            }

            // Если API вернул ошибку
            var errorMessage = await response.GetErrorMessageAsync();
            ViewBag.ErrorMessage = errorMessage;
            return View(new List<TransactionViewModel>());
        }
        catch (Exception ex)
        {
            ViewBag.ErrorMessage = $"Failed to load transactions: {ex.Message}";
            return View(new List<TransactionViewModel>());
        }
    }

    /// GET: /Dashboard/History
    /// Полная история транзакций пользователя с фильтрацией
    [HttpGet]
    public async Task<IActionResult> History(DateTime? from = null, DateTime? to = null)
    {
        // Проверка авторизации
        var token = HttpContext.Session.GetString("JwtToken");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            // Формирование URL с параметрами фильтрации
            var url = "/api/transactions/my";
            var queryParams = new List<string>();
            
            if (from.HasValue)
                queryParams.Add($"from={from.Value:yyyy-MM-dd}");
            if (to.HasValue)
                queryParams.Add($"to={to.Value:yyyy-MM-dd}");
            
            if (queryParams.Any())
                url += "?" + string.Join("&", queryParams);

            // Получение списка транзакций от API
            var response = await _apiClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<TransactionsApiResponse>(content, 
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var transactions = apiResponse?.Transactions ?? new List<TransactionViewModel>();

                // Передача данных в View
                ViewBag.UserName = HttpContext.Session.GetString("UserName");
                ViewBag.FromDate = from;
                ViewBag.ToDate = to;
                ViewBag.TotalCount = apiResponse?.Total ?? transactions.Count;
                ViewBag.CurrentUserId = EnsureCurrentUserId();
                
                return View(transactions);
            }

            // Если API вернул ошибку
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

    /// POST: /Dashboard/Transfer
    /// Обработка перевода денег другому пользователю
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(TransferViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please fill in all required fields correctly.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            // Resolve recipient by email via API
            var lookupResponse = await _apiClient.GetAsync($"/api/users/by-email?email={System.Net.WebUtility.UrlEncode(model.ReceiverEmail)}");
            if (lookupResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                TempData["ErrorMessage"] = "Пользователь с таким Email не найден.";
                return RedirectToAction(nameof(Index));
            }

            if (!lookupResponse.IsSuccessStatusCode)
            {
                var err = await lookupResponse.GetErrorMessageAsync();
                TempData["ErrorMessage"] = "Lookup failed: " + err;
                return RedirectToAction(nameof(Index));
            }

            var lookupContent = await lookupResponse.Content.ReadAsStringAsync();
            var userLookup = JsonSerializer.Deserialize<UserLookupDto>(lookupContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (userLookup == null)
            {
                TempData["ErrorMessage"] = "Failed to parse user lookup result.";
                return RedirectToAction(nameof(Index));
            }

            var transferRequest = new
            {
                toUserId = userLookup.Id,
                amount = model.Amount,
                description = model.Description
            };

            var response = await _apiClient.PostAsync("/api/transactions/transfer", transferRequest);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = $"Transfer of {model.Amount:C} completed successfully!";
                return RedirectToAction(nameof(Index));
            }

            // Обработка ошибки от API
            var errorMessage = await response.GetErrorMessageAsync();
            TempData["ErrorMessage"] = errorMessage;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Transfer failed: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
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

/// Модель ответа от API со списком транзакций
public class TransactionsApiResponse
{
    public int Total { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public List<TransactionViewModel> Transactions { get; set; } = new();
}
