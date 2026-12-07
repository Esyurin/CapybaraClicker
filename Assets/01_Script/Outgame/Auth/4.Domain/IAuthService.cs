// 가입과 로그인, 로그아웃을 맡는 인증 서비스의 약속.

public interface IAuthService
{
    // 새 계정을 가입시킨다. 이미 있는 이메일이면 실패 결과를 돌려준다.
    AuthResult SignUp(Account account);

    // 계정으로 로그인한다. 없는 이메일이거나 비밀번호가 다르면 실패 결과를 돌려준다.
    AuthResult SignIn(Account account);

    // 로그아웃한다.
    void SignOut();
}
