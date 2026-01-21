using System.Net.Http.Headers;

namespace DigitalBanking.Web.Services;

/// HTTP Message Handler для автоматического добавления JWT токена из cookie к каждому запросу
public class AuthTokenHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthTokenHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, 
        CancellationToken cancellationToken)
    {
        // Получение токена из cookie
        var httpContext = _httpContextAccessor.HttpContext;
        var token = httpContext?.Request.Cookies["AuthToken"];

        // Если токен не найден в cookie, пробуем получить из сессии
        if (string.IsNullOrEmpty(token))
        {
            token = httpContext?.Session.GetString("JwtToken");
        }

        // Добавление токена в заголовок Authorization
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        // Вызов следующего обработчика в цепочке
        return await base.SendAsync(request, cancellationToken);
    }
}
