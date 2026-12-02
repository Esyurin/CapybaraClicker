using UnityEngine;

public abstract class SingletonBehaviour<T> : MonoBehaviour where T : SingletonBehaviour<T>
{
    private static T _instance;

    public static T Instance => _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = (T)this;

        OnAwake();
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    protected virtual void OnAwake()
    {
    }
}
