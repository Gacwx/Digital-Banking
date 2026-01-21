namespace DigitalBanking.Web.Services;

/// Интерфейс для взаимодействия с backend API DigitalBanking.Api
public interface IApiClient
{
    /// Отправка HTTP запроса к API с автоматическим добавлением JWT токена
    /// HTTP запрос<
    /// returns HTTP ответ от API
    Task<HttpResponseMessage> SendAsync(HttpRequestMessage request);

    /// GET запрос к API
    Task<HttpResponseMessage> GetAsync(string endpoint);

    /// POST запрос к API с JSON телом
    Task<HttpResponseMessage> PostAsync(string endpoint, object? data = null);

    /// PUT запрос к API с JSON телом
    Task<HttpResponseMessage> PutAsync(string endpoint, object? data = null);

    /// DELETE запрос к API
    Task<HttpResponseMessage> DeleteAsync(string endpoint);
}
