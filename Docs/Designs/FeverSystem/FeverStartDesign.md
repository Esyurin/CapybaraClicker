# 연타로 피버에 들어가 클릭이 세진다 설계 (VS-001)

- **설계 수준:** Level 2 (실행 흐름 중심 구현 가이드)
- **근거 문서:** `Docs/Tasks/FeverSystemTasks.md` VS-001(T-001, T-008, T-003, T-009, T-010, T-011, T-012), `Docs/Specs/FeverSystemSpec.md`, `Docs/ADR/FeverSystem/001`·`002`
- **승인:** 2026-12-09
- **이어지는 설계:** [VS-002 피버 종료](FeverTimeoutDesign.md), [VS-003 게이지 감소](FeverGaugeDecayDesign.md)

## 1. 기능 개요 및 요구사항

카피바라를 직접 누르면 게이지가 찬다. 게이지가 필요 클릭 수에 닿으면 피버가 시작되고, 그 뒤 수동 클릭 대미지가 피버 배수만큼 커진다.

- **시작 조건:**
  - GameScene에 들어오면 게이지 0, 피버 아님으로 시작한다(FR-008, EC-007).
  - 저장하지 않으므로 로그인 이메일을 쓰지 않는다.
- **정상 동작:**
  - 피버가 아닐 때 카피바라에 닿은 수동 타격 하나마다 게이지가 1 오른다(FR-001).
  - 게이지가 필요 클릭 수에 닿으면 바로 피버가 시작된다(FR-002).
  - 게이지를 가득 채운 그 타격은 일반 대미지이고, 배수는 다음 타격부터 붙는다(EC-005).
  - 피버 중 수동 타격 대미지는 최종 클릭 파워 × 피버 배수다. 골드와 대미지 숫자 모두 이 값을 쓴다(FR-003, NFR-001).
  - 피버 중 누름으로는 게이지가 바뀌지 않는다.
  - 자동 공격은 게이지도 배수도 받지 않는다(FR-007).
  - UI 위 누름과 카피바라 밖 누름은 타격이 아니므로 게이지가 오르지 않는다(EC-001, EC-002).
  - 화면에 게이지 바와 피버 중 표시를 보여 준다(FR-009).
- **이 슬라이스의 종료 상태:**
  - 피버는 끝나지 않고 게이지도 줄지 않는다. 시간 진행은 VS-002와 VS-003이 더한다.
  - 의도한 미완성이므로 임시 코드를 남기지 않는다.
- **기획 값:** 필요 클릭 수, 피버 배수, 지속 시간, 감소 대기 시간, 초당 감소량. 다섯 값을 여기서 모두 정의한다(FR-010).
  - 지속 시간과 감소 값은 VS-002, VS-003에서 쓰인다.
  - 범위 검증은 지금 다섯 값 모두에 건다.
- **제외 범위:**
  - 피버 종료와 게이지 감소
  - 피버 전용 연출
  - 저장
  - 피버 중 표시의 최종 모양. Spec 10절에서 UI 작업 때 정하기로 했다. 이 설계는 표시 오브젝트를 켜고 끄기만 한다.

## 2. 기존 코드 분석 및 변경 범위

### 2.1 확인한 사실 (지금 코드)

- **`Clicker`** (`Assets/01_Script/Ingame/Click/Clicker.cs`)
  - `Update`에서 이번 프레임에 누른 포인터를 읽는다.
  - 다음 순서로 누름을 거른다.
    1. UI 레이캐스트에 결과가 **하나라도** 있으면 UI 위 누름으로 보고 돌아간다.
    2. `Physics2D.OverlapPoint`로 콜라이더를 찾는다.
    3. 그 콜라이더에 `Capybara`가 없으면 돌아간다.
  - 거르기를 통과하면 `new ClickInfo(UpgradeManager.Instance.ClickPower, worldPosition, ClickType.Manual)`을 만들어 `capybara.Hit`에 넘긴다.
