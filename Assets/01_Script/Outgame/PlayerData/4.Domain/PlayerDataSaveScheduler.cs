// 진행 데이터의 미저장 변경을 기록하고, 정해 둔 시간 규칙(젬 변경은 바로, 실패하면 다시 기다렸다 저장)에 따라 지금 서버 저장을 시작해야 하는지 판단하는 클래스. 앱이 백그라운드로 가거나 꺼질 때는 저장 중이어도 바로 보낼 수 있다
public class PlayerDataSaveScheduler
{
    // 미저장 변경이 처음 생긴 때부터 저장까지 기다리는 시간(초)
    public const double SaveIntervalSeconds = 3;

    // 미저장 변경이 처음 생긴 시각(초). 미저장 변경이 없으면 null이다
    private double? _firstChangedAt;

    // 보내고 응답을 기다리는 저장 요청 수. 백그라운드 전환·종료 때만 1을 넘을 수 있다
    private int _savingCount;

    // 시간과 상관없이 바로 저장해야 하는 변경(젬)이 있는지
    private bool _isImmediateSaveRequested;

    // 아직 서버에 보내지 않은 변경이 있는지
    public bool HasPendingChanges => _firstChangedAt.HasValue;

    public void MarkChanged(double now)
    {
        // 이미 미저장 변경이 있으면 대기 시작점을 늦추지 않는다
        if (_firstChangedAt.HasValue)
            return;

        // 받은 시각을 미저장 변경이 처음 생긴 시각으로 기록한다
        _firstChangedAt = now;
    }

    public void MarkCurrencyChanged(CurrencyType type, double now)
    {
        // 받은 시각으로 미저장 변경을 기록한다
        MarkChanged(now);

        // 젬이 바뀌었으면 바로 저장하도록 요청한다
        if (type == CurrencyType.Gem)
            _isImmediateSaveRequested = true;
    }

    public bool ShouldStartSave(double now)
    {
        // 응답을 기다리는 요청이 하나라도 있으면 새 저장을 시작하지 않는다
        if (_savingCount > 0)
            return false;

        // 미저장 변경이 없으면 저장하지 않는다
        if (!_firstChangedAt.HasValue)
            return false;

        // 바로 저장해야 하는 변경이 있으면 시간과 상관없이 저장한다
        if (_isImmediateSaveRequested)
            return true;

        // 처음 변경된 때부터 저장 대기 시간 이상 지났으면 저장한다
        return now - _firstChangedAt.Value >= SaveIntervalSeconds;
    }

    public void OnSaveStarted()
    {
        // 이번 저장에 담길 변경이므로 미저장 기록을 지운다
        _firstChangedAt = null;

        // 이번 저장에 젬 변경도 담기므로 즉시 저장 요청을 끈다
        _isImmediateSaveRequested = false;

        // 응답을 기다리는 요청 수를 하나 늘린다
        _savingCount++;
    }

    public void OnSaveCompleted(bool isSuccess, double now)
    {
        // 응답을 기다리는 요청 수를 하나 줄인다
        _savingCount--;

        // 성공이면 끝낸다. 요청 중에 기록된 미저장 변경은 그대로 둔다
        if (isSuccess)
            return;

        // 실패한 저장에 담겼던 변경을 미저장으로 되돌린다. 요청 중 기록이 있으면 더 이른 그 시각을 유지한다
        MarkChanged(now);
    }
}
