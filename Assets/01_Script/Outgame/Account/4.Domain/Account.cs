using System;

// 가입이나 로그인에 쓰는 이메일과 비밀번호를 한 값으로 묶은, 만든 뒤에는 바뀌지 않는 객체.
public sealed class Account
{
    // 이메일 꼴과 비밀번호 규칙을 보는 명세.
    private static readonly ISpecification<string> EmailRule = new EmailSpecification();
    private static readonly ISpecification<string> PasswordRule = new PasswordSpecification();

    public string Email { get; }

    public string Password { get; }

    public Account(string email, string password)
    {
        // 이메일이 비어 있으면 만들 수 없다.
        if (email == null)
        {
            throw new ArgumentNullException(nameof(email), "이메일이 비어 있습니다.");
        }

        // 비밀번호가 비어 있으면 만들 수 없다.
        if (password == null)
        {
            throw new ArgumentNullException(nameof(password), "비밀번호가 비어 있습니다.");
        }

        // 이메일 꼴을 명세로 확인한다.
        if (!EmailRule.IsSatisfiedBy(email))
        {
            throw new ArgumentException(EmailRule.ErrorMessage, nameof(email));
        }

        // 비밀번호 규칙을 명세로 확인한다.
        if (!PasswordRule.IsSatisfiedBy(password))
        {
            throw new ArgumentException(PasswordRule.ErrorMessage, nameof(password));
        }

        // 앞뒤 공백을 지우고 소문자로 맞춘 이메일과 비밀번호를 들고 있는다.
        Email = email.Trim().ToLowerInvariant();
        Password = password;
    }
}
