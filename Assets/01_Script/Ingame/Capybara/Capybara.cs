using UnityEngine;

public class Capybara : MonoBehaviour
{
    public void Hit(double damage)
    {
        if (damage <= 0)
            return;

        GameManager.Instance.AddGold(damage);
    }
}
