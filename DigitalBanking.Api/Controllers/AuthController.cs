using DigitalBanking.Api.DTOs;
using DigitalBanking.Api.Services;
using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IGenericRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly PasswordHasher<User> _passwordHasher;

    public AuthController(
        IGenericRepository<User> userRepository,
        IUnitOfWork unitOfWork,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _passwordHasher = new PasswordHasher<User>();
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        // Проверка на существующий Email
        var existingUserByEmail = await _userRepository.Query()
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (existingUserByEmail != null)
        {
            return BadRequest(new { Message = "Email already in use" });
        }

        // Проверка на существующий UserName
        var existingUserByUserName = await _userRepository.Query()
            .FirstOrDefaultAsync(u => u.UserName == request.UserName);

        if (existingUserByUserName != null)
        {
            return BadRequest(new { Message = "Username already in use" });
        }

        // Создание нового пользователя
        var newUser = new User
        {
            Id = Guid.NewGuid(),
            UserName = request.UserName,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Balance = 0m,
            CreatedAt = DateTime.UtcNow,
            IsBlocked = false,
            Role = "User"
        };

        // Хэширование пароля
        newUser.PasswordHash = _passwordHasher.HashPassword(newUser, request.Password);

        // Сохранение в базу данных
        await _userRepository.AddAsync(newUser);
        await _unitOfWork.SaveChangesAsync();

        return CreatedAtAction(
            nameof(Register),
            new { id = newUser.Id },
            new
            {
                Message = "User successfully registered",
                UserId = newUser.Id,
                UserName = newUser.UserName,
                Email = newUser.Email
            });
    }

    /// Вход в систему (логин)
    /// Данные для входа
    /// returns JWT токен и информация о пользователе
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        // Поиск пользователя по Email или UserName
        var user = await _userRepository.Query()
            .FirstOrDefaultAsync(u => u.Email == request.UserNameOrEmail || u.UserName == request.UserNameOrEmail);

        if (user == null)
        {
            return Unauthorized(new { Message = "Invalid credentials" });
        }

        // Проверка блокировки пользователя
        if (user.IsBlocked)
        {
            return Unauthorized(new { Message = "User is blocked" });
        }

        // Проверка пароля
        var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (passwordVerificationResult == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { Message = "Invalid credentials" });
        }

        // Генерация JWT токена
        var token = _tokenService.GenerateAccessToken(user);

        // Возврат ответа
        var response = new AuthResponseDto(
            Token: token,
            UserName: user.UserName,
            Email: user.Email,
            Role: user.Role
        );

        return Ok(response);
    }
}

