using System.Security.Cryptography;
using System.Text;

namespace AILAND.API.Services
{
    public static class OtpHelper
    {
        public static string GenerateOtp()
        {
            return RandomNumberGenerator
                .GetInt32(0, 1_000_000)
                .ToString("D6");
        }

        public static string HashOtp(string otp)
        {
            using var sha = SHA256.Create();

            byte[] bytes = sha.ComputeHash(
                Encoding.UTF8.GetBytes(otp));

            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}