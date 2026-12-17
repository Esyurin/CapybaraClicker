using Cysharp.Threading.Tasks;

// 인증 서비스로 가입과 로그인을 맡기고, 로그인한 계정의 이메일을 들고 있는 싱글톤 클래스.

public class AccountManager : SingletonBehaviour<AccountManager>
{
    // 가입과 로그인을 맡는 인증 서비스.
    private IAuthService _authService;

    // 로그인한 계정의 이메일. 로그인 전에는 null이다.
    public string Email { get; private set; }

    // 서버가 발급한 토큰. 로그인 전에는 null이다.
    public string AccessToken { get; private set; }

    // 토큰을 들고 있으면 로그인한 것으로 본다. 토큰이 맞는지는 서버가 확인한다.
    public bool IsLoggedIn => !string.IsNullOrEmpty(AccessToken);

    public bool IsSignedIn => Email != null;

    protected override void OnAwake()
    {
        // 씬이 바뀌어도 로그인 정보를 들고 있도록 파괴되지 않게 한다.
        DontDestroyOnLoad(gameObject);

        // 인증 서비스를 만든다.
        _authService = new ServerAuthService();
    }

    public async UniTask<AuthResult> SignIn(Account account)
    {
        // 인증 서비스에 로그인을 맡기고 답을 기다린다.
        AuthResult result = await _authService.SignIn(account);

        // 결과에 담긴 이메일과 토큰을 들고 있는다. 실패면 둘 다 null이 된다.
        Email = result.Email;
        AccessToken = result.AccessToken;

        // 결과를 그대로 돌려준다.
        return result;
    }

    public async UniTask<AuthResult> SignUp(Account account)
    {
        // 인증 서비스에 가입을 맡기고 답을 기다린다.
        AuthResult result = await _authService.SignUp(account);

        // 결과에 담긴 이메일과 토큰을 들고 있는다. 실패면 둘 다 null이 된다.
        Email = result.Email;
        AccessToken = result.AccessToken;

        // 결과를 그대로 돌려준다.
        return result;
    }

    public void SignOut()
    {
        // 인증 서비스에 로그아웃을 맡긴다.
        _authService.SignOut();

        // 들고 있던 이메일과 토큰을 비운다.
        Email = null;
        AccessToken = null;
    }
}
