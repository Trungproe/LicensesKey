using System;
using System.Security.Cryptography;
using System.Text;

namespace LicenseManagerWeb.Helpers
{
    public static class PasswordHelper
    {
        // Tạo salt (base64) và hash (base64)
        public static (string salt, string hash) HashPassword(string password, int iterations = 100_000, int saltSize = 16, int hashSize = 32)
        {
            using var rng = RandomNumberGenerator.Create();
            var saltBytes = new byte[saltSize];
            rng.GetBytes(saltBytes);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, iterations, HashAlgorithmName.SHA256);
            var hashBytes = pbkdf2.GetBytes(hashSize);

            return (Convert.ToBase64String(saltBytes), Convert.ToBase64String(hashBytes));
        }

        // Kiểm tra mật khẩu
        public static bool VerifyPassword(string password, string storedSaltBase64, string storedHashBase64, int iterations = 100_000, int hashSize = 32)
        {
            if (string.IsNullOrEmpty(storedSaltBase64) || string.IsNullOrEmpty(storedHashBase64)) return false;

            var saltBytes = Convert.FromBase64String(storedSaltBase64);
            var storedHash = Convert.FromBase64String(storedHashBase64);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, iterations, HashAlgorithmName.SHA256);
            var computed = pbkdf2.GetBytes(hashSize);

            // so sánh an toàn
            return CryptographicOperations.FixedTimeEquals(storedHash, computed);
        }
    }
}
