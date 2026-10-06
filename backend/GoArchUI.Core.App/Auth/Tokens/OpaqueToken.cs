using System;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace GoArchUI.Core.App.Auth.Tokens;

public static class OpaqueToken
{
    public static string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
    public static string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
