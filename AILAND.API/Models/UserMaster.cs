using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AILAND.API.Models
{
    [Table("tbl_UserMaster")]
    public class UserMaster
    {
        [Key]
        public int ID { get; set; }

        public string? DeviceID { get; set; }

        public string? FirstName { get; set; }

        public string? MiddleName { get; set; }

        public string? LastName { get; set; }

        public string? Email { get; set; }

        public string? ContactNo { get; set; }

        public string? Address { get; set; } // <--- MUST be string? because ID 13 has NULL here

        public string? Position { get; set; }

        public string? Username { get; set; }

        public string? Password { get; set; }

        public string? ProfilePicture { get; set; }

        public bool? AccessType { get; set; }
        public bool? DeleteFlag { get; set; }
        public DateTime? DateInserted { get; set; }

        public bool? IsEmailVerified { get; set; }
        public string? EmailOTPHash { get; set; }
        public DateTime? EmailOTPExpiry { get; set; }
        public int? EmailOTPAttempts { get; set; }
        public DateTime? EmailOTPLastSentAt { get; set; }

        public string? DeviceName { get; set; }
        public DateTime? LastSeen { get; set; }
    }
    public class UpdateProfileDto
    {
        [Required]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(50)]
        public string LastName { get; set; }

        [Required]
        [StringLength(50)]
        public string Username { get; set; }

        [MinLength(8)]
        public string Password { get; set; }
    }
}