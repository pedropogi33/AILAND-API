namespace AILAND.API.DTOs
{
    public class LoginResponse
    {
        public bool Success { get; set; }

        public string Message { get; set; }

        public UserInfo User { get; set; }
    }

    public class UserInfo
    {
        public int ID { get; set; }
        public string DeviceID { get; set; }

        public string FirstName { get; set; }

        public string MiddleName { get; set; }

        public string LastName { get; set; }

        public string Email { get; set; }

        public string ContactNo { get; set; }

        public string Address { get; set; }

        public string Position { get; set; }

        public string Username { get; set; }

        public string ProfilePicture { get; set; }

        public bool IsEmailVerified { get; set; }

        public bool AccessType { get; set; }
    }
}