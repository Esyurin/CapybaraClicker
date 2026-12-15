using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 계정을 이 기기의 PlayerPrefs에 이메일마다 비밀번호 해시로 저장하고, 그것으로 가입과 로그인을 처리하는 일반 클래스.
public class LocalAuthService : IAuthService
{
    private const string KeyPrefix = "Auth_";

    public UniTask<AuthResult> SignUp(Account account)
    {
        // 계정이 비어 있으면 처리할 수 없다.
        if (account == null)
        {
            throw new ArgumentNullException(nameof(account));
        }

        // 이메일의 키를 만든다.
        string key = GetKey(account.Email);

        // 이미 저장된 이메일이면 실패한다.
        if (PlayerPrefs.HasKey(key))
        {
            return UniTask.FromResult(AuthResult.Fail(AuthFailReason.EmailAlreadyExists));
        }

        // 이메일을 소금으로 비밀번호를 해시한다.
        string passwordHash = PasswordHasher.Hash(account.Password, account.Email);

        // 이메일의 키에 비밀번호 대신 해시를 저장한다.
        PlayerPrefs.SetString(key, passwordHash);

        // 디스크에 바로 기록한다.
        PlayerPrefs.Save();

        // 가입 성공을 알린다.
        return UniTask.FromResult(AuthResult.Success());
    }

    public UniTask<AuthResult> SignIn(Account account)
    {
        // 계정이 비어 있으면 처리할 수 없다.
        if (account == null)
        {
            throw new ArgumentNullException(nameof(account));
        }

        // 이메일의 키를 만든다.
        string key = GetKey(account.Email);

        // 저장된 이메일이 없으면 실패한다.
        if (!PlayerPrefs.HasKey(key))
        {
            return UniTask.FromResult(AuthResult.Fail(AuthFailReason.AccountNotFound));
        }

        // 들어온 비밀번호를 가입 때와 같은 방법으로 해시한다.
        string passwordHash = PasswordHasher.Hash(account.Password, account.Email);

        // 저장된 해시와 다르면 실패한다.
        string savedHash = PlayerPrefs.GetString(key, string.Empty);
        if (savedHash != passwordHash)
        {
            return UniTask.FromResult(AuthResult.Fail(AuthFailReason.WrongPassword));
        }

        // 로그인 성공을 알린다.
        return UniTask.FromResult(AuthResult.Success());
    }

    public void SignOut()
    {
        // 이 기기에는 로그인 상태를 따로 저장하지 않으므로 지울 것이 없다.
    }

    // 이메일마다 다른 PlayerPrefs 키를 만드는 유일한 곳.
    private static string GetKey(string email)
    {
        return KeyPrefix + email;
    }
}
