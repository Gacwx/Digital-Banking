using System.Security.Claims;
using DigitalBanking.Api.Models.Account;
using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Api.Controllers;

/// API контроллер для управления аккаунтом и профилем пользователя
/// 
/// Функционал:
/// - Просмотр профиля и баланса (GET /api/account/me)
/// - Обновление личных данных профиля (PUT /api/account/profile)
/// 
/// Примечание: Баланс изменяется только через транзакции, напрямую изменить нельзя
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly IGenericRepository<User> _usersRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AccountController(
        IGenericRepository<User> usersRepository,
        IUnitOfWork unitOfWork)
    {
        _usersRepository = usersRepository;
        _unitOfWork = unitOfWork;
    }

    /// Получить профиль текущего авторизованного пользователя


    /// Используется для:
    /// - Отображения профиля в личном кабинете
    /// - Показа баланса на Dashboard
    /// - Проверки данных пользователя

    [HttpGet("me")]
    [ProducesResponseType(typeof(AccountProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountProfileDto>> GetMyProfile()
    {
        // Получение ID пользователя из JWT токена
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid token: User ID not found" });
        }

        // Поиск пользователя в базе данных
        var user = await _usersRepository.Query()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        // Маппинг User -> AccountProfileDto
        var profileDto = new AccountProfileDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            MiddleName = user.MiddleName,
            Address = user.Address,
            Age = user.Age,
            Balance = user.Balance,
            AvatarUrl = user.AvatarUrl,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };

        return Ok(profileDto);
    }


    /// Важно:
    /// - Баланс (Balance) нельзя изменить через этот эндпоинт
    /// - Баланс изменяется только через транзакции (переводы, пополнения)
    /// - UserName (логин) также нельзя изменить
    /// Используется для:
    /// - Обновления личных данных в профиле
    /// - Изменения контактной информации

    [HttpPut("profile")]
    [ProducesResponseType(typeof(AccountProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountProfileDto>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // Получение ID пользователя из JWT токена
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid token: User ID not found" });
        }

        // Поиск пользователя в базе данных
        var user = await _usersRepository.Query()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        // Проверка: существует ли другой пользователь с таким же Email
        var existingWithEmail = await _usersRepository.Query()
    .Where(u => u.Email == request.Email && u.Id != userId)
    .FirstOrDefaultAsync();

        if (existingWithEmail != null)
        {
            return BadRequest(new { message = "Email is already taken by another user" });
        }

        // Обновление полей профиля
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.MiddleName = request.MiddleName;
        user.Address = request.Address;
        user.Age = request.Age;
        user.Email = request.Email;

        // Примечание: Balance НЕ обновляется здесь
        // Баланс изменяется только через транзакции

        // Сохранение изменений
        await _unitOfWork.SaveChangesAsync();

        // Возврат обновлённого профиля
        var updatedProfileDto = new AccountProfileDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            MiddleName = user.MiddleName,
            Address = user.Address,
            Age = user.Age,
            Balance = user.Balance,
            AvatarUrl = user.AvatarUrl,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };

        return Ok(updatedProfileDto);
    }

    /// Получить текущий баланс пользователя

    /// Быстрый способ получить только баланс без полного профиля
    /// 
    /// Используется для:
    /// - Отображения баланса на Dashboard
    /// - Проверки доступности средств перед переводом
    [HttpGet("balance")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<object>> GetBalance()
    {
        // Получение ID пользователя из JWT токена
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid token: User ID not found" });
        }

        // Поиск пользователя
        var user = await _usersRepository.Query()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        return Ok(new
        {
            balance = user.Balance,
            currency = "USD"
        });
    }

    /// Загрузить аватар (фото профиля) пользователя
    /// Требования:
    /// - Формат: multipart/form-data
    /// - Поле: file (IFormFile)
    /// - Допустимые типы: image/jpeg, image/png, image/gif, image/webp
    /// - Максимальный размер: определяется настройками сервера
    /// 
    /// Процесс:
    /// 1. Проверка валидности файла
    /// 2. Сохранение в папку wwwroot/avatars/
    /// 3. Обновление User.AvatarUrl
    /// 4. Удаление старого аватара (если был)
    /// 
    /// Используется для:
    /// - Загрузки фото профиля из личного кабинета
    /// - Персонализации аккаунта
    [HttpPost("avatar")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(AvatarUploadResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5242880)] // 5 MB
    public async Task<ActionResult<AvatarUploadResult>> UploadAvatar(IFormFile file)
    {
        // Валидация файла
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded or file is empty" });
        }

        // Проверка типа контента (только изображения)
        var allowedContentTypes = new[]
        {
            "image/jpeg",
            "image/jpg",
            "image/png",
            "image/gif",
            "image/webp"
        };

        if (!allowedContentTypes.Contains(file.ContentType.ToLower()))
        {
            return BadRequest(new
            {
                message = "Invalid file type. Only JPEG, PNG, GIF, and WebP images are allowed",
                receivedType = file.ContentType
            });
        }

        // Проверка размера файла (макс. 5 МБ)
        const long maxFileSize = 5 * 1024 * 1024; // 5 MB
        if (file.Length > maxFileSize)
        {
            return BadRequest(new
            {
                message = $"File size exceeds maximum allowed size of {maxFileSize / 1024 / 1024} MB",
                fileSize = file.Length
            });
        }

        // Получение ID пользователя из JWT токена
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid token: User ID not found" });
        }

        // Поиск пользователя
        var user = await _usersRepository.Query()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        try
        {
            // Получение пути к wwwroot
            var webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            // Создание папки avatars, если не существует
            var avatarsFolder = Path.Combine(webRootPath, "avatars");
            if (!Directory.Exists(avatarsFolder))
            {
                Directory.CreateDirectory(avatarsFolder);
            }

            // Генерация имени файла: userId + расширение
            var fileExtension = Path.GetExtension(file.FileName).ToLower();
            var fileName = $"{userId}{fileExtension}";
            var filePath = Path.Combine(avatarsFolder, fileName);

            // Удаление старого аватара, если существует
            if (!string.IsNullOrEmpty(user.AvatarUrl))
            {
                var oldFileName = Path.GetFileName(user.AvatarUrl);
                var oldFilePath = Path.Combine(avatarsFolder, oldFileName);
                
                if (System.IO.File.Exists(oldFilePath))
                {
                    try
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                    catch
                    {
                        // Игнорируем ошибки при удалении старого файла
                    }
                }
            }

            // Сохранение нового файла
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Обновление AvatarUrl в базе данных
            user.AvatarUrl = $"/avatars/{fileName}";
            user.UpdatedAt = DateTime.UtcNow;

            _usersRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            // Возврат результата
            var result = new AvatarUploadResult
            {
                AvatarUrl = user.AvatarUrl,
                FileName = fileName,
                FileSize = file.Length,
                ContentType = file.ContentType,
                UploadedAt = DateTime.UtcNow
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Failed to upload avatar",
                error = ex.Message
            });
        }
    }

    /// Удаляет текущий аватар пользователя и устанавливает AvatarUrl в null
    /// 
    /// Используется для:
    /// - Удаления фото профиля
    /// - Сброса к аватару по умолчанию
    /// - Сброса к аватару по умолчанию
    [HttpDelete("avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAvatar()
    {
        // Получение ID пользователя из JWT токена
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid token: User ID not found" });
        }

        // Поиск пользователя
        var user = await _usersRepository.Query()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        if (string.IsNullOrEmpty(user.AvatarUrl))
        {
            return NotFound(new { message = "Avatar not found" });
        }

        try
        {
            // Удаление файла с диска
            var webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var fileName = Path.GetFileName(user.AvatarUrl);
            var filePath = Path.Combine(webRootPath, "avatars", fileName);

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }

            // Обновление базы данных
            user.AvatarUrl = null;
            user.UpdatedAt = DateTime.UtcNow;

            _usersRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return Ok(new { message = "Avatar deleted successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Failed to delete avatar",
                error = ex.Message
            });
        }
    }
}