- **`Capybara.Hit`:**
  - 대미지가 0 이하면 돌아간다.
  - 대미지만큼 골드를 더한 뒤(`CurrencyManager.Add`) 피드백을 모두 재생한다.
- **대미지 숫자:** `DamageFloaterFeedback`도 같은 `ClickInfo.Damage`를 쓴다. 그래서 대미지에 배수를 곱해 넘기면 NFR-001이 그대로 지켜진다.
- **`AutoClicker`:** 별도 경로로 `ClickInfo(Auto)`를 만든다. 고치지 않는다.
- **`SingletonBehaviour<T>`:**
  - `private Awake`에서 인스턴스를 등록하고 `OnAwake`를 부른다.
  - `private OnDestroy`에서 인스턴스를 비운다.
  - 하위 클래스가 `Awake`나 `OnDestroy`를 직접 만들면 이 동작을 가리므로 만들지 않는다.
- **기존 패턴:**
  - `Upgrade`는 `[Serializable] UpgradeSpec`을 받아 생성자에서 값 범위를 검사하고 예외를 던진다. `UpgradeSpecTableSO`는 그 값을 담기만 한다.
  - `UpgradeTests`는 `JsonUtility.FromJson`으로 private 직렬화 필드를 채워 기획 값을 만든다.
  - `UI_Currency`는 다음과 같이 이벤트를 다룬다.
    - `Start`에서 구독하고 처음 상태를 한 번 그린다.
    - `OnDestroy`에서 매니저가 이미 사라졌으면 넘어가고, 아니면 구독을 끊는다.
- **GameScene 구성:**
  - 매니저는 `--- Manager ---` 아래에 있다(`CurrencyManager`, `UpgradeManager`, `AttendanceManager`, `BGM`).
  - HUD는 `--- UI ---/HUD`다. `Canvas`, `CanvasScaler`, `GraphicRaycaster`가 있고, 자식은 `TopBar`(골드·젬·출석 버튼)와 `Panel`이다.
- **패키지:** Odin Inspector는 설치되어 있지 않다. Unity 기본 Attribute만 쓴다.
- **어셈블리 정의:** 없다. 테스트는 `Assembly-CSharp-Editor`에서 런타임 타입을 바로 참조한다.

### 2.2 생성·수정 파일

| 파일 | 작업 | Task |
| --- | --- | --- |
| `Assets/01_Script/Ingame/Fever/FeverSpec.cs` | 새로 만듦. 기획 값 다섯 개 | T-001 |
| `Assets/01_Script/Ingame/Fever/FeverSpecSO.cs` | 새로 만듦. `FeverSpec`을 담는 에셋 타입 | T-001 |
| `Assets/01_Script/Ingame/Fever/Fever.cs` | 새로 만듦. 모으기와 피버 시작 규칙 | T-008 |
| `Assets/01_Script/Tests/Editor/Fever/FeverTests.cs` | 새로 만듦 | T-008 |
| `Assets/07_Data/FeverSpec.asset` | 에디터에서 만듦 | T-003 |
| `Assets/01_Script/Ingame/Fever/FeverManager.cs` | 새로 만듦 | T-009 |
| `Assets/01_Script/Ingame/Click/Clicker.cs` | 수정. 배수 적용과 타격 등록 | T-010 |
| `Assets/01_Script/UI/Fever/UI_FeverGauge.cs` | 새로 만듦 | T-011 |
| `Assets/00_Scene/GameScene.unity` | `FeverManager` 오브젝트, HUD 게이지 UI | T-009, T-011 |

**Tasks와 다른 점:** T-001은 SO에 필드 다섯 개를 직접 두라고 적었다. 승인된 결정에 따라 필드는 `FeverSpec`에 두고, SO는 그것을 하나 담는다. `Fever`가 ScriptableObject에 의존하지 않게 하고, `Upgrade` 구조와 맞추기 위해서다.

