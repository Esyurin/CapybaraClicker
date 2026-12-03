using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundFeedback : MonoBehaviour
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
