using UnityEngine;

namespace Ingame.Capybara
{
    public class Capybara : MonoBehaviour
    {
        public void Hit(double damage)
        {
            Debug.Log($"카피바라를 때렸다! 대미지: {damage}");
        }
    }
}