**고치지 않는 것:** `Capybara`, `AutoClicker`, `FeedbackContainer`, `IFeedback`, `UpgradeManager`, `CurrencyManager`

## 3. 전체 실행 흐름 및 설계 구조

### 3.1 흐름

```mermaid
sequenceDiagram
    participant C as Clicker
    participant FM as FeverManager
    participant F as Fever
    participant Cap as Capybara
    participant UI as UI_FeverGauge
    Note over FM,F: GameScene Awake: 기획 값으로 Fever 생성 (게이지 0)
    Note over UI,FM: Start: 상태 변경 구독, 처음 상태 그림
    C->>C: 누름이 UI 위·카피바라 밖이면 끝
    C->>FM: 현재 배수 읽기 (Multiplier)
    C->>Cap: 최종 클릭 파워 × 배수로 타격 (Hit)
    C->>FM: 수동 타격 등록 (RegisterManualHit)
    FM->>F: 등록 (Fever.RegisterManualHit)
    F-->>FM: 상태가 바뀌었으면 참
    FM-->>UI: 바뀌었으면 상태 변경 알림 → 다시 그림
```

### 3.2 소유권과 설계 원칙

- **상태 소유:**
  - 게이지와 피버 여부는 `Fever`만 바꾼다.
  - `FeverManager`는 `Fever`를 들고, 바깥에는 읽기 전용 값과 등록 메서드만 내보낸다.
  - 화면은 상태 변경 알림을 받았을 때만 매니저 값을 읽는다(`CLAUDE.md` 「인게임 구조」).
- **배수 읽기 → 타격 → 등록 순서 (ADR-001):**
  - `Clicker`는 타격 전에 배수를 읽고 타격 뒤에 등록한다.
  - 그래서 게이지를 채운 타격은 피버 시작 전 배수(1)로 계산된다. EC-005가 별도 분기 없이 지켜진다.
- **알림 형태:**
  - 상태 변경 알림은 인자 없는 이벤트다. 받은 쪽은 매니저의 프로퍼티를 읽는다.
  - 화면이 읽을 값은 비율과 피버 여부 둘뿐이다. 그래서 읽기 전용 인터페이스를 따로 만들지 않는다.
- **기획 값 형태 (승인 결정):** `Fever`는 직렬화 클래스인 `FeverSpec`만 받는다. `FeverSpecSO`는 그것을 담는 에셋이고, 매니저가 꺼내 넘긴다.
- **게이지는 소수 값:** VS-003의 감소는 경과 시간(초) × 초당 감소량이라 소수가 나온다. 그래서 게이지는 처음부터 `float`로 둔다. 수동 타격은 정확히 1씩 더한다.
- **실패 처리의 책임:**
  - 기획 값의 범위는 `Fever` 생성자가 검사한다(승인 결정). `Fever`가 규칙의 불변식을 가진 쪽이고, EditMode 테스트로 보호된다. 필요 클릭 수 0이나 지속 시간 0은 비율 계산을 0으로 나누기로 만들어 UI에 NaN을 넣는다.
  - 에셋 칸이 비었는지는 매니저가 `OnAwake`에서 확인한다. 빈 채로 진행하면 이후 모든 수동 클릭이 실패하므로 예외로 드러낸다. `UpgradeManager`와 같은 방식이다.
  - Inspector의 `[Min]`은 편집 중 실수를 줄이는 보조 장치이고, 런타임 검증을 대신하지 않는다.
  - `Clicker`와 UI는 매니저가 씬에 있다는 구성 계약을 믿고 따로 검사하지 않는다(ADR-001 Consequences). 예외는 하나다. UI의 구독 해제는 씬을 내릴 때 매니저가 먼저 사라질 수 있으므로 `UI_Currency`처럼 확인한다.

## 4. 단계별 구현 가이드

### 4.1 기획 값 타입 (T-001)

