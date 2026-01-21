using DigitalBanking.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DigitalBanking.Web.Controllers;

/// Proxy controller дл€ перенаправлени€ клиентских JavaScript запросов к backend API
[Route("api")]
[ApiController]
public class ApiProxyController : ControllerBase
{
    private readonly IApiClient _apiClient;

    public ApiProxyController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// GET: /api/account/balance
    /// Proxy дл€ получени€ баланса пользовател€
    [HttpGet("account/balance")]
    public async Task<IActionResult> GetBalance()
    {
        // ѕроверка авторизации через сессию
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return Unauthorized(new { message = "Not authenticated" });
        }

        try
        {
            // ѕеренаправл€ем запрос к API через ApiClient
            // ApiClient автоматически добавит токен через AuthTokenHandler
            var response = await _apiClient.GetAsync("/api/account/balance");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return Content(content, "application/json");
            }

            // ¬озвращаем ошибку от API
            var errorContent = await response.Content.ReadAsStringAsync();
            return StatusCode((int)response.StatusCode, errorContent);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to load balance", error = ex.Message });
        }
    }

    /// GET: /api/users/by-email
    /// Proxy дл€ поиска пользовател€ по email
    [HttpGet("users/by-email")]
    public async Task<IActionResult> GetUserByEmail([FromQuery] string email)
    {
        // ѕроверка авторизации через сессию
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return Unauthorized(new { message = "Not authenticated" });
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email is required" });
        }

        try
        {
            // ѕеренаправл€ем запрос к API через ApiClient
            var response = await _apiClient.GetAsync($"/api/users/by-email?email={Uri.EscapeDataString(email)}");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return Content(content, "application/json");
            }

            // ¬озвращаем ошибку от API
            var errorContent = await response.Content.ReadAsStringAsync();
            return StatusCode((int)response.StatusCode, errorContent);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to find user", error = ex.Message });
        }
    }
}
