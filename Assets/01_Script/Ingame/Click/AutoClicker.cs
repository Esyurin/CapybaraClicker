using UnityEngine;


public class AutoClicker : MonoBehaviour
{
    [SerializeField] private float _interval = 1f;

    private Capybara _capybara;
    private float _elapsed;

    private void Awake()
    {
        _capybara = FindAnyObjectByType<Capybara>();
    }

    private void Update()
    {
        if (_capybara == null)
            return;

        _elapsed += Time.deltaTime;

        if (_elapsed < _interval)
            return;

        _elapsed = 0f;

        // 자동 파워, 카피바라 위치, 자동 클릭으로 ClickInfo를 만든다
        ClickInfo clickInfo = new ClickInfo(UpgradeManager.Instance.AutoPower, _capybara.transform.position, ClickType.Auto);
        _capybara.Hit(clickInfo);
    }
}
