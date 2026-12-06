using System;
using System.Collections.Generic;
using UnityEngine;

// 기획 테이블로 업그레이드 다섯 종류를 만들어 들고, 레벨이 오르면 OnUpgradeChanged로 알리는 싱글톤
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    [SerializeField] private UpgradeSpecTableSO _specTable;

    private readonly Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();

    public event Action<Upgrade> OnUpgradeChanged;

    protected override void OnAwake()
    {
        // 테이블이 비어 있으면 만들 수 없다
        if (_specTable == null)
            throw new InvalidOperationException($"{name}: UpgradeSpecTable이 비어 있습니다.");

        // 줄마다 레벨 0의 업그레이드를 만들고, 겹친 종류를 모은다
        List<UpgradeType> duplicated = new List<UpgradeType>();
        foreach (UpgradeSpec spec in _specTable.Specs)
        {
            if (_upgrades.ContainsKey(spec.Type))
            {
                duplicated.Add(spec.Type);
                continue;
            }

            _upgrades.Add(spec.Type, new Upgrade(spec, 0));
        }

        // 테이블에 없는 종류를 모은다
        List<UpgradeType> missing = new List<UpgradeType>();
        foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
        {
            if (!_upgrades.ContainsKey(type))
                missing.Add(type);
        }

        // 빠졌거나 겹친 종류가 있으면 알린다
        if (missing.Count > 0 || duplicated.Count > 0)
            throw new InvalidOperationException($"{_specTable.name}: 업그레이드 종류마다 한 줄씩 있어야 합니다. 빠진 종류: [{string.Join(", ", missing)}], 겹친 종류: [{string.Join(", ", duplicated)}]");
    }

    public Upgrade Get(UpgradeType type)
    {
        // 해당 종류의 업그레이드를 돌려준다
        return _upgrades[type];
    }

    public bool TryLevelUp(UpgradeType type)
    {
        // 최대 레벨이라 오르지 않았으면 알리지 않는다
        Upgrade upgrade = Get(type);
        if (!upgrade.TryLevelUp())
            return false;

        // 레벨이 올랐음을 알린다
        OnUpgradeChanged?.Invoke(upgrade);
        return true;
    }
}
