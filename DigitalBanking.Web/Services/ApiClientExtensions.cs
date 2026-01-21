using System.Text.Json;

namespace DigitalBanking.Web.Services;


/// Вспомогательные методы для работы с API ответами
public static class ApiClientExtensions
{
    /// Десериализация JSON ответа
    public static async Task<T?> ReadAsAsync<T>(this HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        
        if (string.IsNullOrWhiteSpace(json))
            return default;
        
        return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }

    /// Получение сообщения об ошибке из ответа API
    public static async Task<string> GetErrorMessageAsync(this HttpResponseMessage response)
    {
        try
        {
            var json = await response.Content.ReadAsStringAsync();
            var errorObj = JsonSerializer.Deserialize<ErrorResponse>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            
            return errorObj?.Message ?? $"API Error: {response.StatusCode}";
        }
        catch
        {
            return $"API Error: {response.StatusCode}";
        }
    }
}

/// Модель для ошибок API
public class ErrorResponse
{
    public string? Message { get; set; }
    public string? Details { get; set; }
}
