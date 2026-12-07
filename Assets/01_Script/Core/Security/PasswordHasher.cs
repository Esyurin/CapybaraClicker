using System;
using System.Security.Cryptography;
using System.Text;

// 비밀번호와 소금(salt)을 SHA-256으로 해시해 Base64 글자로 돌려주는 static 클래스.
public static class PasswordHasher
{
    public static string Hash(string password, string salt)
    {
        // 소금과 비밀번호를 이어 붙여 UTF-8 바이트로 바꾼다.
        byte[] input = Encoding.UTF8.GetBytes(salt + password);

        // SHA-256으로 해시를 계산한다.
        using SHA256 sha256 = SHA256.Create();
        byte[] hash = sha256.ComputeHash(input);

        // 해시 바이트를 Base64 글자로 바꿔 돌려준다.
        return Convert.ToBase64String(hash);
    }
}
