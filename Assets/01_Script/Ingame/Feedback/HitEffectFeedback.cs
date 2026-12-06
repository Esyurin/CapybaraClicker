using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

// 맞은 자리에 타격 이펙트를 풀에서 꺼내 재생하고, 끝나면 풀로 돌려보내는 피드백
public class HitEffectFeedback : MonoBehaviour, IFeedback
{
    [Header("타격 이펙트 프리팹 (루트에 ParticleSystem)")]
    [SerializeField] private GameObject _hitEffectPrefab;

    [Header("이펙트를 풀로 돌려보내기까지 걸리는 시간(초)")]
    [SerializeField] private float _lifetime = 1.5f;

    [Header("풀 크기")]
    [SerializeField] private int _defaultCapacity = 10;
    [SerializeField] private int _maxSize = 30;

    private ObjectPool<ParticleSystem> _pool;
    private WaitForSeconds _releaseDelay;

    private void Awake()
    {
        // 프리팹 칸이 비어 있으면 알린다
        if (_hitEffectPrefab == null)
        {
            Debug.LogError($"{name}: HitEffectPrefab이 비어 있습니다.", this);
            return;
        }

        // 프리팹 루트에 ParticleSystem이 없으면 다시 재생할 수 없으므로 알린다
        if (!_hitEffectPrefab.TryGetComponent(out ParticleSystem _))
        {
            Debug.LogError($"{name}: HitEffectPrefab 루트에 ParticleSystem이 없습니다.", this);
            return;
        }

        // 돌려보낼 때까지 기다릴 시간을 한 번 만들어 둔다
        _releaseDelay = new WaitForSeconds(_lifetime);

        // 이펙트 풀을 만든다 (꺼낼 때는 위치를 옮긴 뒤 켜야 하므로 켜기는 PlayFeedback에서 한다)
        _pool = new ObjectPool<ParticleSystem>(
            CreateEffect,
            null,
            effect => effect.gameObject.SetActive(false),
            DestroyEffect,
            true,
            _defaultCapacity,
            _maxSize);
    }

    private void OnDestroy()
    {
        // 풀에 남아 있는 이펙트를 지운다
        _pool?.Clear();
    }

    public void PlayFeedback(ClickInfo clickInfo)
    {
        // 프리팹이 없거나 잘못됐으면 Awake에서 이미 알렸으므로 넘어간다
        if (_pool == null)
            return;

        // 풀에서 꺼내 맞은 자리로 옮긴 뒤 켠다
        ParticleSystem effect = _pool.Get();
        effect.transform.position = clickInfo.HitPosition;
        effect.gameObject.SetActive(true);

        // 남은 입자를 지우고 자식 파티클까지 처음부터 다시 재생한다
        effect.Clear(true);
        effect.Play(true);

        // 재생이 끝날 즈음 풀로 돌려보낸다
        StartCoroutine(ReleaseAfterDelay(effect));
    }

    private ParticleSystem CreateEffect()
    {
        // 새 이펙트를 꺼진 상태로 만든다
        GameObject effectObject = Instantiate(_hitEffectPrefab);
        effectObject.SetActive(false);
        return effectObject.GetComponent<ParticleSystem>();
    }

    private static void DestroyEffect(ParticleSystem effect)
    {
        // 씬이 내려가며 이미 지워졌으면 넘어간다
        if (effect == null)
            return;

        // 풀이 버리는 이펙트를 지운다
        Destroy(effect.gameObject);
    }

    private IEnumerator ReleaseAfterDelay(ParticleSystem effect)
    {
        // 정해진 시간을 기다린 뒤 풀로 돌려보낸다
        yield return _releaseDelay;
        _pool.Release(effect);
    }
}
