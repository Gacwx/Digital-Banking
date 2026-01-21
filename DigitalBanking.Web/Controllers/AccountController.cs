using System.Text;
using System.Text.Json;
using DigitalBanking.Web.Models;
using DigitalBanking.Web.Models.Account;
using DigitalBanking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigitalBanking.Web.Controllers;

public class AccountController : Controller
{
    private readonly IApiClient _apiClient;

    public AccountController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    #region Register

    /// GET: /Account/Register
    /// Отображает форму регистрации
    [HttpGet]
    public IActionResult Register()
    {
        // Если пользователь уже авторизован, перенаправляем на Dashboard
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View();
    }

    /// POST: /Account/Register
    /// Обрабатывает регистрацию нового пользователя через API
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Отправка запроса на регистрацию к API
            var response = await _apiClient.PostAsync("/api/auth/register", new
            {
                userName = model.UserName,
                email = model.Email,
                password = model.Password,
                firstName = model.FirstName,
                lastName = model.LastName
            });

            if (response.IsSuccessStatusCode)
            {
                // Успешная регистрация
                TempData["SuccessMessage"] = "Registration successful! Please login.";
                return RedirectToAction(nameof(Login));
            }

            // Обработка ошибки от API
            var errorMessage = await response.GetErrorMessageAsync();
            ModelState.AddModelError(string.Empty, errorMessage);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Registration failed: {ex.Message}");
        }

        return View(model);
    }

    #endregion

    #region Login

    /// GET: /Account/Login
    /// Отображает форму входа
    [HttpGet]
    public IActionResult Login()
    {
        // Если пользователь уже авторизован, перенаправляем на Dashboard
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View();
    }

    /// POST: /Account/Login
    /// Обрабатывает вход пользователя через API
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Отправка запроса на вход к API
            var response = await _apiClient.PostAsync("/api/auth/login", new
            {
                userNameOrEmail = model.UserNameOrEmail,
                password = model.Password
            });

            if (response.IsSuccessStatusCode)
            {
                // Десериализация ответа
                var result = await response.ReadAsAsync<AuthResponse>();

                if (result != null)
                {
                    // Сохранение JWT токена в cookie
                    var cookieOptions = new CookieOptions
                    {
                        HttpOnly = true, // Защита от XSS атак
                        Secure = true,   // Только HTTPS
                        SameSite = SameSiteMode.Strict,
                        Expires = model.RememberMe 
                            ? DateTimeOffset.UtcNow.AddDays(30) 
                            : DateTimeOffset.UtcNow.AddHours(1)
                    };

                    Response.Cookies.Append("AuthToken", result.Token, cookieOptions);
                    
                    // Создаем дополнительную cookie для JavaScript (без HttpOnly)
                    var jsCookieOptions = new CookieOptions
                    {
                        HttpOnly = false, // JavaScript может читать
                        Secure = true,
                        SameSite = SameSiteMode.Strict,
                        Expires = model.RememberMe 
                            ? DateTimeOffset.UtcNow.AddDays(30) 
                            : DateTimeOffset.UtcNow.AddHours(1)
                    };
                    
                    Response.Cookies.Append("JwtToken", result.Token, jsCookieOptions);

                    // Дополнительно сохраняем в сессии для отображения в UI
                    HttpContext.Session.SetString("JwtToken", result.Token);
                    HttpContext.Session.SetString("UserName", result.UserName);
                    HttpContext.Session.SetString("UserEmail", result.Email);
                    HttpContext.Session.SetString("UserRole", result.Role);

                    var userId = TryGetUserIdFromToken(result.Token);
                    if (!string.IsNullOrEmpty(userId))
                    {
                        HttpContext.Session.SetString("UserId", userId);
                    }

                    TempData["SuccessMessage"] = $"Welcome back, {result.UserName}!";
                    return RedirectToAction("Index", "Dashboard");
                }
            }

            // Обработка ошибки от API
            var errorMessage = await response.GetErrorMessageAsync();
            ModelState.AddModelError(string.Empty, errorMessage);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Login failed: {ex.Message}");
        }

        return View(model);
    }

    #endregion

    #region Logout

    /// POST: /Account/Logout
    /// Выход пользователя из системы
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        // Удаление JWT токена из cookie
        Response.Cookies.Delete("AuthToken");
        Response.Cookies.Delete("JwtToken");

        // Очистка сессии
        HttpContext.Session.Clear();

        TempData["InfoMessage"] = "You have been logged out successfully.";
        return RedirectToAction(nameof(Login));
    }

    #endregion

    #region Profile

    /// GET: /Account/Profile
    /// Отображает профиль пользователя с балансом и возможностью редактирования
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        // Проверка авторизации
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return RedirectToAction(nameof(Login));
        }

        try
        {
            // Запрос профиля от API
            var response = await _apiClient.GetAsync("/api/account/me");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var profile = System.Text.Json.JsonSerializer.Deserialize<ProfileViewModel>(content,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (profile != null)
                {
                    return View(profile);
                }
            }

            // Обработка ошибки от API
            var errorMessage = await response.GetErrorMessageAsync();
            TempData["ErrorMessage"] = errorMessage;
            return RedirectToAction("Index", "Dashboard");
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to load profile: {ex.Message}";
            return RedirectToAction("Index", "Dashboard");
        }
    }

    /// POST: /Account/Profile
    /// Обновляет данные профиля пользователя
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(UpdateProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            // Загружаем текущий профиль для отображения
            var currentProfile = await GetCurrentProfileAsync();
            if (currentProfile != null)
            {
                // Копируем обновлённые данные в ProfileViewModel для отображения
                currentProfile.FirstName = model.FirstName;
                currentProfile.LastName = model.LastName;
                currentProfile.MiddleName = model.MiddleName;
                currentProfile.Address = model.Address;
                currentProfile.Age = model.Age;
                currentProfile.Email = model.Email;
                return View(currentProfile);
            }
            
            return View();
        }

        try
        {
            // Отправка запроса на обновление профиля
            var response = await _apiClient.PutAsync("/api/account/profile", new
            {
                firstName = model.FirstName,
                lastName = model.LastName,
                middleName = model.MiddleName,
                address = model.Address,
                age = model.Age,
                email = model.Email
            });

            if (response.IsSuccessStatusCode)
            {
                // Обновляем Email в сессии, если он изменился
                HttpContext.Session.SetString("UserEmail", model.Email);

                TempData["SuccessMessage"] = "Profile updated successfully!";
                
                // Перезагружаем профиль для отображения обновлённых данных
                return RedirectToAction(nameof(Profile));
            }

            // Обработка ошибки от API
            var errorMessage = await response.GetErrorMessageAsync();
            ModelState.AddModelError(string.Empty, errorMessage);

            // Загружаем текущий профиль для отображения
            var profile = await GetCurrentProfileAsync();
            if (profile != null)
            {
                return View(profile);
            }
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Failed to update profile: {ex.Message}");
        }

        return View();
    }

    /// Вспомогательный метод для получения текущего профиля
    private async Task<ProfileViewModel?> GetCurrentProfileAsync()
    {
        try
        {
            var response = await _apiClient.GetAsync("/api/account/me");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return System.Text.Json.JsonSerializer.Deserialize<ProfileViewModel>(content,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
        }
        catch
        {
            // Игнорируем ошибки
        }

        return null;
    }

    #endregion

    #region Avatar Upload

    /// POST: /Account/UploadAvatar
    /// Uploads avatar file to backend API and redirects to Profile
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAvatar(IFormFile avatar)
    {
        if (avatar == null || avatar.Length == 0)
        {
            TempData["ErrorMessage"] = "No file uploaded.";
            return RedirectToAction(nameof(Profile));
        }

        try
        {
            using var content = new MultipartFormDataContent();
            using var fileContent = new StreamContent(avatar.OpenReadStream());
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(avatar.ContentType ?? "application/octet-stream");

            // Backend expects field name "file"
            content.Add(fileContent, "file", avatar.FileName);

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/account/avatar")
            {
                Content = content
            };

            var response = await _apiClient.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                var respContent = await response.Content.ReadAsStringAsync();
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(respContent);
                    if (doc.RootElement.TryGetProperty("avatarUrl", out var avatarUrlEl))
                    {
                        var avatarUrl = avatarUrlEl.GetString();
                        if (!string.IsNullOrEmpty(avatarUrl))
                        {
                            TempData["SuccessMessage"] = "Avatar updated.";
                            TempData["AvatarUrl"] = avatarUrl;
                            return RedirectToAction(nameof(Profile));
                        }
                    }
                }
                catch
                {
                    // ignore parse errors
                }

                TempData["SuccessMessage"] = "Avatar uploaded successfully.";
                return RedirectToAction(nameof(Profile));
            }

            var errorMessage = await response.GetErrorMessageAsync();
            TempData["ErrorMessage"] = errorMessage ?? "Failed to upload avatar.";
            return RedirectToAction(nameof(Profile));
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Upload failed: {ex.Message}";
            return RedirectToAction(nameof(Profile));
        }
    }

    #endregion

    #region Deposit

    /// GET: /Account/Deposit
    /// Displays the standalone deposit page
    [HttpGet]
    public IActionResult Deposit()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new DepositViewModel());
    }

    /// POST: /Account/Deposit
    /// Пополнение баланса пользователя через API
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deposit(DepositViewModel model)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
        {
            return RedirectToAction(nameof(Login));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Формирование запроса
            var depositRequest = new
            {
                amount = model.Amount,
                cardNumber = model.CardNumber
            };

            // Отправка запроса на API
            var response = await _apiClient.PostAsync("/api/transactions/deposit", depositRequest);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = $"Balance successfully topped up by ${model.Amount:F2}";
                return RedirectToAction(nameof(Deposit));
            }

            // Обработка ошибки от API
            var errorMessage = await response.GetErrorMessageAsync();
            ModelState.AddModelError(string.Empty, $"Deposit error: {errorMessage}");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Deposit failed: {ex.Message}");
        }

        return View(model);
    }

    #endregion

    private static string? TryGetUserIdFromToken(string? jwtToken)
    {
        if (string.IsNullOrEmpty(jwtToken))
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

/// Модель ответа от API для логина
public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
