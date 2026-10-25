
using System.Security.Cryptography;
using System.Text;

namespace AILAND.API.Helpers
{
    public static class VerificationTokenHelper
    {
        public static string GenerateToken()
        {
            return Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(32));
        }

        public static string HashToken(string token)
        {
            byte[] hash = SHA256.HashData(
                Encoding.UTF8.GetBytes(token));

            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
