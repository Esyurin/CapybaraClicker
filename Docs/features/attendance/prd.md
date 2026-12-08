# 출석체크 PRD

- **근거 문서:** `Docs/features/attendance/spec-fixed.md` (출석체크 확정 스펙, 이하 "스펙")
- **상태:** 3절 기술 결정 중 ADR-11을 뺀 나머지를 정했다(2026-12-08). ADR-09는 이슈 6에서 정했다. ADR-07의 남은 TODO는 이슈 1의 시그니처를 정하며 채웠다.

## 정의서와 다른 곳

PRD가 스펙과 다르게 정한 곳을 모은다. 스펙은 고치지 않았으므로, 두 문서가 다를 때는 이 목록이 PRD 쪽 결정임을 알려 준다.

- **수령 순서 확인을 Play로 옮김:**
  - **스펙:** 수령할 때 `ClaimedCount`를 먼저 저장하고 그다음 보상을 지급해야 한다(스펙 3.2). 스펙은 이 순서를 지키라고만 하고, 무엇으로 확인할지는 정하지 않았다. 8절의 EditMode 테스트 목록에도 들어 있지 않다.
  - **PRD:** 이 순서는 EditMode 테스트가 아니라 Play로 확인한다. 중단점으로 저장이 지급보다 먼저 일어나는지 보거나, 코드 검수로 `ClaimAttendanceUseCase.Execute`의 호출 순서를 본다.
  - **이유:** 순서를 지키는 코드는 `ClaimAttendanceUseCase`에 있고, 이 유스케이스는 싱글톤 `AttendanceManager`와 `CurrencyManager`를 직접 부른다. 그래서 순수 C# 대상만 다루는 EditMode 테스트로는 확인할 수 없다(ADR-05, ADR-12).
  - **영향:** 순서가 바뀌어도 자동 테스트가 잡지 못한다. 수령 경로를 고칠 때마다 Play 확인을 사람이 챙겨야 한다. 이슈 분해에서는 이슈 1의 「Play로 확인」에 넣었다.

## 1. 개요

### 1.1 목적

플레이어가 매일 접속할 이유를 만든다. 하루에 한 칸씩 출석 보상이 열리고, 7칸을 다 받으면 다음 바퀴가 시작된다. 연속 출석을 요구하지 않는 누적 방식이라, 며칠 빠져도 그동안 열린 칸을 한 번에 받을 수 있다.

### 1.2 핵심 규칙 요약

- **칸 열기와 수령 분리:** 새 날로 판정되면 칸이 하나 열리고, 수령은 플레이어가 버튼으로 따로 한다. X로 닫아도 열린 칸은 남는다. (스펙 1.1)
- **날짜 기준:** 하루는 KST 00시에 바뀐다. 새 날 판정은 `오늘 > LastCheckedDate`로 해서 시계를 뒤로 돌린 날은 새 날이 아니다. (스펙 1.2)
- **하루 최대 한 칸:** `LastCheckedDate`가 하루에 한 번만 바뀌므로 칸도 하루에 하나만 열린다. (스펙 1.3)
- **상한과 리셋:** 7칸이 열리면 더 열리지 않는다. 7일차를 받은 뒤에는 `7/7`로 남겨 두고, 다음 새 날 판정 때 리셋해 1일차를 연다. (스펙 1.4)
- **계정별 상태:** 출석 상태는 로그인한 이메일마다 따로 저장한다. (스펙 2.2)
- **중복 지급 방지:** 수령할 때 `ClaimedCount`를 먼저 저장하고 보상을 지급한다. (스펙 3.2)

### 1.3 보상

| 일차 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 보상 | 골드 100 | 골드 100 | 젬 5 | 골드 100 | 골드 100 | 젬 5 | 젬 5 |

값은 `Assets/07_Data`의 테이블 에셋에 두고, 모든 바퀴에서 같은 값을 쓴다. (스펙 2.1)

### 1.4 완료 조건

- 스펙 8절의 EditMode 테스트가 모두 통과한다.
- 스펙 4절의 화면 흐름(판정 시점, 팝업 동작, 슬롯·팝업 상태)이 세로 화면에서 그대로 동작한다.
- 팝업 위의 누름이 뒤의 카피바라에 닿지 않는다. (스펙 6절)

## 2. 사용자 스토리

### 2.1 출석과 수령

- **첫 출석:** 새로 가입한 플레이어로서, GameScene에 들어오자마자 1일차 보상을 받을 수 있기를 원한다.
- **매일 출석:** 플레이어로서, 하루에 한 번 접속하면 다음 칸이 열리기를 원한다. 그래야 매일 들어올 이유가 생긴다.
- **누적 출석:** 며칠 접속하지 못한 플레이어로서, 연속 출석이 끊겨도 불이익 없이 이어서 칸이 열리기를 원한다.
- **한 번에 수령:** 받지 않은 칸이 여러 개인 플레이어로서, 버튼 한 번으로 모두 받기를 원한다.
- **나중에 수령:** 바쁜 플레이어로서, 팝업을 X로 닫아도 열린 칸이 사라지지 않고 나중에 받을 수 있기를 원한다.
- **바퀴 완료:** 7일차를 받은 플레이어로서, 그날은 7칸이 모두 체크된 모습을 보고 다음 날 새 바퀴가 시작되기를 원한다.

### 2.2 팝업과 화면

- **자동 팝업:** 플레이어로서, 받을 보상이 있으면 GameScene에 들어올 때 팝업이 자동으로 뜨기를 원한다.
- **다음 날 복귀:** 앱을 백그라운드에 두었던 플레이어로서, 다음 날 돌아오면 팝업이 뜨기를 원한다.
- **잠깐 전환 존중:** 팝업을 X로 닫은 플레이어로서, 같은 날 알림 확인 등으로 잠깐 앱을 전환했다 돌아왔을 때 팝업이 다시 뜨지 않기를 원한다.
- **수동 열기:** 플레이어로서, HUD의 출석 버튼으로 언제든 팝업을 열어 상태를 확인하기를 원한다.
- **상태 구분:** 플레이어로서, 받은 칸(체크)과 받을 칸(하이라이트)과 아직 열리지 않은 칸을 한눈에 구분하기를 원한다.
- **방해 없음:** 플레이어로서, 팝업이 열려 있어도 오리의 자동 공격이 계속되고, 팝업 버튼을 누를 때 뒤의 카피바라가 맞지 않기를 원한다.

### 2.3 데이터 보존

- **계정 분리:** 여러 계정을 쓰는 플레이어로서, 계정마다 출석 상태가 따로 유지되기를 원한다.
- **중복 지급 없음:** 플레이어로서, 수령 중 앱이 꺼져도 보상을 두 번 받는 일이 없기를 원한다.
- **부정 방지:** 운영자로서, 기기 시계를 앞뒤로 번갈아 돌려 보상을 여러 번 받는 일을 막기를 원한다.

