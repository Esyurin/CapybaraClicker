using System;
using UnityEngine;

// 피버 기획 값 다섯 개. Inspector에서 넣고 코드에서는 읽기만 한다
[Serializable]
public class FeverSpec
{
    [SerializeField, Min(1)] private int _requiredClickCount = 50;
    [SerializeField, Min(1f)] private float _multiplier = 3f;
    [SerializeField, Min(0f)] private float _durationSeconds = 10f;
    [SerializeField, Min(0f)] private float _decayDelaySeconds = 1f;
    [SerializeField, Min(0f)] private float _decayPerSecond = 10f;

    public int RequiredClickCount => _requiredClickCount;
    public float Multiplier => _multiplier;
    public float DurationSeconds => _durationSeconds;
    public float DecayDelaySeconds => _decayDelaySeconds;
    public float DecayPerSecond => _decayPerSecond;
}
