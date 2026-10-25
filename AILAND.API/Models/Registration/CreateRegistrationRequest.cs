using System.ComponentModel.DataAnnotations;

namespace AILAND.API.Models.Registration
{
    public class CreateRegistrationRequest
    {
        public string? DeviceID { get; set; }

        [Required]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? MiddleName { get; set; }

        [Required]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(50)]
        public string Email { get; set; } = string.Empty;

        [StringLength(15)]
        public string? ContactNo { get; set; }

        [StringLength(50)]
        public string? Address { get; set; }

        [StringLength(50)]
        public string? Position { get; set; } = "User";

        [Required]
        [StringLength(15)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Password { get; set; } = string.Empty;

        [StringLength(100)]
        public string? ProfilePicture { get; set; } = "default.png";

        // Remove or make VerificationToken nullable/optional if it's left over from the old flow
        public string? VerificationToken { get; set; }
    }
}