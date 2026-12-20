using System;
using System.Security.Cryptography;

namespace NGController.Web.Auth
{
    public class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 210_000;

        public string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
            return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
        }

        public bool Verify(string password, string stored)
        {
            if (!IsValidHash(stored) || string.IsNullOrEmpty(password))
                return false;

            string[] parts = stored.Split('.');
            int iterations = int.Parse(parts[0]);
            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expected = Convert.FromBase64String(parts[2]);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        /// True only for the "{iterations}.{salt}.{hash}" format produced by Hash.
        public static bool IsValidHash(string stored)
        {
            if (string.IsNullOrEmpty(stored))
                return false;

            string[] parts = stored.Split('.');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations) || iterations <= 0)
                return false;

            try
            {
                return Convert.FromBase64String(parts[1]).Length > 0 && Convert.FromBase64String(parts[2]).Length > 0;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