## 3. 기술 결정

스펙 끝의 「기술 결정 TODO」를 ADR로 하나씩 정한다. 번호는 스펙 TODO 번호와 같다. 단, ADR-06은 스펙 TODO 6(매니저)을 넓혀 전체 구조를 고른 결정으로 쓰고, 매니저의 책임도 그 안에 적는다. ADR-13은 스펙 TODO에 없던 결정으로, Out of Scope를 확정하며 더했다.

- **결정일:** 2026-12-08
- **읽는 순서:** ADR-06(전체 구조)을 먼저 읽고, 나머지 ADR은 그 구조 안의 세부 결정으로 읽는다.
- **아직 정하지 않은 것:** ADR-11. 각 Decision에 정하지 않은 이유를 적었다.

### 3.1 클래스와 계층

#### ADR-01. 출석 규칙을 들 도메인 클래스

- **Context:** 출석 규칙(스펙 1절)에는 칸 열기와 수령의 분리, 상한, `7/7` 유지와 리셋, 불변식 `0 ≤ ClaimedCount ≤ UnlockedCount ≤ 7`이 있다. 이 규칙을 Unity 없이 EditMode로 검증할 수 있는 한 곳에 모아야 한다. 결정 과정에서 "받은 칸 수와 마지막 수령 날짜만 든다"는 안이 나왔는데, 스펙 3.1은 세 값을 저장하라고 정해 두었다.
- **Decision:**
  - **엔티티:** `Attendance`(4.Domain, 순수 C#)가 `UnlockedCount`, `ClaimedCount`, `LastCheckedDate`(`DateTime?`, KST 날짜만 씀)와 보상 7줄을 든다. 값은 private set이다.
  - **읽기 전용 인터페이스:** 바깥에는 `IReadOnlyAttendance`로만 내보낸다. 이 인터페이스는 세 값, `HasClaimable`, `Rewards`, `GetSlotState(int day)`(받음·받을 칸·아직)를 내보낸다.
  - **규칙 메서드:** 날짜에 따라 달라지는 규칙은 오늘 날짜를 인자로 받는다. `bool CheckIn(DateTime today)`가 스펙 1.3 순서대로 판정하고, `bool TryClaim(out IReadOnlyList<Currency> rewards)`가 받을 칸을 모두 받는다. 수령은 날짜와 상관없으므로(스펙 1.1) 날짜를 받지 않는다.
  - **생성 검사:** 생성자는 보상이 7줄인지(스펙 2.1)와 불변식을 검사하고, 어기면 예외를 던진다. `Upgrade` 생성자가 기획 값을 검사하는 것과 같다.
  - **깨진 저장값:** 정적 팩토리 `Attendance.Restore(rewards, AttendanceSaveData)`가 스펙 3.3대로 처리한다. 카운터는 0~7로 자르고, `ClaimedCount > UnlockedCount`이면 `UnlockedCount`를 올린다.
- **Alternatives:**
  - **받은 칸 수 + 마지막 수령 날짜:** 고르지 않았다. 열린 칸 수가 없으면 "X로 닫아도 칸이 열리고 누적된다"(스펙 1.1)를 나타낼 수 없다. 판정일 대신 수령일을 들면 "상한에서도 판정일은 갱신된다"(스펙 1.4)와 하루 한 칸 제한(스펙 1.3)도 지킬 수 없다.
  - **바뀌지 않는 상태값 + 정적 규칙 클래스:** 고르지 않았다. 이유는 ADR-06에 적었다.
  - **깨진 값 정규화를 저장소에 두기:** 고르지 않았다. PlayerPrefs가 있어야 테스트할 수 있어서 스펙 8절의 깨진 저장값 항목을 EditMode로 검증하기 어렵다.
- **Consequences:**
  - **좋은 점:** 판정, 수령, 슬롯 상태, 깨진 값 처리가 모두 순수 C#이라서 날짜만 넣어 테스트할 수 있다.
  - **좋은 점:** `Upgrade`처럼 엔티티 하나만 읽으면 규칙 전체를 검수할 수 있다.
  - **단점:** 엔티티가 바뀌는 객체라서, 바깥에서 몰래 바꾸지 못하게 하는 장치를 `IReadOnlyAttendance`와 매니저에서만 바꾸는 규칙에 기대야 한다.
  - **단점:** .NET Standard 2.1에는 `DateOnly`가 없어서 `DateTime`의 날짜 부분만 쓰기로 약속해야 한다. 시각이 섞인 값이 들어오지 않게 `CheckIn`이 `today.Date`로 잘라 쓴다.

#### ADR-02. 날짜 공급자와 구현의 자리

- **Context:** 판정에는 KST 기준 오늘 날짜가 필요하다(스펙 1.2). 지금은 기기 UTC에서 구하고 나중에 서버 시간으로 바꿔 끼운다. 스펙 8절은 KST 자정 경계(UTC 14:59와 15:00)를 테스트하라고 한다. 스펙의 잠정 이름은 `IClock`/`SystemClock`이었고, 그 구현을 5.Repository에 두면 자리가 맞지 않는다는 문제가 남아 있었다.
- **Decision:**
  - **계약:** `IDateProvider`(4.Domain)에 `DateTime Today { get; }`를 두고, 이 값은 KST 날짜를 돌려준다. 매니저가 이 값을 받아 `Attendance.CheckIn`에 넘긴다. 엔티티는 날짜 공급자를 모른다.
  - **UTC → KST 변환:** 순수 정적 메서드 `KstDate.FromUtc(DateTime utc)`(4.Domain)가 맡는다. 자정 경계는 이 메서드로 테스트한다.
  - **구현:** `DeviceDateProvider`(5.Repository)가 `KstDate.FromUtc(DateTime.UtcNow)`를 돌려준다. 나중에 서버 시간 구현을 같은 자리에 더한다.
  - **5.Repository에 두는 이유:** 5.Repository를 "바깥 출처(저장소, 인증, 시각)를 감싸는 구현"의 자리로 본다. 인증 서비스 `LocalAuthService`도 이미 이 폴더에 있다.
- **Alternatives:**
  - **`IClock`이 `UtcNow`를 돌려주는 안:** 고르지 않았다. 매니저가 날짜를 넘긴다는 결정과 맞추려면 매니저가 KST 변환까지 알아야 한다. 날짜 공급자가 KST 날짜를 바로 주면 매니저와 엔티티 모두 시간대를 모른다.
  - **새 폴더(예: `6.Infrastructure`)에 구현을 두는 안:** 고르지 않았다. 파일 하나 때문에 다른 기능에 없는 계층이 생기고, Upgrade와 모양이 달라진다.
  - **엔티티가 `IDateProvider`를 직접 받는 안:** 고르지 않았다. 테스트마다 가짜 공급자를 만들어야 하고, 날짜를 인자로 받는 규칙 메서드보다 읽기 어렵다.
- **Consequences:**
  - **좋은 점:** 서버 시간으로 바꿀 때 `IDateProvider` 구현 하나만 더하면 된다.
  - **좋은 점:** KST 경계는 `KstDate.FromUtc` 테스트로, 판정 규칙은 `Attendance` 테스트로 나눠 검증할 수 있다.
  - **단점:** 5.Repository라는 이름과 날짜 공급자는 여전히 딱 맞지 않는다. "바깥 출처 구현"이라는 뜻을 팀이 함께 알고 있어야 한다.
  - **단점:** `DeviceDateProvider` 자체는 `DateTime.UtcNow`를 읽으므로 EditMode로 검증하지 않는다.

#### ADR-03. 저장 계약과 구현

- **Context:** 저장 값은 계정마다 `UnlockedCount`, `ClaimedCount`, `LastCheckedDate` 세 개다(스펙 3.1). 키는 `{이메일}_Attendance_{항목}` 형식이고, 나중에 게임 서버 저장으로 바꿔 끼울 수 있어야 한다. 기존 저장소는 `ICurrencyRepository`, `IUpgradeRepository`(4.Domain)와 그 PlayerPrefs 구현(5.Repository)이다.
- **Decision:**
  - **계약:** `IAttendanceRepository`(4.Domain)에 `AttendanceSaveData Load()`와 `void Save(IReadOnlyAttendance attendance)`를 둔다.
  - **읽은 값 묶음:** `AttendanceSaveData`(4.Domain)는 읽은 값을 그대로 담는 readonly struct다(`int UnlockedCount`, `int ClaimedCount`, `DateTime? LastCheckedDate`). 범위 검사는 하지 않고 ADR-01의 `Attendance.Restore`에 맡긴다.
  - **구현:** `PlayerPrefsAttendanceRepository(email)`(5.Repository)가 키 세 개를 읽고 쓴다. 날짜는 `yyyy-MM-dd`, InvariantCulture로 적고, 읽을 수 없으면 `null`로 돌려준다. `Save`는 세 키를 모두 쓴 뒤 `PlayerPrefs.Save()`를 한 번 부른다.
  - **이메일 검사:** 생성자에서 이메일이 비면 예외를 던진다. 기존 두 저장소와 같다.
- **Alternatives:**
  - **값마다 Load/Save 메서드(`LoadClaimedCount` 등):** 고르지 않았다. `IUpgradeRepository`와 더 닮지만 메서드가 여섯 개가 된다. 세 값은 늘 함께 바뀌므로 한 번에 저장하는 편이 덜 틀린다.
  - **저장소가 `Attendance`를 바로 만들어 돌려주기:** 고르지 않았다. 저장소가 보상 테이블까지 알아야 하고, 깨진 값 처리가 저장소로 들어가 테스트하기 어려워진다.
- **Consequences:**
  - **좋은 점:** 서버 저장으로 바꿀 때 `IAttendanceRepository` 구현만 바꾸면 된다. `AttendanceSaveData`는 서버 응답 모양으로도 그대로 쓸 수 있다.
  - **단점:** 기존 저장소에 없던 묶음 타입(`AttendanceSaveData`)이 하나 생긴다.
  - **단점:** PlayerPrefs는 키 세 개를 한꺼번에 쓰는 동작을 보장하지 않는다. `Save()` 직전에 앱이 꺼지면 일부만 남을 수 있고, 그 경우는 `Attendance.Restore`의 정규화에 기댄다.
  - **단점:** 날짜 문자열 파싱은 PlayerPrefs 안에서 일어나므로 EditMode로 검증하지 않는다. 깨진 날짜 처리는 `Restore`에 `null`을 넣는 테스트로 대신한다.

#### ADR-04. 보상 테이블 타입과 자리

- **Context:** 보상 7줄은 `Assets/07_Data`의 테이블 에셋에 두고, 줄 수가 7이 아니면 시작할 때 오류를 낸다(스펙 2.1). 기존 `UpgradeSpecTableSO`와 한 줄 타입 `UpgradeSpec`은 4.Domain에 있다.
- **Decision:**
  - **한 줄 타입:** `AttendanceReward`(4.Domain)는 `[Serializable]` 클래스다. `[SerializeField] private CurrencyType _type`와 `double _amount`를 들고, `Currency Reward` 프로퍼티로 읽는다. `UpgradeSpec`과 같은 모양이다.
  - **테이블:** `AttendanceRewardTableSO`(4.Domain)가 `IReadOnlyList<AttendanceReward> Rewards`를 내보낸다. 에셋은 `Assets/07_Data/AttendanceRewardTable.asset`이다.
  - **줄 수 검사:** `Attendance` 생성자가 맡는다(ADR-01). 테이블이 비었는지는 `AttendanceManager`가 확인한다. `UpgradeManager`가 `_specTable`을 확인하는 것과 같다.
- **Alternatives:**
  - **SO를 4.Domain 밖(예: `07_Data` 옆 스크립트 폴더)에 두기:** 고르지 않았다. 4.Domain이 UnityEngine을 쓰게 되는 점은 아쉽지만, 이미 `UpgradeSpecTableSO`가 같은 자리에 있어서 따로 두면 오히려 모양이 갈린다.
  - **SO가 직접 줄 수를 검사(`OnValidate`):** 고르지 않았다. 에디터에서만 돌고 EditMode로 검증하기 어렵다. 보조용 에디터 경고로도 만들지 않는다(4.4).
- **Consequences:**
  - **좋은 점:** Upgrade 테이블과 만드는 법, 읽는 법이 같다.
  - **좋은 점:** 줄 수 검사가 엔티티에 있어서 테스트로 확인할 수 있다.
  - **단점:** 4.Domain에 UnityEngine을 쓰는 파일이 하나 더 늘어서, "4.Domain은 순수 C#"이라는 말이 엔티티와 계약에만 맞는다.

#### ADR-05. 수령 유스케이스와 도메인 객체의 소유

- **Context:** 수령할 때는 `ClaimedCount`를 먼저 저장하고 보상을 지급해야 한다(스펙 3.2). 재화는 `CurrencyManager`로만 바꾼다. 업그레이드 구매는 `PurchaseUpgradeUseCase`가 두 매니저를 차례로 부르는 식으로 묶여 있다.
- **Decision:**
  - **유스케이스:** `ClaimAttendanceUseCase`(2.UseCase)가 `CanExecute()`와 `Execute()`를 가진다.
  - **CanExecute:** `AttendanceManager.Instance.Get().HasClaimable`을 돌려준다.
  - **Execute:**
    1. `AttendanceManager.Instance.TryClaim(out rewards)`를 부른다. 매니저가 엔티티를 바꾸고, 저장하고, `OnAttendanceChanged`를 낸다.
    2. 성공하면 `rewards`를 하나씩 `CurrencyManager.Instance.Add`로 지급한다.
  - **소유:** `Attendance` 객체는 매니저가 들고 저장한다. `UpgradeManager`가 `Upgrade`를 들고 `TryLevelUp`에서 저장하는 것과 같다.
- **Alternatives:**
  - **유스케이스가 엔티티를 들고 저장:** 고르지 않았다. 유스케이스는 UI가 그때그때 만드는 객체라서 상태를 들 자리가 아니고, Upgrade와 모양이 달라진다.
  - **매니저가 지급까지 하기(유스케이스 없음):** 고르지 않았다. `AttendanceManager`가 `CurrencyManager`를 알게 되어 매니저끼리 엮인다. 두 매니저를 묶는 일은 유스케이스가 맡는다는 기존 규칙과도 어긋난다.
- **Consequences:**
  - **좋은 점:** 저장 → 지급 순서가 `Execute` 안에서 코드 순서로 보여서 검수하기 쉽다.
  - **좋은 점:** 나중에 서버가 판정하게 되면 이 유스케이스만 서버 응답을 기다리게 바꾼다. 결정 이유에서 밝힌 대로 어느 구조안이든 같은 수정이다.
  - **단점:** 유스케이스는 싱글톤 매니저를 직접 부르므로 EditMode로 검증하지 않는다. 순서는 코드 검수와 Play 확인에 기댄다.
  - **단점:** 지급 도중 앱이 꺼지면 받은 칸으로 저장되었지만 재화는 덜 들어간 상태가 남는다. 스펙 3.2가 중복 지급을 막으려고 받아들인 결과다.

#### ADR-06. 전체 구조: 파일, 폴더, 이름 구성

- **Context:**
  - 출석 기능을 만들 구조로 세 안을 비교했다.
    - **A. 바뀌는 엔티티:** Upgrade 패턴이다.
    - **B. 바뀌지 않는 상태값 + 정적 규칙:** Currency 패턴에 가깝다.
    - **C. 서비스 경계:** Auth 패턴이다.
  - 팀은 업그레이드를 엔티티, 읽기 전용 인터페이스, 매니저, 유스케이스로 만들어 봤다. 받은 코드를 읽고 검수하려면 같은 모양이어야 한다.
  - 서버가 날짜를 판정하게 바꿀 때는 어느 안이든 수령 유스케이스를 서버 응답을 기다리게 바꾼다. 그래서 서버 전환은 이번 선택의 기준에서 뺐다.
- **Decision:** A안을 고른다. 업그레이드와 같은 모양으로 만든다.
  - **파일과 폴더:**
    ```
    Assets/01_Script/Outgame/Attendance/
      2.UseCase/   ClaimAttendanceUseCase.cs
      3.Manager/   AttendanceManager.cs
      4.Domain/    Attendance.cs, IReadOnlyAttendance.cs, AttendanceSlotState.cs,
                   AttendanceSaveData.cs, IAttendanceRepository.cs,
                   IDateProvider.cs, KstDate.cs,
                   AttendanceReward.cs, AttendanceRewardTableSO.cs
      5.Repository/ PlayerPrefsAttendanceRepository.cs, DeviceDateProvider.cs
      Editor/      AttendanceDebugMenu.cs   (에디터 전용, ADR-13)
    Assets/01_Script/UI/Attendance/   UI_AttendancePopup.cs, UI_AttendanceSlot.cs, UI_AttendanceButton.cs
    Assets/01_Script/Tests/Editor/Attendance/   AttendanceTests.cs, KstDateTests.cs
    Assets/07_Data/AttendanceRewardTable.asset
    ```
  - **매니저의 책임:** `AttendanceManager : SingletonBehaviour<AttendanceManager>`(3.Manager)는 GameScene에 둔다.
    - **초기화(`OnAwake`):** 로그인한 이메일이 없으면 LoginScene으로 돌아간다. 이메일이 있으면 저장소와 `DeviceDateProvider`를 만들고, 테이블을 확인하고, `Attendance.Restore`로 상태를 불러온다. `CurrencyManager`, `UpgradeManager`와 같은 순서다.
    - **상태 소유:** `Attendance`를 들고 바깥에는 `IReadOnlyAttendance Get()`으로만 내보낸다.
    - **판정:** 판정 시점(진입, 복귀, 주기)마다 `IDateProvider.Today`를 `CheckIn`에 넘긴다. 새 날이면 저장하고 `OnAttendanceChanged(IReadOnlyAttendance)`를 낸다.
    - **팝업 요청:** 스펙 4.1 표에 따라 `OnPopupRequested`를 낸다(ADR-07).
    - **수령:** `TryClaim(out IReadOnlyList<Currency> rewards)`로 엔티티를 바꾸고, 저장하고, 알린다(ADR-05).
  - **기존 파일 수정:** `Ingame/Click/Clicker.cs`(스펙 6절, ADR-11)만 고친다.
- **Alternatives:**
  - **B. 바뀌지 않는 상태값 + 정적 규칙 클래스:** 고르지 않았다. EditMode 테스트는 가장 쉽지만, 정적 규칙 클래스와 결과 타입이라는 형태가 프로젝트에 아직 없다. 처음 보는 모양이 늘면 검수가 어려워진다. 서버 전환이 쉽다는 장점도 이번 기준이 아니다.
  - **C. 서비스 경계(`IAttendanceService` + `LocalAttendanceService`):** 고르지 않았다. 판정 규칙이 5.Repository에서 PlayerPrefs, 기기 시계와 섞여 EditMode로 검증하기 어렵고, CLAUDE.md의 "`4.Domain`이나 명세 코드를 고친 뒤 EditMode 테스트" 기준과 자리가 어긋난다. 서버로 한 번에 바꿔 끼우기 쉽다는 장점도 이번 기준이 아니다.
- **Consequences:**
  - **좋은 점:** 파일 구성과 이름이 Upgrade와 하나씩 대응한다(`Upgrade`↔`Attendance`, `IReadOnlyUpgrade`↔`IReadOnlyAttendance`, `PurchaseUpgradeUseCase`↔`ClaimAttendanceUseCase`). 검수할 때 같은 순서로 읽으면 된다.
  - **좋은 점:** 규칙은 4.Domain에 모여 EditMode로 검증되고, Unity에 묶인 부분(매니저, 저장소, UI)은 얇게 남는다.
  - **단점:** Upgrade에 없던 파일(`IDateProvider`, `KstDate`, `DeviceDateProvider`, `AttendanceSaveData`, `AttendanceSlotState`)이 다섯 개 생긴다. 이 파일들은 Upgrade와 1:1로 대응하지 않는다.
  - **단점:** 서버가 판정하게 바뀌면 `Attendance.CheckIn`은 클라이언트 표시용으로만 남고, 판정 경로는 매니저와 유스케이스에서 다시 짜야 한다.
  - **단점:** 매니저가 판정 시점 관리, 이벤트, 저장을 모두 맡아 `UpgradeManager`보다 책임이 크다. 매니저의 판정 시점 관리는 EditMode가 아니라 Play로 확인한다.

#### ADR-07. UI 구성과 팝업 열기 주체

- **Context:** 팝업을 언제 자동으로 여는지는 스펙 4.1 표가 유일한 기준이다. 진입 때는 받을 칸이 있으면 열고, 복귀 때는 새 날이면서 받을 칸이 있을 때만 열고, 주기 확인 때는 열지 않는다. 화면은 매니저 이벤트를 구독해 바뀔 때만 다시 그린다(CLAUDE.md). HUD의 `AttendanceButton`으로는 언제든 연다(스펙 4.2).
- **Decision:**
  - **팝업 열기 주체:** 매니저다. `AttendanceManager`가 판정 시점과 `CheckIn` 결과, `HasClaimable`을 보고 `OnPopupRequested`를 낸다. UI는 이 이벤트를 받아 열기만 한다.
  - **UI 스크립트:**
    - **`UI_AttendancePopup`:** `OnAttendanceChanged`를 구독해 슬롯, `MessageText`, 수령 버튼을 다시 그리고(스펙 4.4), `OnPopupRequested`를 받아 연다. 수령 버튼은 `ClaimAttendanceUseCase.Execute()`를 부르고, 성공하면 `Confetti`를 한 번 재생한다. X 버튼으로만 닫는다.
      - **`Confetti` 재생:** 프리팹의 `Confetti`는 `Image` 한 장이다. 평소에는 꺼 두고, 수령하면 켰다가 `_confettiDuration`(기본 1초) 뒤에 끈다. 애니메이션 에셋은 만들지 않는다.
    - **`UI_AttendanceSlot`:** 일차 하나를 맡는다. `IReadOnlyAttendance.GetSlotState(day)`에 따라 스펙 4.3의 오브젝트를 켜고 끈다. 보상 글자는 테이블에서 받아 `ToFormattedString()`으로 적는다.
      - **상태 오브젝트:** 상태별 배열 두 개(`_claimedObjects`, `_claimableObjects`)로 받는다. Slot7은 `ReadyBg`가 없으므로 `_claimableObjects`에 `ReadyGlow`를 넣는다(스펙 7절).
    - **`UI_AttendanceButton`:** HUD 버튼을 누르면 팝업을 연다.
  - **진입 팝업 구독 시점과 자리:** 이슈 1의 시그니처를 정하며 정했다(2026-12-08, `issue-1.md` 1.4절).
    - **확인한 사실:** `UI_AttendancePopup.prefab`의 루트는 켜진 채로 시작하고 자기 `Canvas`를 들고 있다. 자식은 `Window`와 `Confetti`다. 기존 UI는 `Start`에서 구독하고, 오브젝트 사이의 `Awake`·`Start` 순서는 보장되지 않는다.
    - **실행 순서:** `AttendanceManager`에 `[DefaultExecutionOrder(-100)]`을 붙여 다른 스크립트보다 `Awake`와 `Start`가 먼저 돈다.
    - **팝업 쪽:** `UI_AttendancePopup`은 프리팹 루트에 붙인다. `Awake`에서 매니저 이벤트를 구독하고 루트의 `Canvas`를 꺼서 숨긴다. 열기와 닫기는 `Canvas.enabled`로 한다. 루트 오브젝트는 계속 켜져 있으므로 닫혀 있어도 구독이 유지된다.
    - **매니저 쪽:** `OnAwake`에서는 상태를 불러오기만 하고, 진입 판정은 `Start`에서 한다. 받을 칸이 있으면 `OnPopupRequested`를 낸다. 모든 `Awake`가 끝난 뒤이므로 팝업은 이미 구독하고 있다.
- **Alternatives:**
  - **UI가 판정 결과를 보고 직접 열지 정하기:** 고르지 않았다. 스펙 4.1의 규칙이 UI로 흩어지고, 시점마다 다른 조건을 UI가 알아야 한다.
  - **매니저가 팝업을 직접 켜기:** 고르지 않았다. 매니저가 UI 오브젝트를 알게 되어 "화면은 매니저 이벤트를 구독한다"는 방향과 거꾸로 된다.
  - **진입만 값으로 읽기:** 고르지 않았다. 매니저가 `OnAwake`에서 진입 판정을 하고 "진입 팝업 대기" 값을 들며, 팝업이 기존 UI처럼 `Start`에서 그 값을 읽어 여는 안이다. 실행 순서를 건드리지 않는 장점이 있지만, 매니저에 멤버가 하나 늘고 팝업을 여는 길이 이벤트와 값 읽기 둘로 갈린다.
  - **팝업 루트를 꺼서 숨기기:** 고르지 않았다. 꺼진 오브젝트는 `Awake`가 돌지 않고 이벤트도 받지 못한다.
- **Consequences:**
  - **좋은 점:** 언제 열지는 매니저 한 곳만 보면 된다. 팝업이 열린 채 판정으로 상태가 바뀌어도(스펙 4.2) `OnAttendanceChanged`로 다시 그려진다.
  - **좋은 점:** 수령 버튼이 `UI_UpgradeItem`과 같은 방식(UseCase 호출 → 이벤트로 다시 그리기)으로 동작한다.
  - **좋은 점:** 팝업을 여는 길이 `OnPopupRequested` 하나로 유지된다. 진입, 복귀, 디버그 메뉴(ADR-13)가 모두 같은 이벤트를 쓴다.
  - **단점:** 이벤트가 둘(`OnAttendanceChanged`, `OnPopupRequested`)이라서 구독과 해제를 둘 다 챙겨야 한다.
  - **단점:** `[DefaultExecutionOrder]`와 `Awake` 구독은 프로젝트에서 처음 쓰는 방식이다. 기존 매니저와 UI(`Start` 구독)와 모양이 달라서, 출석 코드를 검수할 때 이 차이를 알고 읽어야 한다.
  - **단점:** 팝업이 닫혀 있어도 루트 오브젝트와 스크립트는 켜져 있다. `Canvas`를 끄는 것만으로 입력이 막히는지는 Play로 확인한다(이슈 1, 이슈 2).

### 3.2 구현 방식

#### ADR-08. 앱 복귀 감지

- **Context:** 복귀할 때 판정하고, 새 날이면서 받을 칸이 있으면 팝업을 연다(스펙 4.1). `OnApplicationFocus(true)`와 `OnApplicationPause(false)`를 함께 쓰면 한 번 복귀할 때 두 번 불릴 수 있다. 에디터와 모바일에서 불리는 방식도 다르다.
- **Decision:**
  - **감지:** `AttendanceManager`가 `OnApplicationFocus(true)` 하나만 받아 복귀 판정을 한다.
  - **확인 방법:** 복귀 때 이벤트를 한 번만 내는지는 EditMode 테스트가 아니라 Play로 확인한다. 에디터에서 포커스를 옮겼다가 돌아오는 것과, 기기에서 앱을 전환하는 것 둘 다 본다.
- **Alternatives:**
  - **`OnApplicationPause(false)`만 쓰기:** 고르지 않았다. 에디터에서는 포커스를 옮겨도 불리지 않아서 Play로 확인하기 어렵다.
  - **둘 다 쓰고 중복을 거르기:** 고르지 않았다. 거르는 상태가 하나 더 생긴다. 판정이 하루 한 번만 새 날을 내므로(스펙 1.3) 두 번 불려도 팝업은 한 번만 뜨지만, 코드만으로는 그 사실이 잘 보이지 않는다.
- **Consequences:**
  - **좋은 점:** 진입 경로가 하나라서 읽기 쉽다.
  - **좋은 점:** 앱 시작 때 `OnApplicationFocus(true)`가 함께 불려도, 진입 판정이 이미 새 날을 소비했으므로 팝업이 두 번 뜨지 않는다.
  - **단점:** 포커스는 잃었지만 일시정지는 되지 않는 경우(예: 모바일 시스템 팝업)에도 판정이 돈다. 판정은 가벼워서 문제는 없지만 불리는 횟수가 늘어난다.
  - **단점:** 복귀 동작은 자동 테스트로 지켜지지 않아서, 고칠 때마다 Play로 다시 확인해야 한다.

#### ADR-09. 주기 확인 간격과 실행 방식

- **Context:** 켜 둔 채 자정이 지나는 경우를 위해 실행 중에 수십 초 간격으로 판정만 한다(스펙 4.1). 매 프레임은 아니다.
- **Decision:** 이슈 6에서 정했다(2026-12-08). 설계는 `Docs/Designs/Attendance/MidnightCheckDesign.md`에 있다.
  - **맡는 곳:** 주기 확인은 `AttendanceManager`가 맡는다(ADR-06).
  - **실행 방식:** 진입 판정 뒤 `Start`에서 코루틴을 시작하고, `WaitForSecondsRealtime`으로 실제 시간을 기다린다.
  - **간격:** 30초. 매니저 안의 상수 `PeriodicCheckIntervalSeconds`로 둔다.
  - **포커스:** 포커스가 있을 때만 판정한다. 포커스 상태는 `OnApplicationFocus` 맨 앞에서 필드에 적고, 처음 값은 `Start`에서 `Application.isFocused`로 채운다.
  - **하는 일:** 새 날이면 저장하고 알리기만 한다. 팝업은 요청하지 않는다(스펙 4.1).
- **Alternatives:**
  - **`Update`의 누적 시간:** 고르지 않았다. 판정은 간격마다지만 시간 계산이 매 프레임 돈다.
  - **Inspector 칸으로 간격 두기:** 고르지 않았다. 씬 수정이 늘고, 기획이 바꿀 값이 아니다.
  - **포커스와 상관없이 판정:** 고르지 않았다. 포커스만 잃고 일시정지는 되지 않는 동안 자정이 지나면, 주기 판정이 새 날을 먼저 써서 복귀 팝업(스펙 5절)이 뜨지 않는다.
  - **매 차례 `Application.isFocused`를 직접 읽기:** 고르지 않았다. 복귀 콜백보다 코루틴이 먼저 도는 프레임에서 복귀 판정이 새 날을 먼저 쓴다는 순서를 보장하지 못한다.
- **Consequences:**
  - **좋은 점:** 간격 사이에는 판정을 부르지 않고, timeScale의 영향을 받지 않는다.
  - **좋은 점:** 진입·복귀와 같은 날짜 경로를 써서 스펙 5절(주기 판정 뒤 복귀 때 팝업 없음)이 따로 코드 없이 지켜진다.
  - **단점:** 자정 뒤 판정이 30초쯤(프레임이 늦으면 더) 늦어진다.
  - **단점:** 주기 실행은 자동 테스트로 지켜지지 않아서, 고칠 때마다 Play로 다시 확인해야 한다.

#### ADR-10. 판정 결과 반환 형태

- **Context:** 세 판정 시점은 같은 판정을 쓰고, 판정은 새 날이었는지를 알려 줘야 한다(스펙 4.1). 매니저는 이 값과 `HasClaimable`로 팝업을 열지 정한다.
- **Decision:** `Attendance.CheckIn(DateTime today)`는 새 날이었으면 `true`를 돌려준다. `Upgrade.TryLevelUp()`이 바뀌었는지를 `bool`로 돌려주는 것과 같다.
- **Alternatives:**
  - **결과 타입(`AttendanceCheckResult { IsNewDay, Unlocked, IsReset }`):** 고르지 않았다. 지금 쓰는 곳은 "새 날이었는가" 하나뿐이다. 나머지 값은 `IReadOnlyAttendance`에서 읽을 수 있다.
  - **반환 없이 이벤트로만 알리기:** 고르지 않았다. 매니저가 시점마다 팝업 조건을 다르게 판단하려면 호출한 자리에서 결과를 바로 알아야 한다.
- **Consequences:**
  - **좋은 점:** 기존 엔티티와 같은 모양이고, 테스트에서 `Assert.That(attendance.CheckIn(day), Is.True)`처럼 바로 확인할 수 있다.
  - **단점:** 나중에 "리셋되었는가" 같은 정보가 필요해지면 반환 형태를 바꿔야 하고, 부르는 곳도 모두 고쳐야 한다.

#### ADR-11. UI 위 누름 차단

- **Context:** `Clicker`는 `Physics2D.OverlapPoint`만 검사해서, UI를 누르면 뒤의 카피바라도 맞는다(스펙 6절, 수정 승인됨). 잠정안은 `EventSystem.current.IsPointerOverGameObject(pointerId)`가 참이면 무시하는 것이다.
- **Decision:** TODO.
  - **정한 것:** 고칠 파일은 `Ingame/Click/Clicker.cs` 하나다.
  - **정하지 않은 것:** 막는 방법을 정하지 않았다.
  - **정하지 않은 이유:** 신형 Input System의 포인터 ID와 `InputSystemUIInputModule` 조합에서 잠정안이 동작하는지 Play로 확인해야 한다. 이번 구조 선택과도 상관이 없다.
- **Alternatives:** TODO. 확인한 뒤 잠정안과 다른 방법(예: UI 레이캐스트 결과를 직접 보는 방법)을 함께 비교해 적는다.
- **Consequences:** TODO. Decision을 정할 때 함께 적는다.

#### ADR-12. 테스트 위치와 대상

- **Context:** 테스트는 `Assets/01_Script/Tests/Editor`에 두고(CLAUDE.md), 기존 테스트는 기능별 폴더(`Account`, `Currency`, `Upgrade`)에 있다. 스펙 8절은 출석 규칙과 깨진 저장값 처리를 EditMode로 검증하라고 한다.
- **Decision:**
  - **위치:** `Assets/01_Script/Tests/Editor/Attendance`에 둔다.
  - **`AttendanceTests`:** `Attendance`의 판정, 누적, 수령, 상한, `7/7` 유지와 리셋, 시계 되돌림, `CheckIn`의 반환값, `Restore`의 정규화를 검증한다.
  - **`KstDateTests`:** `KstDate.FromUtc`의 자정 경계(UTC 14:59와 15:00)를 검증한다.
  - **Play로 확인하는 것:** 매니저의 판정 시점, 복귀 때 이벤트 한 번(ADR-08), 저장 → 지급 순서(ADR-05), 팝업 동작은 EditMode가 아니라 Play로 확인한다. 다음 날 동작은 에디터 디버그 메뉴로 날짜를 넘겨 확인한다(ADR-13).
- **Alternatives:**
  - **PlayMode 테스트로 매니저까지 검증:** 고르지 않았다. 프로젝트에 PlayMode 테스트가 없고, 싱글톤과 PlayerPrefs를 테스트마다 정리해야 한다. 이번 범위에서는 Play 확인으로 대신한다.
- **Consequences:**
  - **좋은 점:** 스펙 8절의 항목이 모두 순수 C# 대상(`Attendance`, `KstDate`)에 걸려 PlayerPrefs 없이 돈다.
  - **단점:** 매니저, 저장소, 유스케이스, UI는 자동 테스트가 없어서, 고칠 때마다 Play 확인을 사람이 챙겨야 한다.

### 3.3 개발 도구

#### ADR-13. 에디터 전용 디버그 메뉴

- **Context:** ADR-08과 ADR-12는 매니저의 판정 시점과 팝업 동작을 Play로 확인하라고 한다. 다음 날, 상한, `7/7` 리셋처럼 날짜가 바뀌어야 보이는 동작을 확인하려면 하루씩 날짜를 넘길 수단이 필요하다. 수단이 없으면 확인할 때마다 기기 시계를 바꿔야 한다.
- **Decision:**
  - **범위:** 에디터 전용 디버그 메뉴를 범위 안에 둔다. 빌드에는 들어가지 않는다.
  - **메뉴:** `AttendanceDebugMenu`(`Assets/01_Script/Outgame/Attendance/Editor`)가 `[MenuItem]`으로 두 명령을 내보낸다. 두 명령 모두 Play 중이고 `AttendanceManager.Instance`가 있을 때만 켠다.
    - **하루 넘기기:** 매니저의 날짜 오프셋을 하루 늘리고, 복귀와 같은 규칙으로 판정한다. 그래서 새 날이고 받을 칸이 있으면 팝업이 뜬다.
    - **출석 초기화:** 로그인한 계정의 상태를 `0/0`, 판정일 없음으로 저장하고 오프셋을 0으로 돌린 뒤, 진입과 같은 규칙으로 판정한다. 새 계정의 첫 진입과 같아진다.
  - **매니저 쪽 진입점:** `AttendanceManager`에 `#if UNITY_EDITOR`로 감싼 `DebugAdvanceDay()`와 `DebugReset()`을 둔다. 판정은 `IDateProvider.Today`에 오프셋을 더한 날짜로 한다. 실제 판정 경로(`CheckIn` → 저장 → 이벤트)를 그대로 지난다.
  - **저장소 계약:** `IAttendanceRepository`는 바꾸지 않는다. 초기화는 기존 `Save`로 빈 상태를 저장한다.
- **Alternatives:**
  - **기기 시계를 바꿔 확인:** 고르지 않았다. 확인할 때마다 OS 설정을 바꿔야 하고, 시계를 되돌리면 스펙 5절 규칙 때문에 실제 날짜가 따라잡을 때까지 새 날이 오지 않는다.
  - **게임 화면에 디버그 버튼 두기:** 고르지 않았다. 빌드에 섞여 들어갈 수 있고, 씬 UI를 하나 더 관리해야 한다.
  - **디버그용 `IDateProvider` 구현을 따로 두고 갈아 끼우기:** 고르지 않았다. 매니저가 구현을 고르는 분기가 런타임 코드에 생기고 파일도 하나 는다. 오프셋 하나면 같은 일을 한다.
  - **PlayerPrefs 값을 직접 고치기:** 고르지 않았다. 매니저가 메모리에 든 `Attendance`와 저장값이 어긋나서 Play 중에는 반영되지 않는다.
- **Consequences:**
  - **좋은 점:** 다음 날, 누적, 상한, `7/7` 리셋, 팝업 조건을 기기 시계 없이 Play 한 번에 차례로 확인할 수 있다.
  - **좋은 점:** 실제 판정 경로를 그대로 지나서 확인한 결과를 믿을 수 있다.
  - **단점:** 런타임 매니저에 `#if UNITY_EDITOR` 코드가 섞인다.
  - **단점:** 오프셋은 저장되지 않는데 판정일은 미래 날짜로 저장된다. 하루 넘기기를 쓴 뒤 그대로 Play를 끝내면, 실제 날짜가 따라잡을 때까지 그 계정에는 새 날이 오지 않는다. 확인을 마치면 출석 초기화를 해야 한다.
  - **단점:** 메뉴 자체는 자동 테스트가 없다.

## 4. Out of Scope

이 장은 확정이다(2026-12-08). 아래 항목은 구현 중에 "있으면 좋겠다"는 생각이 들어도 더하지 않는다. 더하려면 먼저 이 장을 고치는 결정을 받는다.

### 4.1 서버와 저장

- **게임 서버 저장:** 지금은 PlayerPrefs에 저장한다. `IAttendanceRepository` 구현만 바꿔 끼울 수 있게 해 둔다. (스펙 3.1, ADR-03)
- **서버 시간:** 지금은 기기 UTC를 쓴다. 날짜 공급자 `IDateProvider` 구현만 바꿔 끼울 수 있게 해 둔다. `ServerDateProvider`도 미리 만들지 않는다. (스펙 1.2, ADR-02)
- **서버 판정:** 판정은 클라이언트의 `Attendance.CheckIn`이 한다. 서버가 판정하게 바꾸는 일은 이번 범위가 아니다. 그때는 수령 유스케이스를 서버 응답을 기다리게 바꾼다. (ADR-05, ADR-06)
- **비동기 인터페이스:** 서버 전환에 대비해 `Task`나 `Awaitable`을 반환하게 미리 바꾸지 않는다. 지금 계약은 모두 동기다.
- **네트워크 오류 처리 UI:** 서버를 쓰지 않으므로 실패 안내를 만들지 않는다.
- **시계 앞당기기 차단:** 로컬에서는 마지막 실행 시각 기록이나 NTP 확인으로 막지 않는다. 서버 시간 날짜 공급자로 나중에 해결한다. (스펙 5절)
- **지급 중단 복구:** 지급 도중 앱이 꺼져 재화를 덜 받은 경우를 "지급 대기" 값으로 다시 지급하지 않는다. 중복 지급을 막으려고 받아들인 결과다. (스펙 3.2, ADR-05)
- **바퀴 수와 총 출석일 기록:** 저장 값은 스펙 3.1의 세 개뿐이다.
- **저장 데이터 버전 키:** 저장 형식이 바뀔 때를 대비한 버전 값을 미리 넣지 않는다.

### 4.2 규칙과 보상

- **연속 출석 보너스:** 누적 방식이라 연속 출석을 요구하거나 보상하지 않는다. (스펙 1.1)
- **바퀴별 다른 보상:** 모든 바퀴에서 같은 테이블을 쓴다. (스펙 2.1)
- **바퀴 완료 보너스와 배율:** 7일차를 받아도 추가 보상이 없고, 업그레이드 배율도 출석 보상에 적용하지 않는다.
- **칸별 개별 수령:** 받을 칸은 항상 한 번에 모두 받는다. (스펙 1.1)
- **자정 정각 판정:** 자정에 맞춘 타이머를 두지 않는다. 켜 둔 채 자정이 지나면 주기 확인이 판정한다. (스펙 4.1, ADR-09)
- **주기 확인 때 팝업 자동 열기:** 실행 중 자정을 넘기면 판정만 하고 팝업은 열지 않는다. (스펙 4.1)

### 4.3 화면과 조작

- **HUD 버튼 알림 점:** 받을 칸이 있어도 HUD 버튼에 표시를 달지 않는다. X로 닫은 뒤 같은 날 복귀하면 팝업이 뜨지 않으므로(스펙 4.1), 그날 받을 칸은 HUD 버튼으로 열어야 보인다.
- **다음 보상까지 남은 시간:** 카운트다운 없이 "내일 다시 출석해 주세요." 문구만 보여 준다. (스펙 4.4)
- **보상 획득 연출:** 수령 연출은 `Confetti` 한 번뿐이다. 재화가 날아가는 연출이나 토스트를 더하지 않는다. (스펙 4.2)
- **칸이 차례로 체크되는 연출:** 여러 칸을 받으면 한꺼번에 체크로 바뀐다.
- **팝업 열기·닫기 애니메이션:** 팝업은 바로 켜고 끈다.
- **7일차·바퀴 완료 특별 연출:** 7일차도 다른 칸과 같은 슬롯 상태만 쓴다. (스펙 4.3)
- **내일 받을 칸 미리보기:** "아직" 칸은 모두 같은 모습이다. (스펙 4.3)
- **팝업 바깥 누름·뒤로가기로 닫기:** X 버튼으로만 닫는다. (스펙 4.2)
- **수령 버튼 연타 방지 장치:** 두 번째 수령부터 `TryClaim`이 `false`를 돌려주므로 따로 두지 않는다. (ADR-01)
- **팝업이 열린 동안 게임 멈춤:** 오리의 자동 공격은 계속 돈다. UI 위 누름만 카피바라에 닿지 않게 한다. (스펙 4.2, 6절)
- **문구 다국어 처리:** `MessageText` 문구 두 개는 한국어로만 쓴다.

### 4.4 개발과 검증

- **PlayMode 테스트:** 자동 테스트는 EditMode만 쓴다. 매니저, 저장소, 유스케이스, UI는 Play로 확인한다. (ADR-12)
- **보상 테이블 `OnValidate` 경고:** 줄 수 검사는 `Attendance` 생성자만 한다. (ADR-04)
- **출석 로그와 분석 이벤트:** 판정과 수령에 대한 로그나 분석 이벤트를 따로 남기지 않는다. 오류와 경고만 기존 매니저처럼 `Debug.LogWarning`으로 남긴다.

범위 안으로 정한 개발 도구는 하나다.

- **에디터 전용 디버그 메뉴:** 날짜 넘기기와 출석 초기화를 에디터 메뉴로 만든다. 빌드에는 들어가지 않는다. (ADR-13)

### 4.5 게임 전체 범위 밖 (CLAUDE.md)

- 피버, 동료와 동료 탭, 상점·결제·광고, 룰렛·퀘스트, 랭킹·공지·펀챗, 소셜 로그인, 보너스 카피바라, 통계 화면

### 4.6 따로 정할 것

- **폴더 이름 오타:** 해결했다. 스펙 두 파일을 `Docs/features/attendance`로 옮겨 PRD, 이슈 문서와 한 폴더에 두었다. 스펙 7절의 오타 문장은 스펙을 고치지 않기로 했으므로 그대로 남아 있다. (스펙 7절)

## 5. 용어 정의

### 5.1 출석 규칙 용어

| 용어 | 뜻 |
| --- | --- |
| 일차 / 칸 | 출석 보상 한 단위(1~7일차). 한 칸에 보상 하나가 있다 |
| 슬롯 | 칸 하나를 화면에 그리는 UI 오브젝트(`Slot1`~`Slot7`) |
| 바퀴 | 1일차부터 7일차까지 한 번 도는 것 |
| 열린 칸 수 `UnlockedCount` | 이번 바퀴에서 열린 칸의 수(0~7) |
| 받은 칸 수 `ClaimedCount` | 이번 바퀴에서 받은 칸의 수(0~7) |
| 마지막 판정일 `LastCheckedDate` | 마지막으로 새 날로 판정한 KST 날짜. 칸이 열리지 않은 날(상한)도 포함한다 |
| 새 날 | 오늘 KST 날짜 > `LastCheckedDate`이거나, `LastCheckedDate`가 없는 경우 |
| 출석 판정 | 새 날인지 확인하고, 새 날이면 스펙 1.3의 순서대로 칸을 여는 절차 전체 |
| 칸이 열림 | `UnlockedCount`가 1 오르는 것 |
| 받을 칸 | `ClaimedCount` < 일차 ≤ `UnlockedCount`인 칸 |
| 수령 | 받을 칸을 모두 한 번에 받는 것 |
| 상태 표기 `U/C` | `UnlockedCount/ClaimedCount`. 예: `7/7`, `7/3` |
| 상한 | `UnlockedCount == 7` |
| KST | 한국 표준시(UTC+9). 하루가 바뀌는 기준이다 |

### 5.2 기획 용어와 코드 이름

| 기획의 말 | 코드 이름 |
| --- | --- |
| 출석 | AttendanceManager |
| 날짜 공급자 | IDateProvider |
| 골드·젬 | CurrencyType.Gold, CurrencyType.Gem |
| 재화 | Currency |
| 계정 | Account, PlayerId |
| 오리의 자동 공격 | AutoClicker |
