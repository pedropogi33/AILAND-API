using System.ComponentModel.DataAnnotations;

namespace AILAND.API.Models.EmailVerification
{
    public sealed class CreateInitialAccountRequest
    {
        public string? DeviceID { get; set; }

        [Required]
        public string FirstName { get; set; } = string.Empty;

        public string? MiddleName { get; set; }

        [Required]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; } = string.Empty;

        public string? ContactNo { get; set; }
        public string? Address { get; set; }
        public string? Position { get; set; }

        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        public string? ProfilePicture { get; set; }
    }
}