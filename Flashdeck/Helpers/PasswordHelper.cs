using System;
using System.Security.Cryptography;

namespace FlashDeck
{
    // PBKDF2 password hashing. Store BOTH Hash and Salt in the Users table.
    public static class PasswordHelper
    {
        private const int Iterations = 10000;
        private const int HashBytes = 32;

        // Random salt, as a base64 string.
        public static string NewSalt()
        {
            byte[] salt = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }
            return Convert.ToBase64String(salt);
        }

        public static string Hash(string password, string saltBase64)
        {
            byte[] salt = Convert.FromBase64String(saltBase64);
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                return Convert.ToBase64String(pbkdf2.GetBytes(HashBytes));
            }
        }

        // True if the typed password matches the stored hash.
        public static bool Verify(string password, string saltBase64, string storedHash)
        {
            string attempt = Hash(password, saltBase64);
            if (attempt.Length != storedHash.Length) return false;
            int diff = 0;
            for (int i = 0; i < attempt.Length; i++) diff |= attempt[i] ^ storedHash[i];
            return diff == 0;
        }
    }
}
