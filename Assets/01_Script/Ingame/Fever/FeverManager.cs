using System;
using UnityEngine;

// 기획 값으로 피버 상태를 만들어 들고, 수동 타격과 매 프레임 게임 시간을 넘기며, 바뀌면 OnFeverChanged로 알리는 싱글톤
public class FeverManager : SingletonBehaviour<FeverManager>
{
    [SerializeField] private FeverSpecSO _specAsset;

    private Fever _fever;

    public event Action OnFeverChanged;

    public float Gauge => _fever.Gauge;
    public float GaugeRatio => _fever.GaugeRatio;
    public bool IsFeverActive => _fever.IsActive;
    public float Multiplier => _fever.Multiplier;

    protected override void OnAwake()
    {
        // 기획 값 에셋이 비어 있으면 만들 수 없다
        if (_specAsset == null)
            throw new InvalidOperationException($"{name}: FeverSpec 에셋이 비어 있습니다.");

        // 에셋의 기획 값으로 게이지 0, 피버 아님 상태를 만든다
        _fever = new Fever(_specAsset.Spec);
    }

    private void Update()
    {
        // 이번 프레임의 게임 시간만큼 진행하고, 바뀌지 않았으면 알리지 않는다(ADR-003)
        if (!_fever.Advance(Time.deltaTime))
            return;

        // 바뀐 상태를 알린다
        OnFeverChanged?.Invoke();
    }

    public void RegisterManualHit()
    {
        // 수동 타격을 등록하고, 바뀌지 않았으면 알리지 않는다
        if (!_fever.RegisterManualHit())
            return;

        // 바뀐 상태를 알린다
        OnFeverChanged?.Invoke();
    }
}
