using System;
using System.Text.RegularExpressions;

// 가입이나 로그인에 쓰는 이메일과 비밀번호를 한 값으로 묶은, 만든 뒤에는 바뀌지 않는 객체.
public sealed class Account
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 30;

    // 「이름@도메인.끝」 꼴: 공백과 @가 없는 이름, 점으로 이어진 도메인.
    private static readonly Regex EmailPattern = new Regex(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    public string Email { get; }

    public string Password { get; }

    public Account(string email, string password)
    {
        // 이메일이 비어 있으면 만들 수 없다.
        if (email == null)
        {
            throw new ArgumentNullException(nameof(email), "이메일이 비어 있습니다.");
        }

        // 앞뒤 공백을 지우고 소문자로 맞춘다.
        string normalizedEmail = email.Trim().ToLowerInvariant();

        // 이메일 꼴을 확인한다.
        ValidateEmail(normalizedEmail);

        // 비밀번호 규칙을 확인한다.
        ValidatePassword(password);

        Email = normalizedEmail;
        Password = password;
    }

    private static void ValidateEmail(string email)
    {
        // 「이름@도메인.끝」 꼴이 아니면 막는다.
        if (!EmailPattern.IsMatch(email))
        {
            throw new ArgumentException("이메일은 「이름@도메인.끝」 꼴이어야 합니다.", nameof(email));
        }
    }

    private static void ValidatePassword(string password)
    {
        // 비밀번호가 비어 있으면 막는다.
        if (password == null)
        {
            throw new ArgumentNullException(nameof(password), "비밀번호가 비어 있습니다.");
        }

        // 길이가 8~30자인지 본다.
        if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
        {
            throw new ArgumentException($"비밀번호는 {MinPasswordLength}~{MaxPasswordLength}자여야 합니다.", nameof(password));
        }

        // 영문과 숫자가 하나 이상씩 있는지 센다.
        bool hasLetter = false;
        bool hasDigit = false;
        foreach (char c in password)
        {
            if (c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z')
            {
                hasLetter = true;
            }
            else if (c >= '0' && c <= '9')
            {
                hasDigit = true;
            }
        }

        // 영문이 없으면 막는다.
        if (!hasLetter)
        {
            throw new ArgumentException("비밀번호에는 영문이 하나 이상 있어야 합니다.", nameof(password));
        }

        // 숫자가 없으면 막는다.
        if (!hasDigit)
        {
            throw new ArgumentException("비밀번호에는 숫자가 하나 이상 있어야 합니다.", nameof(password));
        }
    }
}
