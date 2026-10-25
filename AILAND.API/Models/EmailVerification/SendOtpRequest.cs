
using System.ComponentModel.DataAnnotations;

namespace AILAND.API.Models.EmailVerification;

public sealed class SendOtpRequest
{
    [Required]
    [EmailAddress]
    [StringLength(50)]
    public string Email { get; set; } = string.Empty;
}
