using NUnit.Framework;

// 진행 데이터 저장 스케줄러가 미저장 변경을 3초 규칙과 저장 중 상태에 맞춰 판단하는지 확인하는 테스트.
public class PlayerDataSaveSchedulerTests
{
    [Test]
    public void 변경이_없으면_저장하지_않는다()
    {
        // 준비: 아무 변경도 없는 스케줄러를 만든다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();

        // 실행과 확인: 언제 물어도 저장할 때가 아니어야 한다.
        Assert.That(scheduler.ShouldStartSave(0), Is.False);
        Assert.That(scheduler.ShouldStartSave(10), Is.False);
    }

    [Test]
    public void 변경_뒤_3초가_지나야_저장한다()
    {
        // 준비: 0초에 변경한다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkChanged(0);

        // 실행과 확인: 2.9초에는 아니고, 3.0초에는 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(2.9), Is.False);
        Assert.That(scheduler.ShouldStartSave(3.0), Is.True);
    }

    [Test]
    public void 대기_중에_변경이_이어져도_대기_시간이_늘지_않는다()
    {
        // 준비: 0초, 1초, 2초에 변경한다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkChanged(0);
        scheduler.MarkChanged(1);
        scheduler.MarkChanged(2);

        // 실행과 확인: 첫 변경 기준으로 3.0초에 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(3.0), Is.True);
    }

    [Test]
    public void 저장_중에는_시간이_지나도_저장하지_않는다()
    {
        // 준비: 0초에 변경하고 3초에 저장을 시작한다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkChanged(0);
        scheduler.OnSaveStarted();

        // 실행과 확인: 응답을 기다리는 동안에는 저장할 때가 아니다.
        Assert.That(scheduler.ShouldStartSave(10), Is.False);
    }

    [Test]
    public void 저장_중에_생긴_변경은_완료_뒤_그_변경부터_3초에_저장한다()
    {
        // 준비: 0초 변경, 3초 저장 시작, 4초 변경, 5초 저장 완료.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkChanged(0);
        scheduler.OnSaveStarted();
        scheduler.MarkChanged(4);
        scheduler.OnSaveCompleted(true, 5);

        // 실행과 확인: 4초 변경 기준으로 6.9초에는 아니고 7.0초에 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(6.9), Is.False);
        Assert.That(scheduler.ShouldStartSave(7.0), Is.True);
    }

    [Test]
    public void 저장_완료_뒤_변경이_없으면_저장하지_않는다()
    {
        // 준비: 0초 변경, 3초 저장 시작, 4초 저장 완료.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkChanged(0);
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(true, 4);

        // 실행과 확인: 미저장 변경이 없으므로 저장할 때가 아니다.
        Assert.That(scheduler.ShouldStartSave(100), Is.False);
    }

    [Test]
    public void 젬이_바뀌면_시간을_기다리지_않고_저장한다()
    {
        // 준비: 0초에 젬을 바꾼다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gem, 0);

        // 실행과 확인: 0초에 바로 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(0), Is.True);
    }

    [Test]
    public void 젬_즉시_저장은_진행_중이던_3초_대기를_없앤다()
    {
        // 준비: 0초에 골드, 1초에 젬을 바꾼다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.MarkCurrencyChanged(CurrencyType.Gem, 1);

        // 실행과 확인: 1초에 바로 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(1), Is.True);

        // 실행: 저장을 시작하고 끝낸다.
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(true, 1);

        // 확인: 골드 변경도 함께 저장되어 남은 대기가 없다.
        Assert.That(scheduler.ShouldStartSave(100), Is.False);
    }

    [Test]
    public void 골드_변경은_바로_저장하지_않는다()
    {
        // 준비: 0초에 골드를 바꾼다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);

        // 실행과 확인: 3초가 지나기 전에는 저장할 때가 아니다.
        Assert.That(scheduler.ShouldStartSave(0), Is.False);
        Assert.That(scheduler.ShouldStartSave(2.9), Is.False);
    }

    [Test]
    public void 저장_중에_젬이_바뀌면_완료_직후_바로_저장한다()
    {
        // 준비: 0초 골드 변경, 3초 저장 시작, 3.5초 젬 변경.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.OnSaveStarted();
        scheduler.MarkCurrencyChanged(CurrencyType.Gem, 3.5);

        // 실행과 확인: 저장 중에는 아니다.
        Assert.That(scheduler.ShouldStartSave(3.6), Is.False);

        // 실행: 앞선 저장이 끝난다.
        scheduler.OnSaveCompleted(true, 3.6);

        // 확인: 3초를 기다리지 않고 바로 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(3.7), Is.True);
    }

    [Test]
    public void 저장을_시작하면_즉시_저장_요청이_남지_않는다()
    {
        // 준비: 0초 젬 변경 뒤 저장을 시작하고 끝낸다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gem, 0);
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(true, 0);

        // 실행: 10초에 골드를 바꾼다.
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 10);

