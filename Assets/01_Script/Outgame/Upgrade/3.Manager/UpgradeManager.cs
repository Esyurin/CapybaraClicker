using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 기획 테이블과 저장된 레벨로 업그레이드 다섯 종류를 만들어 들고, 바깥에는 읽기 전용으로만 내보내며, 레벨이 오르면 저장한 뒤 OnUpgradeChanged로 알리고, 업그레이드 효과로 클릭·자동 파워를 계산하는 싱글톤
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private UpgradeSpecTableSO _specTable;

    private readonly Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();

    private IUpgradeRepository _repository;

    public event Action<IReadOnlyUpgrade> OnUpgradeChanged;

    public double ClickPower => CalculateClickPower();
    public double AutoPower => CalculateAutoPower();

    protected override void OnAwake()
    {
        // 로그인한 이메일이 없으면 경고를 남기고 로그인 화면으로 돌아간다
        string email = AccountManager.Instance != null ? AccountManager.Instance.Email : null;
        if (string.IsNullOrEmpty(email))
        {
            Debug.LogWarning($"{name}: 로그인한 이메일이 없어 {LoginSceneName}을 엽니다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 로그인할 때 서버에서 받아 둔 진행 데이터 저장소를 쓴다
        _repository = PlayerDataManager.Instance.UpgradeRepository;

        // 저장된 레벨로 업그레이드를 만든다
        LoadUpgrades();
    }

    public IReadOnlyUpgrade Get(UpgradeType type)
    {
        // 해당 종류의 업그레이드를 읽기 전용으로 돌려준다
        return _upgrades[type];
    }

    public bool TryLevelUp(UpgradeType type)
    {
        // 최대 레벨이라 오르지 않았으면 저장하지도 알리지도 않는다
        Upgrade upgrade = _upgrades[type];
        if (!upgrade.TryLevelUp())
            return false;

        // 오른 레벨을 저장한 뒤 알린다
        _repository.SaveLevel(type, upgrade.Level);
        OnUpgradeChanged?.Invoke(upgrade);
        return true;
    }

    private double CalculateClickPower()
    {
        // 귤 간식은 더하고, 온천 힐링과 황금 카피바라는 퍼센트로 곱한다
        double flat = 1 + _upgrades[UpgradeType.ClickFlat].Effect;
        double percent = 1 + _upgrades[UpgradeType.ClickPercent].Effect / 100;
        double allPercent = 1 + _upgrades[UpgradeType.AllPercent].Effect / 100;
        return flat * percent * allPercent;
    }

    private double CalculateAutoPower()
    {
        // 오리 친구는 더하고, 카피바라 모자와 황금 카피바라는 퍼센트로 곱한다
        double flat = 1 + _upgrades[UpgradeType.AutoFlat].Effect;
        double percent = 1 + _upgrades[UpgradeType.AutoPercent].Effect / 100;
        double allPercent = 1 + _upgrades[UpgradeType.AllPercent].Effect / 100;
        return flat * percent * allPercent;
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
