using System.Text;
using System.Text.Json;

namespace DigitalBanking.Web.Services;

///  лиент дл€ взаимодействи€ с backend API DigitalBanking.Api
/// JWT токен автоматически добавл€етс€ через AuthTokenHandler
public class ApiClient : IApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ApiClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// —оздание HttpClient
    /// “окен будет автоматически добавлен через AuthTokenHandler
    private HttpClient CreateClient()
    {
        return _httpClientFactory.CreateClient("DigitalBankingApi");
    }

    /// ќтправка HTTP запроса к API
    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        var client = CreateClient();
        return await client.SendAsync(request);
    }

    /// GET запрос к API
    public async Task<HttpResponseMessage> GetAsync(string endpoint)
    {
        var client = CreateClient();
        return await client.GetAsync(endpoint);
    }

    /// POST запрос к API с JSON телом
    public async Task<HttpResponseMessage> PostAsync(string endpoint, object? data = null)
    {
        var client = CreateClient();
        
        if (data == null)
        {
            return await client.PostAsync(endpoint, null);
        }
        
        var json = JsonSerializer.Serialize(data);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        return await client.PostAsync(endpoint, content);
    }

    /// PUT запрос к API с JSON телом
    public async Task<HttpResponseMessage> PutAsync(string endpoint, object? data = null)
    {
        var client = CreateClient();
        
        if (data == null)
        {
            return await client.PutAsync(endpoint, null);
        }
        
        var json = JsonSerializer.Serialize(data);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        return await client.PutAsync(endpoint, content);
    }

    /// DELETE запрос к API
    public async Task<HttpResponseMessage> DeleteAsync(string endpoint)
    {
        var client = CreateClient();
        return await client.DeleteAsync(endpoint);
    }
}
