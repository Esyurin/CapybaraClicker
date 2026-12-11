using Cysharp.Threading.Tasks;
using UnityEngine.Networking;

// 게임 서버에 요청을 보내고 응답을 돌려주는 정적 클래스. 서버를 부르는 코드는 모두 이곳을 거친다
public static class ServerApi
{
    // 내 컴퓨터에서 켠 게임 서버의 주소
    private const string BaseUrl = "http://127.0.0.1:8000";

    // GET 요청을 보내고, 답이 오면 상태 코드와 본문을 돌려준다
    public static async UniTask<ServerResponse> GetAsync(string path)
    {
        // 주소로 GET 요청을 만든다. using이 끝나면 요청이 잡고 있던 메모리를 돌려준다
        using (UnityWebRequest request = UnityWebRequest.Get(BaseUrl + path))
        {

            try
            {
                // 요청을 보내고 답이 올 때까지 기다린다. 그동안 게임은 멈추지 않는다
                await request.SendWebRequest();
            }
            catch (UnityWebRequestException)
            {
                // 실패 상태 코드(404 등)를 받거나 서버에 닿지 못하면 예외가 난다
                // 어느 쪽인지는 아래의 상태 코드로 가른다
            }

            // 상태 코드와 본문을 돌려준다. 서버에 닿지 못했으면 상태 코드가 0이다
            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }
}