```csharp
// Assets/01_Script/Ingame/Fever/FeverSpec.cs  (새 파일)
using System;
using UnityEngine;

[Serializable]
public class FeverSpec
{
    [SerializeField, Min(1)] private int _requiredClickCount = 50;
    [SerializeField, Min(1f)] private float _multiplier = 3f;
    [SerializeField, Min(0f)] private float _durationSeconds = 10f;
    [SerializeField, Min(0f)] private float _decayDelaySeconds = 1f;
    [SerializeField, Min(0f)] private float _decayPerSecond = 10f;

    public int RequiredClickCount => _requiredClickCount;
    public float Multiplier => _multiplier;
    public float DurationSeconds => _durationSeconds;
    public float DecayDelaySeconds => _decayDelaySeconds;
    public float DecayPerSecond => _decayPerSecond;
}
```

```csharp
// Assets/01_Script/Ingame/Fever/FeverSpecSO.cs  (새 파일)
using UnityEngine;

[CreateAssetMenu(fileName = "FeverSpec", menuName = "CapybaraClicker/Fever Spec")]
public class FeverSpecSO : ScriptableObject
{
    [SerializeField] private FeverSpec _spec = new FeverSpec();

    public FeverSpec Spec => _spec;
}
```

- **값의 단위:**
  - 필요 클릭 수: 수동 타격 횟수
  - 배수: 배
  - 지속 시간, 감소 대기 시간: 게임 시간(초)
  - 초당 감소량: 게이지 칸/초
- **필드 기본값:** Spec 5.4절의 초기 제안이다. 에셋을 새로 만들면 그 값으로 시작한다.
- **배수의 타입:**
  - `float`로 둔다. `Min`의 Inspector 제약이 int와 float를 대상으로 하기 때문이다.
  - 대미지 계산에서 `double` 클릭 파워에 곱해지므로 정밀도 문제는 없다.
- **지속 시간의 `[Min(0f)]`:** "0 초과"를 정확히 표현하지 못한다. 0은 4.2의 생성자 검증이 막는다.

### 4.2 `Fever` 엔티티: 생성과 읽기 값 (T-008)

```csharp
// Assets/01_Script/Ingame/Fever/Fever.cs  (새 파일, using System만 쓴다)
public class Fever
{
    private readonly FeverSpec _spec;

    public float Gauge { get; private set; }
    public bool IsActive { get; private set; }

    public float Multiplier => IsActive ? _spec.Multiplier : 1f;
    public float GaugeRatio => IsActive ? 1f : Gauge / _spec.RequiredClickCount;

    public Fever(FeverSpec spec);
    public bool RegisterManualHit();
}
```

- **게이지:** 모으는 중의 게이지 값(칸)이다. 피버가 끝나기 전까지는 피버가 시작된 순간의 값을 그대로 둔다.
- **피버 여부:** 피버 중이면 참이다.
- **배수:** 피버 중이면 기획 배수, 아니면 1이다.
- **게이지 비율:**
  - 화면의 바 채움(0~1)이다. 모으는 중에는 게이지 ÷ 필요 클릭 수다.
  - 피버 중에는 이 슬라이스에서 1로 둔다. VS-002에서 남은 시간 비율로 바뀐다.

#### 생성자 `Fever(FeverSpec spec)`

1. 기획 값이 없으면 인자 없음 예외(`ArgumentNullException`)를 던진다.
2. 필요 클릭 수가 1보다 작으면 인자 예외를 던진다. 메시지에 지금 값을 적는다.
3. 피버 배수가 1 이상의 유한한 수가 아니면 인자 예외를 던진다.
4. 지속 시간이 0보다 큰 유한한 수가 아니면 인자 예외를 던진다.
5. 감소 대기 시간이 0 이상의 유한한 수가 아니면 인자 예외를 던진다.
6. 초당 감소량이 0 이상의 유한한 수가 아니면 인자 예외를 던진다.
7. 기획 값을 보관한다. 게이지 0, 피버 아님은 기본값 그대로 둔다.

