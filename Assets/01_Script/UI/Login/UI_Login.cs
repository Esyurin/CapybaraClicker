using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 로그인 화면. 이메일·비밀번호 입력 칸과 안내 글, 로그인 버튼을 들고, 글자를 칠 때마다 틀린 곳을 알리며 버튼 누름을 받는다
public class UI_Login : MonoBehaviour
{
    // 로그인에 성공하면 불러올 씬 이름.
    private const string GameSceneName = "GameScene";

    // 비동기 로딩은 0.9에서 멈추고 씬 활성화를 기다린다.
    private const float LoadReadyProgress = 0.9f;

    // 처리 중 글의 앞부분. 뒤에 점이 0~3개 붙는다.
    private const string BusyBaseText = "불러오는 중";

    // 점이 하나씩 늘어나는 간격(초).
    private const float BusyDotInterval = 0.5f;

    // 점은 최대 3개까지 붙고, 그다음 0개로 돌아간다.
    private const int MaxBusyDots = 3;

    [Header("패널")]
    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private GameObject _loadingPanel;

    [Header("로딩")]
    [SerializeField] private Slider _progressSlider;
    [SerializeField] private TextMeshProUGUI _progressText;

    [Header("입력")]
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;

    [Header("글자")]
    [SerializeField] private TextMeshProUGUI _messageText;

    [Header("버튼")]
    [SerializeField] private Button _loginButton;

    [Header("처리 중")]
    [SerializeField] private GameObject _busyOverlay;
    [SerializeField] private TextMeshProUGUI _busyText;
    [SerializeField] private CanvasGroup _loginPanelGroup;

    // 로그인 버튼 한 번으로 가입과 로그인을 처리하는 유스케이스.
    private readonly LogInOrRegisterUseCase _logInOrRegisterUseCase = new LogInOrRegisterUseCase();

    // 글자를 칠 때마다 틀린 곳을 알려 줄 이메일·비밀번호 명세.
    private readonly ISpecification<string> _emailRule = new EmailSpecification();
    private readonly ISpecification<string> _passwordRule = new PasswordSpecification();

    // GameScene을 불러오는 중인지. 두 번 불러오지 않게 막는다.
    private bool _isLoading;

    // 돌고 있는 점 애니메이션. 돌지 않으면 null이다.
    private Coroutine _busyDotsRoutine;

    private void Start()
    {
        // 처음에는 안내 글을 비워 둔다
        _messageText.text = string.Empty;

        // 로그인 패널만 켜고 로딩 패널은 꺼 둔다
        _loginPanel.SetActive(true);
        _loadingPanel.SetActive(false);

        // 로그인 버튼을 누르면 OnLoginButtonClicked가 불리게 한다
        _loginButton.onClick.AddListener(OnLoginButtonClicked);

        // 두 칸에 글자를 칠 때마다 OnInputChanged가 불리게 한다
        _emailInput.onValueChanged.AddListener(OnInputChanged);
        _passwordInput.onValueChanged.AddListener(OnInputChanged);

        // 처음 상태로 안내 글과 버튼을 맞춘다
        RefreshValidation();
    }

    private void OnDestroy()
    {
        // 로그인 버튼 구독을 끊는다. 먼저 사라졌으면 넘어간다
        if (_loginButton != null)
            _loginButton.onClick.RemoveListener(OnLoginButtonClicked);

        // 두 입력 칸 구독을 끊는다. 먼저 사라졌으면 넘어간다
        if (_emailInput != null)
            _emailInput.onValueChanged.RemoveListener(OnInputChanged);
        if (_passwordInput != null)
            _passwordInput.onValueChanged.RemoveListener(OnInputChanged);
    }

    private void OnInputChanged(string _)
    {
        // 어느 칸이 바뀌든 두 칸을 모두 다시 확인한다
        RefreshValidation();
    }

    private void RefreshValidation()
    {
        // 불러오는 중에는 안내 글과 버튼을 건드리지 않는다
        if (_isLoading)
            return;

        string email = _emailInput.text;
        string password = _passwordInput.text;

        // 글자를 친 칸만 명세에 묻는다. 빈 칸은 아직 틀렸다고 알리지 않는다
        bool isEmailWrong = !string.IsNullOrEmpty(email) && !_emailRule.IsSatisfiedBy(email);
        bool isPasswordWrong = !string.IsNullOrEmpty(password) && !_passwordRule.IsSatisfiedBy(password);

        // 틀린 칸이 있으면 그 명세의 안내문을, 없으면 빈 글을 보인다
        if (isEmailWrong)
            _messageText.text = _emailRule.ErrorMessage;
        else if (isPasswordWrong)
            _messageText.text = _passwordRule.ErrorMessage;
        else
            _messageText.text = string.Empty;

        // 유스케이스가 실행할 수 있다고 할 때만 로그인 버튼을 누를 수 있게 한다
        _loginButton.interactable = _logInOrRegisterUseCase.CanExecute(email, password);
    }

