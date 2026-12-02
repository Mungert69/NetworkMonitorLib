using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO;


namespace NetworkMonitor.Utils
{
    public static class AesOperation
    {
        private const string KeyRingPrefix = "keyring:";
        private const string CipherV3Prefix = "v3:";
        private const int V3NonceLength = 12; // 96-bit nonce for AES-GCM
        private const int V3TagLength = 16;   // 128-bit auth tag

        public static byte[] GenerateKey(byte[] salt, string passphrase)
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                password: passphrase,
                salt: salt,
                iterations: 100000,
                hashAlgorithm: HashAlgorithmName.SHA256,
                outputLength: 32); // 256-bit key
        }
        public static string DecryptString(string passphrase, string base64EncryptedData)
        {
            if (base64EncryptedData.StartsWith(CipherV3Prefix, StringComparison.Ordinal))
            {
                return DecryptV3String(passphrase, base64EncryptedData);
            }

            if (TryParseKeyRing(passphrase, out var keyRing))
            {
                return TryDecryptWithKeyRing(keyRing!, base64EncryptedData, DecryptStringWithResolvedKey);
            }
            return DecryptLegacyString(passphrase, base64EncryptedData);
        }

        private static string DecryptStringWithResolvedKey(string passphrase, string base64EncryptedData)
        {
            return DecryptLegacyString(passphrase, base64EncryptedData);
        }

        private static string DecryptLegacyString(string passphrase, string base64EncryptedData)
        {
            // Unencode from base64
            byte[] encryptedData = Convert.FromBase64String(base64EncryptedData);
            using (var aes = Aes.Create())
            {
                int ivSize = aes.BlockSize / 8;
                byte[] iv = new byte[ivSize];
                byte[] salt = new byte[16];
                byte[] encrypted = new byte[encryptedData.Length - ivSize - salt.Length];
                Array.Copy(encryptedData, iv, ivSize);
                Array.Copy(encryptedData, ivSize, encrypted, 0, encrypted.Length);
                Array.Copy(encryptedData, ivSize + encrypted.Length, salt, 0, salt.Length);
                aes.Key = GenerateKey(salt, passphrase);
                aes.IV = iv;
                var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
                string decrypted;
                using (var memoryStream = new System.IO.MemoryStream(encrypted))
                {
                    using (var cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read))
                    {
                        byte[] buffer = new byte[encrypted.Length];
                        int bytesRead = cryptoStream.Read(buffer, 0, buffer.Length);
                        if (bytesRead == 0)
                        {
                            decrypted = string.Empty;
                            return decrypted;
                        }

                        // Remove padding
                        int unpaddedLength = bytesRead;
                        for (int i = bytesRead - 1; i >= 0 && i >= bytesRead - aes.BlockSize / 8; i--)
                        {
                            if (buffer[i] == 0)
                            {
                                unpaddedLength--;
                            }
                            else
                            {
                                break;
                            }
                        }
                        decrypted = new UTF8Encoding(false, true).GetString(buffer, 0, unpaddedLength);
                    }
                }
                return decrypted;
            }
        }

        public static string EncryptString(string passphrase, string data)
        {
            if (TryParseKeyRing(passphrase, out var keyRing))
            {
                return EncryptV3String(keyRing!, data);
            }

            return EncryptLegacyString(passphrase, data);
        }

        public static void GenerateKeyAndIV(string passphrase, out byte[] key, out byte[] iv)
        {
            byte[] salt = Encoding.UTF8.GetBytes("YourUniqueSaltHere"); // Consider making this dynamic or configurable

            byte[] keyAndIv = Rfc2898DeriveBytes.Pbkdf2(
                password: passphrase,
                salt: salt,
                iterations: 10000,
                hashAlgorithm: HashAlgorithmName.SHA256,
                outputLength: 32);

            key = new byte[16];
            iv = new byte[16];
            Buffer.BlockCopy(keyAndIv, 0, key, 0, 16);
            Buffer.BlockCopy(keyAndIv, 16, iv, 0, 16);
        }

        public static string SimpleEncryptString(string passphrase, string data)
        {
            if (TryParseKeyRing(passphrase, out var keyRing))
            {
                return EncryptV3String(keyRing!, data);
            }

            GenerateKeyAndIV(passphrase, out byte[] key, out byte[] iv);

            using (MemoryStream msEncrypt = new MemoryStream())
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = key;
                aesAlg.IV = iv;
                aesAlg.Mode = CipherMode.CFB;
                aesAlg.Padding = PaddingMode.None;

                ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

                using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write, leaveOpen: true))
                using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                {
                    swEncrypt.Write(data);
                }

                byte[] encrypted = msEncrypt.ToArray();
                string base64String = Convert.ToBase64String(encrypted);
                string urlSafeBase64String = base64String.Replace("+", "-").Replace("/", "_");
                return urlSafeBase64String;
            }
        }

        public static string SimpleDecryptString(string passphrase, string urlSafeBase64EncryptedData)
        {
            if (urlSafeBase64EncryptedData.StartsWith(CipherV3Prefix, StringComparison.Ordinal))
            {
                return DecryptV3String(passphrase, urlSafeBase64EncryptedData);
            }

            if (TryParseKeyRing(passphrase, out var keyRing))
            {
                return TryDecryptWithKeyRing(keyRing!, urlSafeBase64EncryptedData, SimpleDecryptStringWithResolvedKey);
            }

            GenerateKeyAndIV(passphrase, out byte[] key, out byte[] iv);

            string standardBase64EncryptedData = urlSafeBase64EncryptedData.Replace("-", "+").Replace("_", "/");
            byte[] cipherText = Convert.FromBase64String(standardBase64EncryptedData);

            using (MemoryStream msDecrypt = new MemoryStream(cipherText))
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = key;
                aesAlg.IV = iv;
                aesAlg.Mode = CipherMode.CFB;
                aesAlg.Padding = PaddingMode.None;

                ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

                using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read, leaveOpen: true))
                {
                    using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                    {
                        return srDecrypt.ReadToEnd();
                    }
                }
            }
        }

        private static string SimpleDecryptStringWithResolvedKey(string passphrase, string urlSafeBase64EncryptedData)
        {
            GenerateKeyAndIV(passphrase, out byte[] key, out byte[] iv);

            string standardBase64EncryptedData = urlSafeBase64EncryptedData.Replace("-", "+").Replace("_", "/");
            byte[] cipherText = Convert.FromBase64String(standardBase64EncryptedData);

            using (MemoryStream msDecrypt = new MemoryStream(cipherText))
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = key;
                aesAlg.IV = iv;
                aesAlg.Mode = CipherMode.CFB;
                aesAlg.Padding = PaddingMode.None;

                ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

                using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read, leaveOpen: true))
                using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                {
                    return srDecrypt.ReadToEnd();
                }
            }
        }

        private static string EncryptLegacyString(string passphrase, string data)
        {
            if (data == null)
            {
                data = string.Empty;
            }
            var salt = RandomNumberGenerator.GetBytes(16);
            var key = GenerateKey(salt, passphrase);
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();
                using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                using (var memoryStream = new MemoryStream())
                {
                    using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
                    {
                        byte[] dataBytes = Encoding.UTF8.GetBytes(data);
                        int blockSizeInBytes = aes.BlockSize / 8;
                        int paddedLength = ((dataBytes.Length + blockSizeInBytes - 1) / blockSizeInBytes) * blockSizeInBytes;
                        byte[] paddedData = new byte[paddedLength];
                        Array.Copy(dataBytes, paddedData, dataBytes.Length);
                        cryptoStream.Write(paddedData, 0, paddedData.Length);
                    }
                    byte[] encrypted = memoryStream.ToArray();
                    byte[] encryptedData = new byte[aes.IV.Length + encrypted.Length + salt.Length];
                    aes.IV.CopyTo(encryptedData, 0);
                    encrypted.CopyTo(encryptedData, aes.IV.Length);
                    salt.CopyTo(encryptedData, aes.IV.Length + encrypted.Length);
                    return Convert.ToBase64String(encryptedData);
                }
            }
        }

        private static string EncryptV3String(KeyRingConfig keyRing, string data)
        {
            if (!keyRing.Keys.TryGetValue(keyRing.ActiveKid, out var passphrase))
            {
                throw new CryptographicException($"ActiveKid '{keyRing.ActiveKid}' is not present in keyring.");
            }
            if (data == null) data = string.Empty;

            byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(passphrase));
            byte[] nonce = RandomNumberGenerator.GetBytes(V3NonceLength);
            byte[] plainBytes = Encoding.UTF8.GetBytes(data);
            byte[] cipherBytes = new byte[plainBytes.Length];
            byte[] tag = new byte[V3TagLength];
            byte[] aad = Encoding.UTF8.GetBytes(keyRing.ActiveKid);

            using (var aesGcm = new AesGcm(key, V3TagLength))
            {
                aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag, aad);
            }

            byte[] payloadBytes = new byte[V3NonceLength + cipherBytes.Length + V3TagLength];
            Buffer.BlockCopy(nonce, 0, payloadBytes, 0, V3NonceLength);
            Buffer.BlockCopy(cipherBytes, 0, payloadBytes, V3NonceLength, cipherBytes.Length);
            Buffer.BlockCopy(tag, 0, payloadBytes, V3NonceLength + cipherBytes.Length, V3TagLength);
            string payload = Convert.ToBase64String(payloadBytes);

            return $"{CipherV3Prefix}{keyRing.ActiveKid}:{payload}";
        }

        private static string DecryptV3String(string passphrase, string cipherText)
        {
            if (!TryParseKeyRing(passphrase, out var keyRing))
            {
                throw new CryptographicException("v3 ciphertext requires keyring passphrase format.");
            }

            var parts = ParseV3Cipher(cipherText);
            if (!keyRing!.Keys.TryGetValue(parts.Kid, out var resolvedPassphrase))
            {
                throw new CryptographicException($"Unknown key id '{parts.Kid}' for v3 ciphertext.");
            }
            byte[] payloadBytes = Convert.FromBase64String(parts.Payload);
            if (payloadBytes.Length < V3NonceLength + V3TagLength)
            {
                throw new CryptographicException("Invalid v3 payload length.");
            }

            int cipherLength = payloadBytes.Length - V3NonceLength - V3TagLength;
            byte[] nonce = new byte[V3NonceLength];
            byte[] cipherBytes = new byte[cipherLength];
            byte[] tag = new byte[V3TagLength];
            Buffer.BlockCopy(payloadBytes, 0, nonce, 0, V3NonceLength);
            Buffer.BlockCopy(payloadBytes, V3NonceLength, cipherBytes, 0, cipherLength);
            Buffer.BlockCopy(payloadBytes, V3NonceLength + cipherLength, tag, 0, V3TagLength);

            byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(resolvedPassphrase));
            byte[] plainBytes = new byte[cipherLength];
            byte[] aad = Encoding.UTF8.GetBytes(parts.Kid);
            using (var aesGcm = new AesGcm(key, V3TagLength))
            {
                aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes, aad);
            }
            return Encoding.UTF8.GetString(plainBytes);
        }

        private static (string Kid, string Payload) ParseV3Cipher(string cipherText)
        {
            if (!cipherText.StartsWith(CipherV3Prefix, StringComparison.Ordinal))
            {
                throw new CryptographicException("Ciphertext is not in v3 format.");
            }

            var separatorIndex = cipherText.IndexOf(':', CipherV3Prefix.Length);
            if (separatorIndex < 0)
            {
                throw new CryptographicException("Invalid v3 ciphertext format.");
            }

            var kid = cipherText.Substring(CipherV3Prefix.Length, separatorIndex - CipherV3Prefix.Length);
            var payload = cipherText.Substring(separatorIndex + 1);
            if (string.IsNullOrWhiteSpace(kid) || string.IsNullOrWhiteSpace(payload))
            {
                throw new CryptographicException("Invalid v3 ciphertext contents.");
            }

            return (kid, payload);
        }

        private static string TryDecryptWithKeyRing(KeyRingConfig keyRing, string cipherText, Func<string, string, string> decryptor)
        {
            var candidateKeys = keyRing.Keys
                .OrderByDescending(kvp => kvp.Key.Equals(keyRing.ActiveKid, StringComparison.Ordinal))
                .Select(kvp => kvp.Value);

            Exception? lastError = null;
            foreach (var key in candidateKeys)
            {
                try
                {
                    return decryptor(key, cipherText);
                }
                catch (Exception ex)
                {
                    lastError = ex;
                }
            }

            throw new CryptographicException("Unable to decrypt with any configured keyring key.", lastError);
        }

        private static bool TryParseKeyRing(string passphrase, out KeyRingConfig? keyRing)
        {
            keyRing = null;
            if (string.IsNullOrWhiteSpace(passphrase) || !passphrase.StartsWith(KeyRingPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            var json = passphrase.Substring(KeyRingPrefix.Length);
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new CryptographicException("Keyring format is missing JSON payload.");
            }

            var model = JsonSerializer.Deserialize<KeyRingJsonModel>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (model?.Keys == null || model.Keys.Count == 0)
            {
                throw new CryptographicException("Keyring must define at least one key.");
            }
            if (string.IsNullOrWhiteSpace(model.ActiveKid))
            {
                throw new CryptographicException("Keyring must define ActiveKid.");
            }

            var keys = model.Keys
                .Where(kvp => !string.IsNullOrWhiteSpace(kvp.Key) && !string.IsNullOrWhiteSpace(kvp.Value))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!, StringComparer.Ordinal);

            if (!keys.ContainsKey(model.ActiveKid))
            {
                throw new CryptographicException($"ActiveKid '{model.ActiveKid}' was not found in keyring keys.");
            }

            keyRing = new KeyRingConfig
            {
                ActiveKid = model.ActiveKid,
                Keys = keys
            };
            return true;
        }

        private sealed class KeyRingConfig
        {
            public string ActiveKid { get; set; } = string.Empty;
            public Dictionary<string, string> Keys { get; set; } = new(StringComparer.Ordinal);
        }

        private sealed class KeyRingJsonModel
        {
            public string ActiveKid { get; set; } = string.Empty;
            public Dictionary<string, string?> Keys { get; set; } = new(StringComparer.Ordinal);
        }

    }

    // Adjusted to use a passphrase directly and generate both key and IV
}
