using DG.Tweening;
using UnityEngine;

public class Capybara : MonoBehaviour
{
    private FeedbackContainer _feedbackContainer;

    private void Awake()
    {
        _feedbackContainer = GetComponent<FeedbackContainer>();
    }


    public void Hit(double damage)
    {
        if (damage <= 0)
            return;

        GameManager.Instance.AddGold(damage);

        _feedbackContainer.PlayAll();
    }
}
