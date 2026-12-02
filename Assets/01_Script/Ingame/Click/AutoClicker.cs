using UnityEngine;


public class AutoClicker : MonoBehaviour
{
    [SerializeField] private float _interval = 1f;
    [SerializeField] private double _damage = 1;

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
        _capybara.Hit(_damage);
    }
}