"유한한 수가 아니면"은 `Upgrade`처럼 비교식을 부정하는 방식으로 쓴다. 그래야 NaN도 함께 걸러진다.

#### 수동 타격 등록 `RegisterManualHit()`

반환값은 이번 등록으로 상태가 바뀌었는지다.

1. 피버 중이면 아무것도 바꾸지 않고 거짓을 돌려준다(FR-005).
2. 게이지를 1 올린다.
3. 게이지가 필요 클릭 수 이상이면 피버를 시작한다(FR-002).
4. 참을 돌려준다.

### 4.3 `Fever` EditMode 테스트 (T-008)

```csharp
// Assets/01_Script/Tests/Editor/Fever/FeverTests.cs  (새 파일)
public class FeverTests
{
    private const int RequiredClickCount = 50;
    private const float Multiplier = 3f;
    private const float DurationSeconds = 10f;
    private const float DecayDelaySeconds = 1f;
    private const float DecayPerSecond = 10f;

    private static FeverSpec CreateSpec(int requiredClickCount = RequiredClickCount, float multiplier = Multiplier,
        float durationSeconds = DurationSeconds, float decayDelaySeconds = DecayDelaySeconds, float decayPerSecond = DecayPerSecond);
    private static Fever CreateFeverWithGauge(int gauge);
}
```

- **기획 값 만들기:**
  - `UpgradeTests`처럼 private 직렬화 필드 이름으로 JSON을 만들고, `JsonUtility.FromJson`으로 기획 값을 만든다.
  - 숫자는 `CultureInfo.InvariantCulture`로 적는다.
- **게이지를 채운 엔티티 만들기:** 기본 기획 값으로 엔티티를 만들고, 원하는 횟수만큼 수동 타격을 등록한다(`RegisterManualHit`). VS-003 테스트도 이 도우미를 쓴다.

테스트 목록(메서드 이름은 기존 테스트처럼 한국어로 쓴다):

| 테스트 | 확인 |
| --- | --- |
| 처음 상태 | 게이지 0, 피버 아님, 배수 1, 비율 0 |
| 한 번 등록 | 참을 돌려주고, 게이지 1, 비율 1/50 (AC-002) |
| 필요 클릭 수 −1번 등록 | 피버 아님, 배수 1 |
| 필요 클릭 수번째 등록 | 그 등록이 참을 돌려주고 피버 시작, 배수 3, 비율 1 (EC-005) |
| 피버 중 등록 | 거짓을 돌려주고, 게이지·피버 여부가 그대로 |
| 기획 값 없음 | `ArgumentNullException` |
| 범위를 벗어난 기획 값 | `[TestCase]` 다섯 개(필요 클릭 수 0, 배수 0.5, 지속 시간 0, 감소 대기 −1, 감소량 −1)마다 `ArgumentException` |
| 필요 클릭 수 5 | 다섯 번째 등록으로 피버 시작 (AC-011의 규칙 쪽 확인) |

### 4.4 기획 값 에셋 (T-003)

- **만들기:** Project 창의 `Assets/07_Data`에서 Create → CapybaraClicker → Fever Spec을 고르고 이름을 `FeverSpec`으로 한다.
- **값:** 필요 클릭 수 50, 배수 3, 지속 시간 10, 감소 대기 1, 초당 감소량 10이다. 필드 기본값과 같으므로 확인만 한다.

### 4.5 `FeverManager`: 생성과 타격 받기 (T-009)

```csharp
// Assets/01_Script/Ingame/Fever/FeverManager.cs  (새 파일)
using System;
using UnityEngine;

public class FeverManager : SingletonBehaviour<FeverManager>
{
    [SerializeField] private FeverSpecSO _specAsset;

    private Fever _fever;

    public event Action OnFeverChanged;

    public float Gauge => _fever.Gauge;
    public float GaugeRatio => _fever.GaugeRatio;
    public bool IsFeverActive => _fever.IsActive;
    public float Multiplier => _fever.Multiplier;

    protected override void OnAwake();
    public void RegisterManualHit();
}
```

