using DG.Tweening;
using UnityEngine;

public class Capybara : MonoBehaviour
{
    private FeedbackContainer _feedbackContainer;

    private void Awake()
    {
        _feedbackContainer = GetComponent<FeedbackContainer>();
    }


    public void Hit(ClickInfo clickInfo)
    {
        if (clickInfo.Damage <= 0)
            return;

        GameManager.Instance.AddGold(clickInfo.Damage);

        _feedbackContainer.PlayAll(clickInfo);
    }
}
