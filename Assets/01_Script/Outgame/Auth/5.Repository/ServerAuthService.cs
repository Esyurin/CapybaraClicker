using Cysharp.Threading.Tasks;
using UnityEngine;

public class ServerAuthService : IAuthService
{
    private const string RegisterPath = "/auth/register";
    private const string LoginPath = "/auth/login";

    private const long EmailAlreadyExistsStatusCode = 400;
    private const long InvalidCredentialsStatusCode = 401;

    public async UniTask<AuthResult> SignUp(Account account)
    {
        string json = ToRequestJson(account);
        ServerResponse response = await ServerApi.PostAsync(RegisterPath, json, EmailAlreadyExistsStatusCode);

        // 가입에 실패하면 그 이유를 돌려준다
        AuthResult result = ToSignUpResult(response.StatusCode);
        if (!result.IsSuccess)
            return result;

        // 토큰은 로그인할 때만 나오므로, 가입에 성공하면 바로 로그인까지 한다
        return await SignIn(account);
    }

    public async UniTask<AuthResult> SignIn(Account account)
    {
        string json = ToRequestJson(account);
        ServerResponse response = await ServerApi.PostAsync(LoginPath, json, InvalidCredentialsStatusCode);

        // 실패면 상태 코드로 이유를 정해 돌려준다
        AuthResult result = ToSignInResult(response.StatusCode);
        if (!result.IsSuccess)
            return result;

        // 성공이면 응답에서 이메일과 토큰을 꺼낸다. 하나라도 없으면 쓸 수 없는 응답이다
        var login = JsonUtility.FromJson<LoginResponse>(response.Body);
        if (login == null || string.IsNullOrEmpty(login.email) || string.IsNullOrEmpty(login.access_token))
            return AuthResult.Fail(AuthFailReason.ServerUnreachable);

        return AuthResult.Success(login.email, login.access_token);
    }

    public void SignOut()
    {
        // TODO: Implement sign out logic
    }

    public static AuthResult ToSignUpResult(long statusCode)
    {
        return statusCode switch
        {
            >= 200 and < 300 => AuthResult.Success(),
            EmailAlreadyExistsStatusCode => AuthResult.Fail(AuthFailReason.EmailAlreadyExists),
            _ => AuthResult.Fail(AuthFailReason.ServerUnreachable)
        };
    }

    public static AuthResult ToSignInResult(long statusCode)
    {
        return statusCode switch
        {
            >= 200 and < 300 => AuthResult.Success(),
            InvalidCredentialsStatusCode => AuthResult.Fail(AuthFailReason.InvalidCredentials),
            _ => AuthResult.Fail(AuthFailReason.ServerUnreachable)
        };
    }

    private static string ToRequestJson(Account account)
    {
        var request = new AccountRequest(account.Email, account.Password);
        return JsonUtility.ToJson(request);
    }
}