- **게이지:** 화면은 쓰지 않는다. Play 확인 때 eval로 게이지 칸 수를 읽는 데 쓴다(T-012).
- **`Awake`·`OnDestroy` 금지:** 2.1에 적은 대로 이 클래스에서 만들지 않는다.

#### `OnAwake()`

1. 기획 값 에셋 칸이 비어 있으면 잘못된 작업 예외(`InvalidOperationException`)를 던진다. 메시지에 오브젝트 이름을 넣는다.
2. 에셋에 담긴 기획 값으로 엔티티를 만든다(`Fever` 생성자). 범위 오류는 생성자의 예외가 그대로 드러낸다.

로그인 이메일 확인과 저장소 생성은 하지 않는다(FR-008). 씬에 들어올 때마다 새로 만들어지므로 재진입 초기화도 따로 하지 않는다(EC-007).

#### `RegisterManualHit()`

1. 엔티티에 수동 타격을 등록한다(`Fever.RegisterManualHit`).
2. 상태가 바뀌었으면 상태 변경 알림을 낸다.

#### 에디터 작업

- **오브젝트:** GameScene의 `--- Manager ---` 아래에 빈 오브젝트 `FeverManager`를 만들고 `FeverManager` 컴포넌트를 붙인다.
- **연결:** Spec Asset 칸에 `Assets/07_Data/FeverSpec.asset`을 넣는다.
- **실행 순서:** 설정하지 않는다.
  - 같은 씬의 `Clicker.Update`와 UI의 `Start`는 모든 `Awake`가 끝난 뒤에 돈다.
  - 그래서 그 시점에는 매니저 인스턴스와 엔티티가 이미 준비되어 있다.

### 4.6 `Clicker`에 피버 연결 (T-010)

```csharp
// Assets/01_Script/Ingame/Click/Clicker.cs  (기존 메서드, 본문 끝부분을 고친다)
private void Update();

// 참조만 하는 기존 선언
public void Capybara.Hit(ClickInfo clickInfo);      // 골드 추가와 피드백 재생
public double UpgradeManager.ClickPower { get; }    // 업그레이드가 모두 반영된 최종 클릭 파워
```

누름을 거르는 앞부분은 그대로다. 카피바라를 찾은 뒤의 처리만 바뀐다.

1. 포인터가 없거나 이번 프레임에 누르지 않았으면 끝낸다. 기존 그대로다.
2. 누른 위치에 UI가 있으면 끝낸다. 기존 그대로다.
3. 누른 위치에 카피바라가 없으면 끝낸다. 기존 그대로다.
4. 최종 클릭 파워에 피버 매니저의 현재 배수를 곱해 대미지를 구한다. 배수는 반드시 타격 전에 읽는다.
5. 그 대미지, 누른 월드 좌표, 수동 클릭 종류로 클릭 정보를 만들어 카피바라를 때린다(`Capybara.Hit`).
6. 피버 매니저에 수동 타격 1회를 등록한다(`FeverManager.RegisterManualHit`).

5와 6의 순서를 바꾸지 않는다. 6이 피버를 시작하더라도, 이번 타격의 대미지는 4에서 이미 1배로 정해졌다(EC-005).

### 4.7 피버 게이지 UI (T-011)

```csharp
// Assets/01_Script/UI/Fever/UI_FeverGauge.cs  (새 파일)
using UnityEngine;
using UnityEngine.UI;

public class UI_FeverGauge : MonoBehaviour
{
    [SerializeField] private Image _fillImage;
    [SerializeField] private GameObject _feverIndicator;

    private void Start();
    private void OnDestroy();
    private void Refresh();
}
```

#### `Start()`

1. 피버 매니저의 상태 변경 알림을 구독해, 알림이 오면 다시 그리게 한다(`Refresh`).
2. 처음 상태를 한 번 그린다(`Refresh`).

#### `OnDestroy()`

