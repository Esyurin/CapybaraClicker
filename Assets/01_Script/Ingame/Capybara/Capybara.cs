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

        CurrencyManager.Instance.Add(CurrencyType.Gold, clickInfo.Damage);

        _feedbackContainer.PlayAll(clickInfo);
    }
}
