// 게임 서버가 돌려준 상태 코드와 본문을 담는 클래스
public class ServerResponse
{
    // HTTP 상태 코드. 서버에 닿지 못했으면 0이다
    public long StatusCode { get; }

    // 응답 본문(JSON 글자)
    public string Body { get; }

    // 200번대면 성공이다
    public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;

    public ServerResponse(long statusCode, string body)
    {
        StatusCode = statusCode;
        Body = body;
    }
}