    private async void OnLoginButtonClicked()
    {
        // 이미 GameScene을 불러오는 중이면 무시한다.
        if (_isLoading)
            return;

        // 답을 기다리는 동안 버튼을 다시 누르거나 입력 칸이 버튼을 다시 켜지 않게 한다.
        _isLoading = true;
        _loginButton.interactable = false;

        // 로그인 화면을 잠그고 처리 중 표시를 켠다.
        SetBusy(true);

        // 두 칸의 글자를 유스케이스에 넘겨 가입이나 로그인을 하고, 답을 기다린다.
        AuthResult result = await _logInOrRegisterUseCase.Execute(_emailInput.text, _passwordInput.text);

        // 기다리는 사이 Play를 멈추거나 씬이 바뀌어 화면이 사라졌으면 더 하지 않는다.
        if (this == null)
            return;

        // 실패하면 잠금을 풀고, 로그인 버튼을 다시 켜고, 이유를 안내 글에 보여 준다.
        if (!result.IsSuccess)
        {
            SetBusy(false);
            _isLoading = false;
            _loginButton.interactable = true;
            _messageText.text = GetFailMessage(result.FailReason);
            return;
        }

        // 성공하면 로그인한 이메일을 안내 글과 Console에 남긴다.
        string message = $"로그인 성공! {AccountManager.Instance.Email}";
        _messageText.text = message;
        Debug.Log(message);

        // GameScene을 열기 전에 서버에서 진행 데이터를 받는다. 실패하면 로그인 화면에 남는다.
        try
        {
            await PlayerDataManager.Instance.LoadAsync();
        }
        catch (InvalidOperationException exception)
        {
            Debug.LogWarning(exception.Message);

            // 기다리는 사이 Play를 멈추거나 화면이 사라졌으면 더 하지 않는다.
            if (this == null)
                return;

            // 잠금을 풀고 로그인 버튼을 다시 켜서 다시 시도할 수 있게 한다.
            SetBusy(false);
            _isLoading = false;
            _loginButton.interactable = true;
            _messageText.text = "진행 데이터를 불러오지 못했습니다.";
            return;
        }

        // 기다리는 사이 Play를 멈추거나 화면이 사라졌으면 더 하지 않는다.
        if (this == null)
            return;

        // 로그인 화면을 로딩 화면으로 바꾸고 GameScene을 불러온다.
        StartCoroutine(LoadGameSceneRoutine());
    }

    private IEnumerator LoadGameSceneRoutine()
    {
        // 불러오는 중으로 표시하고 로그인 버튼을 잠근다.
        _isLoading = true;
        _loginButton.interactable = false;

        // 로그인 패널을 끄고 로딩 패널을 켠다.
        _loginPanel.SetActive(false);
        _loadingPanel.SetActive(true);

        // 로딩 패널로 바뀌었으니 덮개를 끄고 점 애니메이션을 멈춘다.
        SetBusy(false);
        SetProgress(0f);

        // GameScene을 비동기로 불러오되, 100%를 보일 때까지 활성화를 미룬다.
        AsyncOperation operation = SceneManager.LoadSceneAsync(GameSceneName);
        operation.allowSceneActivation = false;

        // 불러오는 동안 매 프레임 진행률을 보인다.
        while (operation.progress < LoadReadyProgress)
        {
            SetProgress(operation.progress / LoadReadyProgress);
            yield return null;
        }

        // 다 불러왔으면 100%를 한 프레임 보이고 씬을 연다.
        SetProgress(1f);
        yield return null;
        operation.allowSceneActivation = true;
    }

    private void SetBusy(bool isBusy)
    {
        // 처리 중이면 덮개를 켜고, 아니면 끈다.
        _busyOverlay.SetActive(isBusy);

        // 처리 중에는 로그인 패널의 입력 칸·버튼·링크가 키보드 입력과 포커스도 받지 않게 한다.
        _loginPanelGroup.interactable = !isBusy;

        // 처리 중으로 바꾸면 점 애니메이션을 시작해 기억해 둔다.
        if (isBusy)
        {
            _busyDotsRoutine = StartCoroutine(BusyDotsRoutine());
            return;
        }

        // 처리 중을 풀면 돌던 점 애니메이션을 멈추고 비운다.
        StopCoroutine(_busyDotsRoutine);
        _busyDotsRoutine = null;
    }

    private IEnumerator BusyDotsRoutine()
    {
        // 점 0개부터 시작한다.
        int dotCount = 0;

        while (true)
        {
            // 「불러오는 중..」처럼 기준 글 뒤에 지금 개수만큼 점을 붙인다.
            _busyText.text = BusyBaseText + new string('.', dotCount);

            // 시간 배율과 상관없이 실제 시간으로 기다린다.
            yield return new WaitForSecondsRealtime(BusyDotInterval);

            // 점을 하나 늘리고, 최대 개수를 넘으면 0개로 돌린다.
            dotCount = dotCount >= MaxBusyDots ? 0 : dotCount + 1;
        }
    }

    private void SetProgress(float progress)
    {
        // 슬라이더와 「72%」 같은 글자에 진행률을 적는다.
        _progressSlider.value = progress;
        _progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
    }

    private static string GetFailMessage(AuthFailReason? reason)
    {
        // 실패 이유마다 한국어 안내 글을 고른다.
        switch (reason)
        {
            case AuthFailReason.EmailAlreadyExists:
                return "이미 가입된 이메일입니다.";
            case AuthFailReason.AccountNotFound:
                return "가입되지 않은 계정입니다.";
            case AuthFailReason.WrongPassword:
                return "비밀번호가 맞지 않습니다.";
            case AuthFailReason.InvalidCredentials:
                return "이메일 또는 비밀번호가 맞지 않습니다.";
            case AuthFailReason.ServerUnreachable:
                return "서버에 연결할 수 없습니다.";
            default:
                return "로그인에 실패했습니다.";
        }
    }
}
