using System.Text.RegularExpressions;

// 이메일이 「이름@도메인.끝」 꼴인지 보는 명세. 앞뒤 공백과 대소문자는 따지지 않는다.
public sealed class EmailSpecification : ISpecification<string>
{
    // 「이름@도메인.끝」 꼴: 공백과 @가 없는 이름, 점으로 이어진 도메인.
    private static readonly Regex EmailPattern = new Regex(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    public string ErrorMessage => "이메일은 「이름@도메인.끝」 꼴이어야 합니다.";

    public bool IsSatisfiedBy(string candidate)
    {
        // 비어 있으면 틀린 값이다.
        if (string.IsNullOrEmpty(candidate))
        {
            return false;
        }

        // 앞뒤 공백을 지우고 소문자로 맞춘 뒤 꼴을 본다.
        string normalizedEmail = candidate.Trim().ToLowerInvariant();
        return EmailPattern.IsMatch(normalizedEmail);
    }
}
