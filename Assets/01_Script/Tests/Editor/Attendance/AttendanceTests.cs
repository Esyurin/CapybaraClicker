using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 출석 엔티티가 정해 둔 규칙대로 동작하는지 확인하는 테스트.
public class AttendanceTests
{
    private static readonly DateTime Today = new DateTime(2026, 12, 8);

    [Test]
    public void 판정일이_없는_0_0에서_2026_12_08로_부르면_true를_돌려주고_1_0_판정일은_2026_12_08이_된다()
    {
        // 준비: 판정일이 없는 0/0 출석을 만든다.
        Attendance attendance = CreateAttendance(0, 0, null);

        // 실행: 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이고, 1/0이 되며, 판정일은 2026-12-08이어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void TryClaim_1_0에서_부르면_true를_돌려주고_1_1이_되며_rewards는_골드_100_하나다()
    {
        // 준비: 1/0 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 0, Today);

        // 실행: 받을 칸을 받는다.
        bool claimed = attendance.TryClaim(out IReadOnlyList<Currency> rewards);

        // 확인: 받았고, 1/1이 되며, 받은 보상은 골드 100 하나여야 한다.
        Assert.That(claimed, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
        Assert.That(rewards, Is.EqualTo(new[] { new Currency(CurrencyType.Gold, 100) }));
    }

    [Test]
    public void GetSlotState_3_1이면_1일차는_Claimed_2_3일차는_Claimable_4_7일차는_Locked이다()
    {
        // 준비: 3/1 출석을 만든다.
        Attendance attendance = CreateAttendance(3, 1, Today);

        // 실행: 1~7일차의 슬롯 상태를 읽는다.
        AttendanceSlotState[] states = ReadSlotStates(attendance);

        // 확인: 1일차는 받음, 2·3일차는 받을 칸, 4~7일차는 아직이어야 한다.
        Assert.That(states, Is.EqualTo(new[]
        {
            AttendanceSlotState.Claimed,
            AttendanceSlotState.Claimable,
            AttendanceSlotState.Claimable,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked
        }));
    }

    [Test]
    public void HasClaimable_1_0이면_true다()
    {
        // 준비: 1/0 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 0, Today);

        // 실행: 받을 칸이 있는지 읽는다.
        bool hasClaimable = attendance.HasClaimable;

        // 확인: 받을 칸이 있어야 한다.
        Assert.That(hasClaimable, Is.True);
    }

    [Test]
    public void 보상_7줄_0_0_판정일_null이면_만들어지고_Rewards는_넘긴_7줄_그대로다()
    {
        // 준비: 보상 7줄을 만든다.
        List<AttendanceReward> rewards = CreateRewards();

        // 실행: 0/0, 판정일 없음으로 출석을 만든다.
        Attendance attendance = new Attendance(rewards, 0, 0, null);

        // 확인: 넘긴 7줄이 그대로 들어 있어야 한다.
        Assert.That(attendance.Rewards, Is.EqualTo(rewards));
    }

    [Test]
    public void 저장값이_3_1_판정일_2026_12_08이면_그대로_3_1_판정일_2026_12_08로_만든다()
    {
        // 준비: 3/1, 판정일 2026-12-08인 저장값을 만든다.
        AttendanceSaveData saveData = new AttendanceSaveData(3, 1, Today);

        // 실행: 저장값으로 출석을 되살린다.
        Attendance attendance = Attendance.Restore(CreateRewards(), saveData);

        // 확인: 3/1, 판정일 2026-12-08 그대로여야 한다.
        Assert.That(attendance.UnlockedCount, Is.EqualTo(3));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void CheckIn_2026_12_08에_판정한_1_0에서_같은_날로_다시_부르면_false를_돌려주고_1_0_판정일_2026_12_08_그대로다()
    {
        // 준비: 2026-12-08에 판정한 1/0 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 0, Today);

        // 실행: 같은 날로 다시 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이 아니고, 1/0과 판정일이 그대로여야 한다.
        Assert.That(isNewDay, Is.False);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void 판정일이_2026_12_07인_1_1에서_2026_12_08로_부르면_true를_돌려주고_2_1이_된다()
    {
        // 준비: 판정일이 2026-12-07인 1/1 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 1, Today.AddDays(-1));

        // 실행: 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이고, 2/1이 되어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(2));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void CheckIn_0_0에서_2026_12_08_23_59_59로_부르면_판정일은_시각이_없는_2026_12_08이_된다()
    {
        // 준비: 판정일이 없는 0/0 출석을 만든다.
        Attendance attendance = CreateAttendance(0, 0, null);

        // 실행: 시각이 섞인 2026-12-08 23:59:59로 판정한다.
        attendance.CheckIn(new DateTime(2026, 12, 8, 23, 59, 59));

        // 확인: 판정일은 시각이 없는 2026-12-08이어야 한다.
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void HasClaimable_1_1이면_false다()
    {
        // 준비: 1/1 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 1, Today);

        // 실행: 받을 칸이 있는지 읽는다.
        bool hasClaimable = attendance.HasClaimable;

        // 확인: 받을 칸이 없어야 한다.
        Assert.That(hasClaimable, Is.False);
    }

    [Test]
    public void 판정일로_2026_12_08_13_30을_넘기면_LastCheckedDate는_시각이_없는_2026_12_08이다()
    {
        // 준비: 시각이 섞인 판정일을 만든다.
        DateTime lastCheckedDate = new DateTime(2026, 12, 8, 13, 30, 0);

        // 실행: 그 판정일로 출석을 만든다.
        Attendance attendance = new Attendance(CreateRewards(), 1, 0, lastCheckedDate);

        // 확인: 판정일은 시각이 없는 2026-12-08이어야 한다.
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void 생성자_7_7이면_만들어진다()
    {
        // 준비: 보상 7줄을 만든다.
        List<AttendanceReward> rewards = CreateRewards();

        // 실행과 확인: 7/7로 만들면 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => new Attendance(rewards, 7, 7, Today));
    }

    [Test]
    public void GetSlotState_7_7이면_1_7일차가_모두_Claimed다()
    {
        // 준비: 7/7 출석을 만든다.
        Attendance attendance = CreateAttendance(7, 7, Today);

        // 실행: 1~7일차의 슬롯 상태를 읽는다.
        AttendanceSlotState[] states = ReadSlotStates(attendance);

        // 확인: 7칸 모두 받음이어야 한다.
        Assert.That(states, Is.All.EqualTo(AttendanceSlotState.Claimed));
    }

    [Test]
    public void 저장값이_UnlockedCount_9_ClaimedCount_마이너스_2이면_7_0으로_만든다()
    {
        // 준비: 범위 밖 카운터가 든 저장값을 만든다.
        AttendanceSaveData saveData = new AttendanceSaveData(9, -2, Today);

        // 실행: 저장값으로 출석을 되살린다.
        Attendance attendance = Attendance.Restore(CreateRewards(), saveData);

        // 확인: 7/0으로 맞춰져야 한다.
        Assert.That(attendance.UnlockedCount, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
    }

    [Test]
    public void 저장값이_UnlockedCount_2_ClaimedCount_5이면_5_5로_만든다()
    {
        // 준비: 받은 칸 수가 열린 칸 수보다 큰 저장값을 만든다.
        AttendanceSaveData saveData = new AttendanceSaveData(2, 5, Today);

        // 실행: 저장값으로 출석을 되살린다.
        Attendance attendance = Attendance.Restore(CreateRewards(), saveData);

        // 확인: 열린 칸 수를 올려 5/5가 되어야 한다.
        Assert.That(attendance.UnlockedCount, Is.EqualTo(5));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(5));
    }

    [Test]
    public void 저장값이_3_1_판정일_null이면_3_1로_만들고_이어서_2026_12_08로_CheckIn하면_true를_돌려주고_4_1이_된다()
    {
        // 준비: 판정일이 깨진 3/1 저장값으로 출석을 되살린다.
        Attendance attendance = Attendance.Restore(CreateRewards(), new AttendanceSaveData(3, 1, null));
        int unlockedBefore = attendance.UnlockedCount;
        int claimedBefore = attendance.ClaimedCount;

        // 실행: 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 되살린 값은 3/1이고, 판정은 새 날이며, 4/1이 되어야 한다.
        Assert.That(unlockedBefore, Is.EqualTo(3));
        Assert.That(claimedBefore, Is.EqualTo(1));
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(4));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void 생성자_rewards가_null이면_ArgumentNullException을_던진다()
    {
        // 실행과 확인: 보상 없이 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentNullException>(() => new Attendance(null, 0, 0, null));
    }

    [Test]
    public void 보상이_6줄이면_ArgumentException을_던진다()
    {
        // 준비: 보상 7줄에서 한 줄을 뺀다.
        List<AttendanceReward> rewards = CreateRewards();
        rewards.RemoveAt(rewards.Count - 1);

        // 실행과 확인: 6줄로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(rewards, 0, 0, null));
    }

    [Test]
    public void 보상이_8줄이면_ArgumentException을_던진다()
    {
        // 준비: 보상 7줄에 한 줄을 더한다.
        List<AttendanceReward> rewards = CreateRewards();
        rewards.Add(CreateReward(CurrencyType.Gold, 100));

        // 실행과 확인: 8줄로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(rewards, 0, 0, null));
    }

    [Test]
    public void 생성자_7줄_중_한_줄이_null이면_ArgumentException을_던진다()
    {
        // 준비: 보상 7줄 중 한 줄을 비운다.
        List<AttendanceReward> rewards = CreateRewards();
        rewards[2] = null;

        // 실행과 확인: 비어 있는 줄로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(rewards, 0, 0, null));
    }

    [Test]
    public void 한_줄의_금액이_마이너스_1이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 보상 7줄 중 한 줄의 금액을 -1로 바꾼다.
        List<AttendanceReward> rewards = CreateRewards();
        rewards[0] = CreateReward(CurrencyType.Gold, -1);

        // 실행과 확인: 잘못된 금액으로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards, 0, 0, null));
    }

    [Test]
    public void 생성자_1_2_받은_칸_수가_열린_칸_수보다_큼_이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 보상 7줄을 만든다.
        List<AttendanceReward> rewards = CreateRewards();

        // 실행과 확인: 1/2로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards, 1, 2, Today));
    }

    [Test]
    public void 생성자_8_0이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 보상 7줄을 만든다.
        List<AttendanceReward> rewards = CreateRewards();

        // 실행과 확인: 8/0으로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards, 8, 0, Today));
    }

    [Test]
    public void 생성자_0_마이너스_1이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 보상 7줄을 만든다.
        List<AttendanceReward> rewards = CreateRewards();

        // 실행과 확인: 0/-1로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards, 0, -1, null));
    }

    [Test]
    public void Restore_rewards가_null이면_ArgumentNullException을_던진다()
    {
        // 준비: 정상 저장값을 만든다.
        AttendanceSaveData saveData = new AttendanceSaveData(0, 0, null);

        // 실행과 확인: 보상 없이 되살리면 예외가 나야 한다.
        Assert.Throws<ArgumentNullException>(() => Attendance.Restore(null, saveData));
    }

    [Test]
    public void TryClaim_1_1에서_부르면_false를_돌려주고_rewards는_빈_목록이며_상태는_1_1_그대로다()
    {
        // 준비: 1/1 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 1, Today);

        // 실행: 받을 칸이 없는데 받으려 한다.
        bool claimed = attendance.TryClaim(out IReadOnlyList<Currency> rewards);

        // 확인: 받지 못하고, 보상은 비어 있으며, 1/1 그대로여야 한다.
        Assert.That(claimed, Is.False);
        Assert.That(rewards, Is.Empty);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void day가_0이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 1/0 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 0, Today);

        // 실행과 확인: 0일차를 읽으면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.GetSlotState(0));
    }

    [Test]
    public void day가_8이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 1/0 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 0, Today);

        // 실행과 확인: 8일차를 읽으면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.GetSlotState(8));
    }

