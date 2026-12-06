using System.Collections.Generic;
using UnityEngine;

// 업그레이드 기획 값(UpgradeSpec) 목록을 담는 테이블 에셋
[CreateAssetMenu(fileName = "UpgradeSpecTable", menuName = "CapybaraClicker/Upgrade Spec Table")]
public class UpgradeSpecTableSO : ScriptableObject
{
    [SerializeField] private List<UpgradeSpec> _specs = new List<UpgradeSpec>();

    public IReadOnlyList<UpgradeSpec> Specs => _specs;
}
