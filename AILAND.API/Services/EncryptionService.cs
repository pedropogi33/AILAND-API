using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace AILAND.API.Services
{
    public class EncryptionService
    {
        private readonly byte[] _keyBytes;
        private readonly byte[] _ivBytes;

        public EncryptionService(IConfiguration configuration)
        {
            string key = configuration["EncryptionSettings:Key"]
                         ?? throw new InvalidOperationException("Encryption Key is missing in appsettings.json.");
            string iv = configuration["EncryptionSettings:IV"]
                        ?? throw new InvalidOperationException("Encryption IV is missing in appsettings.json.");

            _keyBytes = Encoding.UTF8.GetBytes(key);
            _ivBytes = Encoding.UTF8.GetBytes(iv);
        }

        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return plainText;

            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);

            using (Aes aes = Aes.Create())
            {
                aes.Key = _keyBytes;
                aes.IV = _ivBytes;

                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(plainBytes, 0, plainBytes.Length);
                        cs.FlushFinalBlock();
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return cipherText;

            try
            {
                byte[] cipherBytes = Convert.FromBase64String(cipherText);

                using (Aes aes = Aes.Create())
                {
                    aes.Key = _keyBytes;
                    aes.IV = _ivBytes;

                    using (MemoryStream ms = new MemoryStream())
                    {
                        using (CryptoStream cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                        {
                            cs.Write(cipherBytes, 0, cipherBytes.Length);
                            cs.FlushFinalBlock();
                        }
                        return Encoding.UTF8.GetString(ms.ToArray());
                    }
                }
            }
            catch (Exception ex)
            {
                // If it fails, log or inspect the error, and return empty or original string
                System.Diagnostics.Debug.WriteLine($"Decryption failed: {ex.Message}");
                return cipherText;
            }
        }
    }
}