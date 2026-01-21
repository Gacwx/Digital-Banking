using System.ComponentModel.DataAnnotations;

namespace DigitalBanking.Web.Models;

/// ViewModel для пополнения баланса (депозит).
public class DepositViewModel
{
    /// Сумма пополнения
    [Required(ErrorMessage = "Amount is required")]
    [Range(0.01, 100000, ErrorMessage = "Amount must be between 0.01 and 100,000")]
    [Display(Name = "Amount")]
    public decimal Amount { get; set; }

    /// Последние 4 цифры карты (опционально, для отображения в UI)
    [StringLength(4, ErrorMessage = "Card number should be 4 digits")]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Card number must be exactly 4 digits")]
    [Display(Name = "Last 4 digits of card")]
    public string? CardNumber { get; set; }
}
