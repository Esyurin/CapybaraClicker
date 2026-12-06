using System;
using System.Collections.Generic;
using UnityEngine;

// 기획 테이블과 저장된 레벨로 업그레이드 다섯 종류를 만들어 들고, 레벨이 오르면 저장한 뒤 OnUpgradeChanged로 알리는 싱글톤
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    [SerializeField] private UpgradeSpecTableSO _specTable;

    private readonly Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();

    private IUpgradeRepository _repository;

    public event Action<Upgrade> OnUpgradeChanged;

    protected override void OnAwake()
    {
        // 저장소를 만든다
        _repository = new PlayerPrefsUpgradeRepository();

        // 저장된 레벨로 업그레이드를 만든다
        LoadUpgrades();
    }

    public Upgrade Get(UpgradeType type)
    {
        // 해당 종류의 업그레이드를 돌려준다
        return _upgrades[type];
    }

    public bool TryLevelUp(UpgradeType type)
    {
        // 최대 레벨이라 오르지 않았으면 저장하지도 알리지도 않는다
        Upgrade upgrade = Get(type);
        if (!upgrade.TryLevelUp())
            return false;

        // 오른 레벨을 저장한 뒤 알린다
        _repository.SaveLevel(type, upgrade.Level);
        OnUpgradeChanged?.Invoke(upgrade);
        return true;
    }

    private void LoadUpgrades()
    {
        // 테이블이 비어 있으면 만들 수 없다
        if (_specTable == null)
            throw new InvalidOperationException($"{name}: UpgradeSpecTable이 비어 있습니다.");

        // 줄마다 저장된 레벨로 업그레이드를 만들고, 겹친 종류를 모은다
        List<UpgradeType> duplicated = new List<UpgradeType>();
        foreach (UpgradeSpec spec in _specTable.Specs)
        {
            if (_upgrades.ContainsKey(spec.Type))
            {
                duplicated.Add(spec.Type);
                continue;
            }

            // 기획에서 최대 레벨이 줄었으면 저장된 레벨을 최대 레벨로 맞춘다
            int level = Math.Min(_repository.LoadLevel(spec.Type), spec.MaxLevel);
            _upgrades.Add(spec.Type, new Upgrade(spec, level));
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
}
