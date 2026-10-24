using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AILAND.API.Models
{
    [Table("tbl_UserMaster")]
    public class UserMaster
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string FirstName { get; set; } = string.Empty;

        public string? MiddleName { get; set; }

        [Required]
        public string LastName { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? ContactNo { get; set; }

        [Required]
        public string Address { get; set; } = string.Empty;

        public string? Position { get; set; }

        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        public string? ProfilePicture { get; set; }

        public bool AccessType { get; set; }

        public bool DeleteFlag { get; set; }

        public DateTime DateInserted { get; set; }
    }
}