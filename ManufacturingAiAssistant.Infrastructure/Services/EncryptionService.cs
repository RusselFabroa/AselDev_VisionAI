using System.Security.Cryptography;
using System.Text;
using ManufacturingAiAssistant.Core.Interfaces;

namespace ManufacturingAiAssistant.Infrastructure.Services
{
    public class EncryptionService : IEncryptionService
    {
        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return plainText;

            var data = Encoding.UTF8.GetBytes(plainText);
            var protectedData = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(protectedData);
        }

        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return cipherText;

            var data = Convert.FromBase64String(cipherText);
            var unprotectedData = ProtectedData.Unprotect(data, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(unprotectedData);
        }
    }
}