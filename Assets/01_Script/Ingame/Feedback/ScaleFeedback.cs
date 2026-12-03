using System;
using DG.Tweening;
using UnityEngine;

public class ScaleFeedback : MonoBehaviour, IFeedback
{
    [Header("움찔 (DOPunchScale)")]
    [SerializeField] private float _punchScale = 0.2f;
    [SerializeField] private float _punchDuration = 0.15f;
    [SerializeField] private int _punchVibrato = 5;
    [SerializeField] private float _punchElasticity = 0.5f;

    private Vector3 _originalScale;

    private void Awake()
    {
        _originalScale = transform.localScale;
    }

    public void PlayFeedback(ClickInfo clickInfo)
    {
        transform.DOKill();
        transform.localScale = _originalScale;
        transform.DOPunchScale(Vector3.one * _punchScale, _punchDuration, _punchVibrato, _punchElasticity);
    }
}
