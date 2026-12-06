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

        // 대미지만큼 골드를 더한다
        CurrencyManager.Instance.Add(new Currency(CurrencyType.Gold, clickInfo.Damage));

        _feedbackContainer.PlayAll(clickInfo);
    }
}
