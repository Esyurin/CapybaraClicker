using NUnit.Framework;

public class ServerAuthServiceTests
{
    [Test]
    public void 가입에_200이_오면_성공이다()
    {
        AuthResult result = ServerAuthService.ToSignUpResult(200);
        Assert.IsTrue(result.IsSuccess);
        Assert.IsNull(result.FailReason);
    }

    [Test]
    public void 가입에_400이_오면_이미_가입된_이메일이다()
    {
        AuthResult result = ServerAuthService.ToSignUpResult(400);
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(AuthFailReason.EmailAlreadyExists, result.FailReason);
    }

    [TestCase(0), TestCase(401), TestCase(422), TestCase(500)]
    public void 가입에_그_밖의_코드가_오면_서버_연결_실패다(long statusCode)
    {
        AuthResult result = ServerAuthService.ToSignUpResult(statusCode);
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(AuthFailReason.ServerUnreachable, result.FailReason);
    }

    [Test]
    public void 로그인에_200이_오면_성공이다()
    {
        AuthResult result = ServerAuthService.ToSignInResult(200);
        Assert.IsTrue(result.IsSuccess);
        Assert.IsNull(result.FailReason);
    }

    [Test]
    public void 로그인에_401이_오면_이메일_또는_비밀번호_불일치다()
    {
        AuthResult result = ServerAuthService.ToSignInResult(401);
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(AuthFailReason.InvalidCredentials, result.FailReason);
    }

    [TestCase(0), TestCase(400), TestCase(422), TestCase(500)]
    public void 로그인에_그_밖의_코드가_오면_서버_연결_실패다(long statusCode)
    {
        AuthResult result = ServerAuthService.ToSignInResult(statusCode);
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(AuthFailReason.ServerUnreachable, result.FailReason);
    }
}
