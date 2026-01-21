using System.ComponentModel.DataAnnotations;

namespace DigitalBanking.Web.Models;

/// ћодель дл€ перевода денег другому пользователю
public class TransferViewModel
{
    [Required(ErrorMessage = "Receiver email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    [Display(Name = "Recipient Email")]
    public string ReceiverEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Amount is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero")]
    [Display(Name = "Amount")]
    public decimal Amount { get; set; }

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    [Display(Name = "Description (optional)")]
    public string? Description { get; set; }
}
