using UnityEngine;

// 피버 기획 값(FeverSpec) 하나를 담는 에셋
[CreateAssetMenu(fileName = "FeverSpec", menuName = "CapybaraClicker/Fever Spec")]
public class FeverSpecSO : ScriptableObject
{
    [SerializeField] private FeverSpec _spec = new FeverSpec();

    public FeverSpec Spec => _spec;
}
