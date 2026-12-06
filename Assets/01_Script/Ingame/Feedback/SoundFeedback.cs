using UnityEngine;

// 맞을 때마다 피치를 조금씩 바꿔 클릭 소리를 내는 피드백
[RequireComponent(typeof(AudioSource))]
public class SoundFeedback : MonoBehaviour, IFeedback
{
    [Header("피치 범위")]
    [SerializeField] private float _minPitch = 0.9f;
    [SerializeField] private float _maxPitch = 1.1f;

    private AudioSource _audioSource;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }

    public void PlayFeedback(ClickInfo clickInfo)
    {
        _audioSource.pitch = Random.Range(_minPitch, _maxPitch);
        _audioSource.PlayOneShot(_audioSource.clip);
    }
}
