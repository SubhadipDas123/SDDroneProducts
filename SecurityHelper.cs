using System;
using System.Security.Cryptography;
using System.Text;

namespace DroneProductsApi.Security
{
    public class SecurityHelper
    {
        // In production, load your Pepper and ECDSA private key securely from Environment Variables or a Key Vault
        private static readonly string Pepper = Environment.GetEnvironmentVariable("APP_PEPPER") ?? "YourSuperSecretPepperKeyHere";

        // Initialize ECDSA (using NIST P-256 curve, standard for most web/API applications)
        private static readonly ECDsa _ecdsaKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        public static string EncryptData(string valueToEncrypt)
        {
            // 1. Generate a secure random salt (32 bytes)
            byte[] saltBytes = new byte[32];
            RandomNumberGenerator.Fill(saltBytes);
            string saltValue = Convert.ToBase64String(saltBytes);

            // 2. Combine the Pepper, Salt, and original Value
            string combinedData = Pepper + saltValue + valueToEncrypt;
            byte[] dataBytes = Encoding.UTF8.GetBytes(combinedData);

            // 3. Sign the combined data using ECDSA with SHA-256
            byte[] signatureBytes = _ecdsaKey.SignData(dataBytes, System.Security.Cryptography.HashAlgorithmName.SHA256);

            // 4. Return the signature combined with the salt (separated by a colon)
            return $"{Convert.ToBase64String(signatureBytes)}:{saltValue}";
        }
    }
}