1. 피버 매니저가 이미 사라졌으면 끝낸다. 씬을 내릴 때 파괴 순서가 정해져 있지 않기 때문이다.
2. 상태 변경 알림 구독을 끊는다.

#### `Refresh()`

1. 채움 이미지의 채움 양을 매니저의 게이지 비율로 바꾼다.
2. 피버 중 표시 오브젝트를 피버 여부에 맞춰 켜거나 끈다.

`Update`에서 값을 읽지 않는다.

#### 에디터 작업

코드로 UI를 만들지 않는다. GameScene `--- UI ---/HUD` 아래에서 작업한다.

- **배치할 오브젝트:**
  - `FeverGauge`: 빈 UI 오브젝트. `UI_FeverGauge`를 붙인다. `TopBar` 바로 아래, 카피바라 위쪽의 빈 자리에 가로로 길게 둔다.
  - `FeverGauge/Background`: 바 바탕 `Image`
  - `FeverGauge/Fill`: 채움 `Image`
    - Source Image에 스프라이트를 넣는다. 비어 있으면 Image Type 항목이 보이지 않는다. 기본 `UISprite`나 프로젝트의 바 스프라이트를 쓴다.
    - Image Type Filled, Fill Method Horizontal, Fill Origin Left, Fill Amount 0
  - `FeverGauge/FeverIndicator`: 임시 표시
    - `TextMeshProUGUI`로 "FEVER"를 적는다. 폰트는 기존 HUD 글자와 같은 에셋을 쓴다.
    - 씬에서는 꺼 둔다.
    - 최종 모양은 Pending Decision이다. 바꿔도 이 오브젝트를 켜고 끄는 계약만 지키면 된다.
- **Raycast Target:** 위 Graphic의 Raycast Target을 **모두 끈다.**
  - `Clicker`는 UI 레이캐스트에 무엇이든 걸리면 누름을 무시한다.
  - 켜 두면 게이지와 겹친 곳에서 카피바라 타격이 막힌다.
- **연결:** `UI_FeverGauge`의 Fill Image 칸에 `Fill`을, Fever Indicator 칸에 `FeverIndicator`를 넣는다.
- **확인:** Game 뷰를 1080×2400 세로로 두고 확인한다.
  - 게이지가 골드 표시, 출석 버튼, 카피바라, 하단 패널을 가리지 않아야 한다.
  - 해상도를 바꿔도 위쪽에 붙어 있어야 한다. 앵커는 위쪽 가로 늘이기로 둔다.

### 4.8 마무리

