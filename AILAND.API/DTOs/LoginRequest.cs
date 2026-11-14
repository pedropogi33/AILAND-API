namespace AILAND.API.DTOs
{
    public class LoginRequest
    {
        public string Username { get; set; }

        public string Password { get; set; }
    }
    public class ResetPasswordRequest
    {
        public string Email { get; set; }
        public string NewPassword { get; set; }
    }
}