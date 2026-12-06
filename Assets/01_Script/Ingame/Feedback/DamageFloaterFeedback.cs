using UnityEngine;
using UnityEngine.Pool;

// 맞은 자리 근처에 대미지 숫자를 풀에서 꺼내 띄우는 피드백
public class DamageFloaterFeedback : MonoBehaviour, IFeedback
{
    [Header("대미지 숫자 프리팹")]
    [SerializeField] private DamageFloater _damageFloaterPrefab;

    [Header("랜덤 위치 오프셋 (±값)")]
    [SerializeField] private float _offsetX = 0.3f;
    [SerializeField] private float _offsetY = 0.15f;

    [Header("풀 크기")]
    [SerializeField] private int _defaultCapacity = 10;
    [SerializeField] private int _maxSize = 50;

    private ObjectPool<DamageFloater> _pool;

    private void Awake()
    {
        // 프리팹 칸이 비어 있으면 알린다
        if (_damageFloaterPrefab == null)
        {
            Debug.LogError($"{name}: DamageFloaterPrefab이 비어 있습니다.", this);
            return;
        }

        // 대미지 숫자 풀을 만든다
        _pool = new ObjectPool<DamageFloater>(
            CreateFloater,
            floater => floater.gameObject.SetActive(true),
            floater => floater.gameObject.SetActive(false),
            DestroyFloater,
            true,
            _defaultCapacity,
            _maxSize);
    }

    private void OnDestroy()
    {
        // 풀에 남아 있는 대미지 숫자를 지운다
        _pool?.Clear();
    }

    public void PlayFeedback(ClickInfo clickInfo)
    {
        // 프리팹이 없으면 Awake에서 이미 알렸으므로 넘어간다
        if (_pool == null)
            return;

        // 맞은 자리에 작은 랜덤 오프셋을 더한다
        Vector2 offset = new Vector2(Random.Range(-_offsetX, _offsetX), Random.Range(-_offsetY, _offsetY));
        Vector2 spawnPosition = clickInfo.HitPosition + offset;

        // Show가 HitPosition으로 자리를 잡으므로 오프셋을 담은 ClickInfo를 새로 만든다
        ClickInfo floaterInfo = new ClickInfo(clickInfo.Damage, spawnPosition, clickInfo.ClickType);

        // 풀에서 꺼내 대미지 숫자를 띄운다 (끝나면 DamageFloater가 풀로 돌아온다)
        DamageFloater floater = _pool.Get();
        floater.Show(floaterInfo);
    }

    private DamageFloater CreateFloater()
    {
        // 새 대미지 숫자를 만들고 돌아올 풀을 알려 준다
        DamageFloater floater = Instantiate(_damageFloaterPrefab);
        floater.SetPool(_pool);
        return floater;
    }

    private static void DestroyFloater(DamageFloater floater)
    {
        // 씬이 내려가며 이미 지워졌으면 넘어간다
        if (floater == null)
            return;

        // 풀이 버리는 대미지 숫자를 지운다
        Destroy(floater.gameObject);
    }
}
