using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

// 맞은 자리에 대미지 숫자를 튀어나오게 띄우고, 위로 올리며 흐리게 한 뒤 풀로 돌려보내는(풀이 없으면 지우는) 컴포넌트
public class DamageFloater : MonoBehaviour
{
    [Header("글자")]
    [SerializeField] private TextMeshPro _damageText;

    [Header("클릭 종류별 모양")]
    [SerializeField] private Color _manualColor = Color.white;
    [SerializeField] private float _manualScale = 1f;
    [SerializeField] private Color _autoColor = new Color(0.53f, 0.81f, 0.98f);
    [SerializeField] private float _autoScale = 0.85f;

    [Header("튀어나오기")]
    [SerializeField] private float _popStartScale = 0.3f;
    [SerializeField] private float _popDuration = 0.2f;

    [Header("떠오르기")]
    [SerializeField] private float _riseDistance = 1f;
    [SerializeField] private float _riseDuration = 0.8f;

    [Header("흐려지기")]
    [SerializeField] private float _fadeDelay = 0.4f;
    [SerializeField] private float _fadeDuration = 0.4f;

    private Sequence _sequence;
    private IObjectPool<DamageFloater> _pool;

    private void Awake()
    {
        // 글자 칸이 비어 있으면 알린다
        if (_damageText == null)
            Debug.LogError($"{name}: DamageText가 비어 있습니다.", this);
    }

    private void OnDestroy()
    {
        // 오브젝트가 먼저 사라지면 남은 Tween을 끊는다
        _sequence?.Kill();
    }

    public void SetPool(IObjectPool<DamageFloater> pool)
    {
        // 연출이 끝나면 돌아갈 풀을 기억한다
        _pool = pool;
    }

    public void Show(ClickInfo clickInfo)
    {
        if (_damageText == null)
            return;

        // 이전 연출이 있으면 끊는다
        _sequence?.Kill();

        // 맞은 자리로 옮기고 대미지를 적는다
        Vector3 startPosition = new Vector3(clickInfo.HitPosition.x, clickInfo.HitPosition.y, transform.position.z);
        transform.position = startPosition;
        _damageText.text = "+" + clickInfo.Damage.ToFormattedString();

        // 클릭 종류에 맞는 색과 크기를 고른다
        bool isManual = clickInfo.ClickType == ClickType.Manual;
        _damageText.color = isManual ? _manualColor : _autoColor;
        Vector3 targetScale = Vector3.one * (isManual ? _manualScale : _autoScale);
        transform.localScale = targetScale * _popStartScale;

        // 튀어나오기, 떠오르기, 흐려지기를 한 Sequence로 묶는다
        _sequence = DOTween.Sequence()
            .Insert(0f, transform.DOScale(targetScale, _popDuration).SetEase(Ease.OutBack))
            .Insert(0f, transform.DOMoveY(startPosition.y + _riseDistance, _riseDuration))
            .Insert(_fadeDelay, DOTween.ToAlpha(() => _damageText.color, color => _damageText.color = color, 0f, _fadeDuration))
            .OnComplete(Finish);
    }

    private void Finish()
    {
        // 풀에서 나왔으면 풀로 돌려보내고, 아니면 지운다
        if (_pool != null)
            _pool.Release(this);
        else
            Destroy(gameObject);
    }
}
