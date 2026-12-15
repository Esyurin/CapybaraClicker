using UnityEngine;

public class AccountRequestTest : MonoBehaviour
{
    [SerializeField] private string _path = "/auth/register";
    [SerializeField] private string _email = "frog@example.com";
    [SerializeField] private string _password = "Frog1234!";

    private async void Start()
    {
        var result = new AccountRequest(_email, _password);
        string json = JsonUtility.ToJson(result);
        ServerResponse response = await ServerApi.PostAsync(_path, json);
        if (_path == "/auth/login")
        {
            Debug.Log($"login response: {response.StatusCode}");
            return;
        }

        Debug.Log($"{response.StatusCode}: {response.Body}");
    }
}
