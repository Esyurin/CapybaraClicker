using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 로그인 화면. 이메일·비밀번호 입력 칸과 안내 글, 로그인 버튼을 들고 버튼 누름을 받는다
public class UI_Login : MonoBehaviour
{
    [Header("입력")]
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;

    [Header("글자")]
    [SerializeField] private TextMeshProUGUI _messageText;

    [Header("버튼")]
    [SerializeField] private Button _loginButton;

    private void Start()
    {
        // 처음에는 안내 글을 비워 둔다
        _messageText.text = string.Empty;

        // 로그인 버튼을 누르면 OnLoginButtonClicked가 불리게 한다
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
    }

    private void OnDestroy()
    {
        // 버튼이 먼저 사라졌으면 넘어간다
        if (_loginButton == null)
            return;

        // 로그인 버튼 구독을 끊는다
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
    }

    private void OnLoginButtonClicked()
    {
        // 로그인 처리는 나중에 만든다
    }
}
