using System.Text;
using System.Security.Cryptography;

using System;
using System.Collections.Generic;

[Serializable]
public class GameData
{
    public int stars;                 // 星星数量
    public int currentLevel;          // 当前进行到第几关
    public List<int> unlockedLevels;  // 已解锁关卡
    public int bestScore;             // 最高分

    public GameData()
    {
        stars = 0;
        currentLevel = 0;
        unlockedLevels = new List<int>();
        bestScore = 0;
    }
}
public static class CryptoUtil
{
    private static readonly string key = "1234567890ABCDEF"; // 16 字节
    private static readonly string iv  = "FEDCBA0987654321"; // 16 字节

    public static string Encrypt(string plain)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = Encoding.UTF8.GetBytes(key);
            aes.IV = Encoding.UTF8.GetBytes(iv);

            var encryptor = aes.CreateEncryptor();
            byte[] inputBytes = Encoding.UTF8.GetBytes(plain);
            byte[] encrypted = encryptor.TransformFinalBlock(inputBytes, 0, inputBytes.Length);

            return Convert.ToBase64String(encrypted);
        }
    }

    public static string Decrypt(string encrypted)
    {
        using (Aes aes = Aes.Create())
        {
            aes.Key = Encoding.UTF8.GetBytes(key);
            aes.IV = Encoding.UTF8.GetBytes(iv);

            var decryptor = aes.CreateDecryptor();
            byte[] inputBytes = Convert.FromBase64String(encrypted);
            byte[] decrypted = decryptor.TransformFinalBlock(inputBytes, 0, inputBytes.Length);

            return Encoding.UTF8.GetString(decrypted);
        }
    }
}
