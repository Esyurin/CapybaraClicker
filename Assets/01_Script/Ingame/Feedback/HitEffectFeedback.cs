using UnityEngine;

// 맞은 자리에 타격 이펙트 프리팹을 생성하고 재생이 끝나면 지우는 피드백
public class HitEffectFeedback : MonoBehaviour, IFeedback
{
    [Header("타격 이펙트 프리팹")]
    [SerializeField] private GameObject _hitEffectPrefab;

    [Header("이펙트를 지우기까지 걸리는 시간(초)")]
    [SerializeField] private float _lifetime = 1.5f;

    private void Awake()
    {
        // 프리팹 칸이 비어 있으면 알린다
        if (_hitEffectPrefab == null)
            Debug.LogError($"{name}: HitEffectPrefab이 비어 있습니다.", this);
    }

    public void PlayFeedback(ClickInfo clickInfo)
    {
        // 프리팹이 없으면 Awake에서 이미 알렸으므로 넘어간다
        if (_hitEffectPrefab == null)
            return;

        // 맞은 자리에 이펙트를 생성한다 (Play On Awake로 바로 재생된다)
        GameObject effect = Instantiate(_hitEffectPrefab, clickInfo.HitPosition, Quaternion.identity);

        // 재생이 끝날 즈음 이펙트를 지운다
        Destroy(effect, _lifetime);
    }
}
