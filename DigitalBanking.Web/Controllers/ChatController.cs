using DigitalBanking.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DigitalBanking.Web.Controllers;

[Route("[controller]/[action]")]
public class ChatController : Controller
{
    private readonly IApiClient _apiClient;

    public ChatController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public IActionResult Index(bool support = false)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return RedirectToAction("Login", "Account");
        }

        ViewBag.Support = support;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage(string toUserId, string message)
    {
        if (string.IsNullOrWhiteSpace(toUserId) || string.IsNullOrWhiteSpace(message))
        {
            return BadRequest(new { message = "Recipient and message are required" });
        }

        var payload = new
        {
            toUserId,
            message
        };

        var response = await _apiClient.PostAsync("/api/transactions/chat/send", payload);

        if (response.IsSuccessStatusCode)
        {
            return Ok();
        }

        var error = await response.Content.ReadAsStringAsync();
        return StatusCode((int)response.StatusCode, error);
    }

    [HttpGet]
    public async Task<IActionResult> GetMessages(string withUserId)
    {
        if (string.IsNullOrWhiteSpace(withUserId))
        {
            return BadRequest(new { message = "withUserId is required" });
        }

        var response = await _apiClient.GetAsync($"/api/transactions/chat/messages?withUserId={withUserId}");

        if (response.IsSuccessStatusCode)
        {
            var messages = await response.Content.ReadAsStringAsync();
            return Content(messages, "application/json");
        }

        var error = await response.Content.ReadAsStringAsync();
        return StatusCode((int)response.StatusCode, error);
    }
}
