using System;
using System.Security.Cryptography;
using System.Text;

namespace SmartHome.Services
{
    /// <summary>Хеширование паролей (SHA-256, нижний регистр HEX).</summary>
    public static class PasswordHasher
    {
        public static string Hash(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? string.Empty));
                return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
