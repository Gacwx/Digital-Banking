namespace DigitalBanking.Web.Models.Account;

public class ProfileViewModel
{
    public Guid Id { get; set; }
    
    public string UserName { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string FirstName { get; set; } = string.Empty;
    
    public string LastName { get; set; } = string.Empty;
    
    public string? MiddleName { get; set; }
    
    public string? Address { get; set; }
    
    public int? Age { get; set; }
    
    public decimal Balance { get; set; }
    
    public string? AvatarUrl { get; set; }
    
    public string Role { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; }

    public string FullName => $"{FirstName} {MiddleName} {LastName}".Replace("  ", " ").Trim();

    public string FormattedBalance => $"${Balance:N2}";
}
