
namespace AILAND.API.Models.EmailVerification
{
    public class EmailVerificationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;

        // Returned only after successful OTP verification.
        public string? VerificationToken { get; set; }
    }
}
