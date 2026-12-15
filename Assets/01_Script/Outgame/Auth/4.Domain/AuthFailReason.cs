// 가입이나 로그인이 실패한 이유.

public enum AuthFailReason
{
    // 이미 가입된 이메일이다.
    EmailAlreadyExists,

    // 가입되지 않은 계정이다.
    AccountNotFound,

    // 비밀번호가 맞지 않는다.
    WrongPassword,

    InvalidCredentials,
    ServerUnreachable,
}