    [Test]
    public void CheckIn_2026_12_07_월_에_판정한_1_0에서_2026_12_09_수_로_부르면_true를_돌려주고_2_0_판정일은_2026_12_09가_되며_1_2일차는_Claimable_3_7일차는_Locked이다()
    {
        // 준비: 2026-12-07에 판정한 1/0 출석을 만든다.
        Attendance attendance = CreateAttendance(1, 0, Today.AddDays(-1));

        // 실행: 하루를 건너뛰고 2026-12-09로 판정한다.
        bool isNewDay = attendance.CheckIn(Today.AddDays(1));
        AttendanceSlotState[] states = ReadSlotStates(attendance);

        // 확인: 새 날이고, 2/0이 되며, 판정일은 2026-12-09, 1·2일차는 받을 칸, 3~7일차는 아직이어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(2));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today.AddDays(1)));
        Assert.That(states, Is.EqualTo(new[]
        {
            AttendanceSlotState.Claimable,
            AttendanceSlotState.Claimable,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked
        }));
    }

    [Test]
    public void TryClaim_3_0에서_부르면_true를_돌려주고_3_3이_되며_rewards는_차례대로_골드_100_골드_100_젬_5다()
    {
        // 준비: 3/0 출석을 만든다.
        Attendance attendance = CreateAttendance(3, 0, Today);

        // 실행: 받을 칸을 한 번에 받는다.
        bool claimed = attendance.TryClaim(out IReadOnlyList<Currency> rewards);

        // 확인: 받았고, 3/3이 되며, 받은 보상은 차례대로 골드 100, 골드 100, 젬 5여야 한다.
        Assert.That(claimed, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(3));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(3));
        Assert.That(rewards, Is.EqualTo(new[]
        {
            new Currency(CurrencyType.Gold, 100),
            new Currency(CurrencyType.Gold, 100),
            new Currency(CurrencyType.Gem, 5)
        }));
    }

    [Test]
    public void 판정일이_2026_12_07인_7_7에서_2026_12_08로_부르면_true를_돌려주고_1_0_판정일은_2026_12_08이_되며_1일차는_Claimable_2_7일차는_Locked이다()
    {
        // 준비: 판정일이 2026-12-07인 7/7 출석을 만든다.
        Attendance attendance = CreateAttendance(7, 7, Today.AddDays(-1));

        // 실행: 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);
        AttendanceSlotState[] states = ReadSlotStates(attendance);

        // 확인: 새 날이고, 1/0으로 리셋되며, 판정일은 2026-12-08, 1일차는 받을 칸, 2~7일차는 아직이어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
        Assert.That(states, Is.EqualTo(new[]
        {
            AttendanceSlotState.Claimable,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked,
            AttendanceSlotState.Locked
        }));
    }

    [Test]
    public void 판정일이_2026_12_07인_6_2에서_2026_12_08로_부르면_true를_돌려주고_7_2가_된다_7칸째까지는_연다()
    {
        // 준비: 판정일이 2026-12-07인 6/2 출석을 만든다.
        Attendance attendance = CreateAttendance(6, 2, Today.AddDays(-1));

        // 실행: 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이고, 7칸째가 열려 7/2가 되어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(2));
    }

    [Test]
    public void 판정일이_2026_12_07인_7_3에서_2026_12_08로_부르면_true를_돌려주고_7_3_그대로이며_판정일은_2026_12_08로_바뀐다()
    {
        // 준비: 판정일이 2026-12-07인 7/3 출석을 만든다.
        Attendance attendance = CreateAttendance(7, 3, Today.AddDays(-1));

        // 실행: 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이고, 7/3 그대로이며, 판정일은 2026-12-08이어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(3));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void 판정일이_2026_12_07인_7_6_7일차만_받을_칸_에서_2026_12_08로_부르면_true를_돌려주고_7_6_그대로이며_리셋하지_않음_판정일은_2026_12_08로_바뀐다()
    {
        // 준비: 7일차만 받을 칸인, 판정일이 2026-12-07인 7/6 출석을 만든다.
        Attendance attendance = CreateAttendance(7, 6, Today.AddDays(-1));

        // 실행: 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이고, 리셋하지 않아 7/6 그대로이며, 판정일은 2026-12-08이어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(6));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void 판정일이_2026_12_08인_7_3을_TryClaim해_7_7이_된_뒤_2026_12_08로_다시_부르면_false를_돌려주고_7_7_판정일_2026_12_08_그대로다()
    {
        // 준비: 판정일이 2026-12-08인 7/3 출석을 만들고 받아서 7/7로 만든다.
        Attendance attendance = CreateAttendance(7, 3, Today);
        attendance.TryClaim(out _);

        // 실행: 같은 날로 다시 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이 아니고, 7/7과 판정일 2026-12-08이 그대로여야 한다.
        Assert.That(isNewDay, Is.False);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void 판정일이_2026_12_01인_7_7에서_날을_건너뛰고_2026_12_08로_부르면_true를_돌려주고_1_0_건너뛴_날만큼_더_열지_않음_판정일은_2026_12_08이_된다()
    {
        // 준비: 판정일이 2026-12-01인 7/7 출석을 만든다.
        Attendance attendance = CreateAttendance(7, 7, new DateTime(2026, 12, 1));

        // 실행: 여러 날을 건너뛰고 2026-12-08로 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이고, 건너뛴 날과 상관없이 1/0이 되며, 판정일은 2026-12-08이어야 한다.
        Assert.That(isNewDay, Is.True);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void 판정일이_2026_12_07인_7_7을_2026_12_08로_리셋해_1_0이_된_뒤_2026_12_08로_다시_부르면_false를_돌려주고_1_0_그대로다()
    {
        // 준비: 판정일이 2026-12-07인 7/7 출석을 만들고 2026-12-08로 판정해 리셋한다.
        Attendance attendance = CreateAttendance(7, 7, Today.AddDays(-1));
        attendance.CheckIn(Today);

        // 실행: 같은 날로 다시 판정한다.
        bool isNewDay = attendance.CheckIn(Today);

        // 확인: 새 날이 아니고, 1/0 그대로여야 한다.
        Assert.That(isNewDay, Is.False);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
    }

    [Test]
    public void 판정일이_2026_12_08인_3_1에서_2026_12_07로_부르면_false를_돌려주고_3_1_판정일_2026_12_08_그대로다()
    {
        // 준비: 판정일이 2026-12-08인 3/1 출석을 만든다.
        Attendance attendance = CreateAttendance(3, 1, Today);

        // 실행: 시계를 되돌려 2026-12-07로 판정한다.
        bool isNewDay = attendance.CheckIn(Today.AddDays(-1));

        // 확인: 새 날이 아니고, 3/1과 판정일 2026-12-08이 그대로여야 한다.
        Assert.That(isNewDay, Is.False);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(3));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void 판정일이_2026_12_08인_7_7에서_2026_12_07로_부르면_false를_돌려주고_7_7_리셋하지_않음_판정일_2026_12_08_그대로다()
    {
        // 준비: 판정일이 2026-12-08인 7/7 출석을 만든다.
        Attendance attendance = CreateAttendance(7, 7, Today);

        // 실행: 시계를 되돌려 2026-12-07로 판정한다.
        bool isNewDay = attendance.CheckIn(Today.AddDays(-1));

        // 확인: 새 날이 아니고, 리셋하지 않아 7/7이며, 판정일 2026-12-08이 그대로여야 한다.
        Assert.That(isNewDay, Is.False);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
        Assert.That(attendance.LastCheckedDate, Is.EqualTo(Today));
    }

    [Test]
    public void TryClaim_7_7에서_부르면_false를_돌려주고_rewards는_빈_목록이며_상태는_7_7_그대로다()
    {
        // 준비: 7/7 출석을 만든다.
        Attendance attendance = CreateAttendance(7, 7, Today);

        // 실행: 받을 칸이 없는데 받으려 한다.
        bool claimed = attendance.TryClaim(out IReadOnlyList<Currency> rewards);

        // 확인: 받지 못하고, 보상은 비어 있으며, 7/7 그대로여야 한다.
        Assert.That(claimed, Is.False);
        Assert.That(rewards, Is.Empty);
        Assert.That(attendance.UnlockedCount, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }

    private static Attendance CreateAttendance(int unlockedCount, int claimedCount, DateTime? lastCheckedDate)
    {
        // 기본 보상 7줄로 출석을 만든다
        return new Attendance(CreateRewards(), unlockedCount, claimedCount, lastCheckedDate);
    }

    private static AttendanceSlotState[] ReadSlotStates(Attendance attendance)
    {
        // 1~7일차의 슬롯 상태를 차례로 모은다
        AttendanceSlotState[] states = new AttendanceSlotState[Attendance.DayCount];
        for (int day = 1; day <= Attendance.DayCount; day++)
            states[day - 1] = attendance.GetSlotState(day);

        return states;
    }

    private static List<AttendanceReward> CreateRewards()
    {
        // 스펙 2.1 표의 보상 7줄을 만든다
        return new List<AttendanceReward>
        {
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gem, 5),
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gem, 5),
            CreateReward(CurrencyType.Gem, 5)
        };
    }

    private static AttendanceReward CreateReward(CurrencyType type, double amount)
    {
        // AttendanceReward는 Inspector용 private 필드만 있으므로 JSON으로 값을 채운다
        string json = string.Format(CultureInfo.InvariantCulture, "{{\"_type\":{0},\"_amount\":{1}}}", (int)type, amount);

        // JSON에서 보상 한 줄을 만든다
        return JsonUtility.FromJson<AttendanceReward>(json);
    }
}
