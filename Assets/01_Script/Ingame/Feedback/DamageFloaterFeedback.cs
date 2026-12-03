using UnityEngine;

// 맞은 자리 근처에 대미지 숫자 프리팹을 생성해 띄우는 피드백
public class DamageFloaterFeedback : MonoBehaviour, IFeedback
{
    [Header("대미지 숫자 프리팹")]
    [SerializeField] private DamageFloater _damageFloaterPrefab;

    [Header("랜덤 위치 오프셋 (±값)")]
    [SerializeField] private float _offsetX = 0.3f;
    [SerializeField] private float _offsetY = 0.15f;

    private void Awake()
    {
        // 프리팹 칸이 비어 있으면 알린다
        if (_damageFloaterPrefab == null)
            Debug.LogError($"{name}: DamageFloaterPrefab이 비어 있습니다.", this);
    }

    public void PlayFeedback(ClickInfo clickInfo)
    {
        // 프리팹이 없으면 Awake에서 이미 알렸으므로 넘어간다
        if (_damageFloaterPrefab == null)
            return;

        // 맞은 자리에 작은 랜덤 오프셋을 더한다
        Vector2 offset = new Vector2(Random.Range(-_offsetX, _offsetX), Random.Range(-_offsetY, _offsetY));
        Vector2 spawnPosition = clickInfo.HitPosition + offset;

        // Show가 HitPosition으로 자리를 잡으므로 오프셋을 담은 ClickInfo를 새로 만든다
        ClickInfo floaterInfo = new ClickInfo(clickInfo.Damage, spawnPosition, clickInfo.ClickType);

        // 프리팹을 생성하고 대미지 숫자를 띄운다
        DamageFloater floater = Instantiate(_damageFloaterPrefab, spawnPosition, Quaternion.identity);
        floater.Show(floaterInfo);
    }
}