- **서식 검사:** `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과시킨다.
- **컴파일:** Console에 컴파일 오류가 없어야 한다.
- **테스트:** EditMode 테스트 전체(기존 + `FeverTests`)가 통과해야 한다.
- **주석:** 새 클래스마다 한 줄 설명을 달고, 메서드 단계마다 한국어 주석을 단다(`CLAUDE.md`).

## 5. 검증 기준 및 테스트 시나리오

- **규칙의 경계:** 4.3의 EditMode 테스트로 확인한다.
- **Play 확인 (T-012):** 아래 시나리오로 한다.
  - 값은 eval로 읽는다. 피버 매니저의 게이지·피버 여부·배수, 업그레이드 매니저의 최종 클릭·자동 파워, 재화 매니저의 골드다.
  - 클릭 파워가 10이 아니면, AC-003과 AC-013의 숫자는 "읽은 최종 클릭 파워 × 3"과 "× 1"로 바꿔 본다.

### 5.1 정상

- [ ] **연타로 피버 시작 (AC-001, AC-010)**
  - **실행 조건:** 로그인 후 GameScene에 들어왔다.
  - **수행 행동:**
    - 먼저 화면을 본다.
    - 그다음 카피바라를 50번 누른다.
  - **예상 결과:**
    - 진입 직후 게이지 바는 비어 있고 FEVER 표시는 꺼져 있다.
    - 누를수록 바가 찬다.
    - 50번째 누름에서 바가 가득 차고 FEVER 표시가 켜진다.
- [ ] **한 번 누름 (AC-002)**
  - **실행 조건:** 게이지 0, 피버 아님
  - **수행 행동:** 카피바라를 한 번 누른다.
  - **예상 결과:** 매니저 게이지가 1이다.
- [ ] **피버 중 대미지 (AC-003, NFR-001)**
  - **실행 조건:** 피버 중이다. 최종 클릭 파워를 읽어 둔다.
  - **수행 행동:** 카피바라를 한 번 누른다.
  - **예상 결과:**
    - 골드 증가량과 대미지 숫자가 모두 최종 클릭 파워 × 3이다.
    - 게이지는 그대로다.
- [ ] **기획 값 변경 (AC-011)**
  - **실행 조건:** Play 전에 `FeverSpec.asset`의 필요 클릭 수를 5로 바꾼다.
  - **수행 행동:** Play한 뒤 카피바라를 5번 누른다.
  - **예상 결과:** 다섯 번째 누름에서 피버가 시작된다.
  - **정리:** 확인한 뒤 값을 50으로 되돌린다. 에디터에서 바꾼 에셋 값은 Play를 멈춰도 남는다.

### 5.2 경계

- [ ] **게이지를 채운 타격 (AC-013, EC-005)**
  - **실행 조건:** 게이지 49
  - **수행 행동:** 카피바라를 한 번 누른다.
  - **예상 결과:**
    - 골드가 최종 클릭 파워 × 1만큼 늘고, 대미지 숫자도 같다.
    - 피버가 시작된다.
    - 다음 누름부터 × 3이다.
- [ ] **자동 공격 (AC-008, FR-007)**
  - **실행 조건:**
    - 피버 중이고, 누르지 않는다.
    - 같은 확인을 피버 아님, 게이지 0에서도 한다.
  - **수행 행동:** 오리 자동 공격이 한 번 일어날 때까지 기다린다.
  - **예상 결과:**
    - 골드 증가량이 자동 파워와 같다.
    - 게이지와 피버 여부가 바뀌지 않는다.
- [ ] **재진입 (AC-009, EC-007)**
  - **실행 조건:** 게이지 30, 또는 피버 중
  - **수행 행동:** eval로 GameScene을 다시 불러온다. `AccountManager`는 `DontDestroyOnLoad`로 남는다.
  - **예상 결과:**
    - 게이지 0, 피버 아님이다.
    - 바는 비어 있고 FEVER 표시는 꺼져 있다.

### 5.3 예외 입력

- [ ] **출석 팝업 위 누름 (AC-012, EC-001)**
  - **실행 조건:** 게이지 10. HUD의 출석 버튼으로 팝업을 연다.
  - **수행 행동:** 팝업 위를 누른다.
  - **예상 결과:** 게이지 10, 골드가 그대로다.
- [ ] **카피바라 밖 누름 (EC-002)**
  - **실행 조건:** 게이지 10
  - **수행 행동:** 배경 같은 빈 곳을 누른다.
  - **예상 결과:** 게이지와 골드가 그대로다.
- [ ] **게이지 위 누름**
  - **실행 조건:** 게이지 UI가 놓인 자리
  - **수행 행동:** 게이지 바 위를 누른다.
  - **예상 결과:** 타격이 일어나지 않는다. 그 자리에 카피바라가 없으므로 맞는 동작이다.
  - **추가 확인:** 카피바라와 겹치는 곳이 있다면, 그 부분을 눌렀을 때 타격이 되는지 본다. Raycast Target이 꺼졌는지 확인하는 단계다.

### 5.4 회귀

- [ ] 자동 공격으로 골드가 계속 오른다.
- [ ] 출석 팝업이 열리고 수령된다.
- [ ] 업그레이드를 사면 최종 클릭 파워가 바뀌고, 피버 대미지에도 그 값이 반영된다.
