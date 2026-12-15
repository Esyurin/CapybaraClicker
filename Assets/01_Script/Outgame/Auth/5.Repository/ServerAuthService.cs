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
        return ToSignUpResult(response.StatusCode);
    }

    public async UniTask<AuthResult> SignIn(Account account)
    {
        string json = ToRequestJson(account);
        ServerResponse response = await ServerApi.PostAsync(LoginPath, json, InvalidCredentialsStatusCode);
        return ToSignInResult(response.StatusCode);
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
