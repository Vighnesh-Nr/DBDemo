using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace Models
{
    public static class AESHelper
    {

        public static string Encrypt(string plainText, string secret)
        {
            byte[] key;

            using (SHA1 sha = SHA1.Create())
            {
                key = sha.ComputeHash(Encoding.UTF8.GetBytes(secret))
                         .Take(16)
                         .ToArray();
            }

            using (Aes aes = Aes.Create())
            {
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;

                ICryptoTransform encryptor = aes.CreateEncryptor();

                byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);

                byte[] encryptedBytes =
                    encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

                return Convert.ToBase64String(encryptedBytes);
            }
        }


        public static string Decrypt(string cipherText, string secret)
        {
            byte[] key;

            using (SHA1 sha = SHA1.Create())
            {
                key = sha.ComputeHash(Encoding.UTF8.GetBytes(secret))
                         .Take(16)
                         .ToArray();
            }

            using (Aes aes = Aes.Create())
            {
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;

                ICryptoTransform decryptor = aes.CreateDecryptor();

                byte[] cipherBytes = Convert.FromBase64String(cipherText);

                byte[] decryptedBytes =
                    decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);

                return Encoding.UTF8.GetString(decryptedBytes);
            }
        }
    }
}
