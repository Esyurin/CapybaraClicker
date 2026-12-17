using System;

// 로그인 API 응답 본문({"email", "access_token"})을 JsonUtility로 읽기 위한 데이터 상자
[Serializable]
public class LoginResponse
{
    public string email;
    public string access_token;
}
