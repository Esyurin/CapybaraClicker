using Cysharp.Threading.Tasks;

// 로그인 버튼 한 번으로, 처음 쓰는 이메일은 가입하고 가입한 이메일은 로그인하는 유스케이스 클래스.
public class LogInOrRegisterUseCase
{
    // 이메일 꼴과 비밀번호 규칙을 보는 명세.
    private readonly ISpecification<string> _emailRule = new EmailSpecification();
    private readonly ISpecification<string> _passwordRule = new PasswordSpecification();

    public bool CanExecute(string email, string password)
    {
        // 이메일과 비밀번호가 두 명세를 모두 지켜야 실행할 수 있다.
        return _emailRule.IsSatisfiedBy(email) && _passwordRule.IsSatisfiedBy(password);
    }

    public async UniTask<AuthResult> Execute(string email, string password)
    {
        // 두 글자로 Account를 만든다(규칙을 어기면 Account가 예외를 던진다).
        Account account = new Account(email, password);

        // 먼저 가입을 해 보고 답이 올 때까지 기다린다. 처음 쓰는 이메일이면 여기서 가입과 로그인이 함께 끝난다.
        AuthResult result = await AccountManager.Instance.SignUp(account);

        // 이미 가입된 이메일이면 같은 Account로 로그인하고, 그 답을 기다린다.
        if (!result.IsSuccess && result.FailReason == AuthFailReason.EmailAlreadyExists)
        {
            result = await AccountManager.Instance.SignIn(account);
        }

        // 결과를 그대로 돌려준다.
        return result;
    }
}
