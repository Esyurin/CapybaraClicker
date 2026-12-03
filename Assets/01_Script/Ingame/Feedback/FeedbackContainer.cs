using UnityEngine;

public class FeedbackContainer : MonoBehaviour
{
    private IFeedback[] _feedbacks;

    private void Awake()
    {
        _feedbacks = GetComponentsInChildren<IFeedback>();
    }

    public void PlayAll(ClickInfo clickInfo)
    {
        foreach (IFeedback feedback in _feedbacks)
            feedback.PlayFeedback(clickInfo);
    }
}
