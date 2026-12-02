using System;
using System.IO;
using System.Security.Cryptography;

internal static class FileHelper
{
    public static string GetChecksum(string file)
    {
        using (var stream = File.OpenRead(file))
        {
            using var sha = SHA256.Create();
            var checksum = sha.ComputeHash(stream);
            return BitConverter.ToString(checksum).Replace("-", String.Empty);
        }
    }
}
