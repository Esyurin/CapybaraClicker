using System;

// 가입이나 로그인이 성공했는지와, 실패했다면 그 이유를 담는 값 객체.
public sealed class AuthResult
{
    private static readonly AuthResult SuccessResult = new AuthResult(true, null);

    public bool IsSuccess { get; }

    // 성공이면 null이다.
    public AuthFailReason? FailReason { get; }

    private AuthResult(bool isSuccess, AuthFailReason? failReason)
    {
        // 생성자는 막아 두고 Success와 Fail로만 만든다.
        IsSuccess = isSuccess;
        FailReason = failReason;
    }

    public static AuthResult Success()
    {
        // 성공 결과는 늘 같으므로 하나를 나눠 쓴다.
        return SuccessResult;
    }

    public static AuthResult Fail(AuthFailReason reason)
    {
        // 정의되지 않은 이유로는 실패를 만들 수 없다.
        if (!Enum.IsDefined(typeof(AuthFailReason), reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason), reason, "정의되지 않은 실패 이유입니다.");
        }

        // 이유를 담은 실패 결과를 만든다.
        return new AuthResult(false, reason);
    }

    public override string ToString()
    {
        // 성공이면 Success, 실패면 이유를 적는다.
        return IsSuccess ? "Success" : $"Fail({FailReason})";
    }
}
