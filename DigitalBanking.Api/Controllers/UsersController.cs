using DigitalBanking.Domain.Entities;
using DigitalBanking.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigitalBanking.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IGenericRepository<User> _usersRepository;

    public UsersController(IGenericRepository<User> usersRepository)
    {
        _usersRepository = usersRepository;
    }

    /// Поиск пользователя по email (для чата)
    [HttpGet("by-email")]
    public async Task<IActionResult> GetByEmail([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email is required" });
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();

        var user = await _usersRepository.Query()
            .Where(u => u.Email.ToLower() == normalizedEmail)
            .FirstOrDefaultAsync();

        if (user == null)
        {
            return NotFound(new { message = "User with this email not found" });
        }

        var dto = new
        {
            id = user.Id,
            userName = user.UserName,
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            avatarUrl = user.AvatarUrl
        };

        return Ok(dto);
    }
}