        // 확인: 골드 변경은 3초 규칙을 따른다.
        Assert.That(scheduler.ShouldStartSave(10), Is.False);
        Assert.That(scheduler.ShouldStartSave(12.9), Is.False);
        Assert.That(scheduler.ShouldStartSave(13), Is.True);
    }

    [Test]
    public void 젬과_골드가_같은_순간에_바뀌면_바로_저장한다()
    {
        // 준비: 0초에 젬과 골드를 함께 바꾼다.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gem, 0);
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);

        // 실행과 확인: 0초에 바로 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(0), Is.True);
    }

    [Test]
    public void 저장이_실패하면_실패한_때부터_3초_뒤에_다시_저장한다()
    {
        // 준비: 0초 골드 변경, 3초 저장 시작, 4초 실패.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(false, 4);

        // 실행과 확인: 4초와 6.9초에는 아니고 7초에 다시 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(4), Is.False);
        Assert.That(scheduler.ShouldStartSave(6.9), Is.False);
        Assert.That(scheduler.ShouldStartSave(7), Is.True);
    }

    [Test]
    public void 젬_즉시_저장이_실패하면_3초_규칙으로_다시_저장한다()
    {
        // 준비: 0초 젬 변경, 저장 시작, 1초 실패.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gem, 0);
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(false, 1);

        // 실행과 확인: 바로가 아니라 실패한 때부터 3초 뒤에 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(1), Is.False);
        Assert.That(scheduler.ShouldStartSave(3.9), Is.False);
        Assert.That(scheduler.ShouldStartSave(4), Is.True);
    }

    [Test]
    public void 저장_중에_젬이_바뀌고_앞선_저장이_실패하면_바로_저장한다()
    {
        // 준비: 0초 골드 변경, 3초 저장 시작, 3.5초 젬 변경, 4초 실패.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.OnSaveStarted();
        scheduler.MarkCurrencyChanged(CurrencyType.Gem, 3.5);
        scheduler.OnSaveCompleted(false, 4);

        // 실행과 확인: 저장 중에 들어온 즉시 저장 요청이 살아 있다.
        Assert.That(scheduler.ShouldStartSave(4), Is.True);
    }

    [Test]
    public void 저장_중에_변경이_있었으면_실패해도_그_더_이른_시각부터_3초를_잰다()
    {
        // 준비: 0초 골드 변경, 3초 저장 시작, 3.5초 골드 변경, 4초 실패.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.OnSaveStarted();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 3.5);
        scheduler.OnSaveCompleted(false, 4);

        // 실행과 확인: 3.5초 기준으로 6.4초에는 아니고 6.5초에 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(6.4), Is.False);
        Assert.That(scheduler.ShouldStartSave(6.5), Is.True);
    }

    [Test]
    public void 저장이_성공하면_미저장으로_되돌리지_않는다()
    {
        // 준비: 0초 골드 변경, 3초 저장 시작, 4초 성공.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(true, 4);

        // 실행과 확인: 다시 저장할 변경이 없다.
        Assert.That(scheduler.ShouldStartSave(100), Is.False);
    }

    [Test]
    public void 새_스케줄러는_미저장_변경이_없다()
    {
        // 준비: 새 스케줄러.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();

        // 실행과 확인: 미저장 변경이 없다.
        Assert.That(scheduler.HasPendingChanges, Is.False);
    }

    [Test]
    public void 변경하면_미저장이_있고_저장을_시작하면_없어진다()
    {
        // 준비: 0초 골드 변경.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);

        // 실행과 확인: 변경 뒤에는 있고, 저장을 시작하면 없다.
        Assert.That(scheduler.HasPendingChanges, Is.True);
        scheduler.OnSaveStarted();
        Assert.That(scheduler.HasPendingChanges, Is.False);
    }

    [Test]
    public void 겹친_요청_중_하나만_끝나면_새_저장을_시작하지_않는다()
    {
        // 준비: 0초 변경과 저장 시작, 0.5초 변경과 바로 저장 시작, 1초 첫 요청 성공, 2초 변경.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.OnSaveStarted();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0.5);
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(true, 1);
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 2);

        // 실행과 확인: 두 번째 요청이 아직 진행 중이라 3초가 지나도 시작하지 않는다.
        Assert.That(scheduler.ShouldStartSave(10), Is.False);
    }

    [Test]
    public void 겹친_요청이_모두_끝나면_평소_규칙대로_저장한다()
    {
        // 준비: 위 테스트와 같고, 11초에 두 번째 요청도 성공.
        PlayerDataSaveScheduler scheduler = new PlayerDataSaveScheduler();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0);
        scheduler.OnSaveStarted();
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 0.5);
        scheduler.OnSaveStarted();
        scheduler.OnSaveCompleted(true, 1);
        scheduler.MarkCurrencyChanged(CurrencyType.Gold, 2);
        scheduler.OnSaveCompleted(true, 11);

        // 실행과 확인: 2초 변경 기준 3초가 지났으므로 저장할 때다.
        Assert.That(scheduler.ShouldStartSave(11), Is.True);
    }
}
