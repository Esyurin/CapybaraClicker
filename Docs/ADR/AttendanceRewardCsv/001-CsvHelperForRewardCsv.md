# ADR-001. 출석 보상 CSV는 CsvHelper DLL로 읽고, 열은 머리글 이름으로 하나씩 꺼낸다

## Status

Accepted (2026-12-10)

## References

- Spec: `Docs/Specs/AttendanceRewardCsvSpec.md` 5.2절
- 요구사항: FR-002, NFR-003, EC-003~EC-008, EC-014, EC-015, AC-007
- 관련 ADR: [ADR-002](002-RewardLoadingFlow.md)

## Context

서버가 주는 CSV를 Spec 5.2절 규칙으로 읽어야 한다. 사용자는 CsvHelper(https://joshclose.github.io/CsvHelper/)를 권장했다.

확인한 사실:

- 프로젝트에 asmdef가 없다. 게임 코드는 `Assembly-CSharp`, `Editor` 폴더의 테스트는 `Assembly-CSharp-Editor`에 들어간다.
- Api Compatibility Level은 .NET Standard 2.1이다 (`ProjectSettings.asset`의 `apiCompatibilityLevel: 6`).
- NuGet 패키지를 Unity로 들여오는 도구(NuGetForUnity 등)는 설치되어 있지 않다. `Assets/Plugins`에는 DOTween만 있다.
- 지금 서버 CSV는 따옴표나 쉼표가 든 값이 없는 세 열짜리 7줄이다. 맨 앞에 BOM이 있고 줄바꿈은 CRLF다.

확인하지 못한 것 (설치 때 확인):

- 쓸 CsvHelper 버전의 `netstandard2.1` 빌드가 다른 DLL 없이 동작하는지
- IL2CPP 빌드에서 동작하는지 (이번 시험은 PC 에디터만 한다. Spec OQ-05)

## Alternatives

| 대안 | 장점 | 단점 | 기존 시스템 영향 |
| --- | --- | --- | --- |
| A. CsvHelper DLL을 `Assets/Plugins/CsvHelper`에 직접 넣고, 머리글 이름으로 열을 하나씩 꺼내 검사한다 | 사용자 권장을 따른다. 따옴표·BOM·줄바꿈·공백·빈 줄 처리를 라이브러리가 맡는다. 클래스 자동 매핑(리플렉션·식 트리)을 쓰지 않아 IL2CPP 코드 제거 위험이 작다. | 외부 DLL과 라이선스 고지를 관리해야 한다. 버전을 손으로 올린다. | `Assets/Plugins`에 DLL 추가 |
| B. A와 같지만 `GetRecords<T>` 자동 매핑을 쓴다 | 코드가 가장 짧다. | 칸마다 어떤 규칙을 어겼는지 남기기 어렵다(NFR-004). IL2CPP에서 리플렉션 대상이 잘려 나갈 수 있어 `link.xml`이 필요하다. | A와 같음 + `link.xml` |
| C. NuGetForUnity를 설치해 CsvHelper를 들여온다 | 버전 올리기가 쉽다. | 패키지 하나를 더 들인다. 이 기능 하나에는 과하다. | `Packages/manifest.json` 변경 |
| D. 직접 파서를 쓴다 (줄·쉼표로 자르기) | 외부 의존이 없다. | 사용자 권장과 다르다. BOM·CRLF·공백·따옴표를 손으로 처리해야 한다. | 없음 |

## Decision

A를 택한다.

- NuGet에서 받은 CsvHelper 패키지의 `lib/netstandard2.1/CsvHelper.dll`을 `Assets/Plugins/CsvHelper/`에 넣는다. 버전은 설치 때 최신 안정판으로 정하고 Tasks에 적는다.
- 라이선스 파일을 DLL 옆에 함께 둔다.
- 읽기 설정:
  - 문화권은 `InvariantCulture` (`amount` 소수점 `.`)
  - 머리글 있음, 머리글과 값의 앞뒤 공백 제거, 빈 줄 무시
  - 머리글 이름 대소문자는 구분한다(`day`, `type`, `amount`)
- 줄마다 `day`, `type`, `amount`를 머리글 이름으로 꺼내 직접 검사한다. 자동 매핑(`GetRecords<T>`)은 쓰지 않는다.
- `type`은 `Gold`, `Gem` 두 글자만 받는다(대소문자 구분). 열거형 이름 변환에 맡기지 않는다. `Count`나 숫자 문자열이 통과하지 않게 하려는 것이다.
- 맨 앞 BOM이 글자로 남아 들어와도 머리글이 맞게 읽히는지 테스트로 확인한다.

## Rationale

- 사용자 권장을 따르면서, 이번 기능에 필요한 것(문자열 하나 읽기)만 쓴다.
- 칸을 하나씩 꺼내야 Spec 5.2절의 규칙마다 어떤 규칙을 어겼는지 로그에 남길 수 있다(NFR-004).
- DLL 하나만 넣으면 asmdef가 없는 지금 구조에서 게임 코드와 EditMode 테스트가 모두 바로 참조한다.

## Consequences

- **기대 효과:** CSV 표기 차이(BOM, 줄바꿈, 공백, 빈 줄)를 라이브러리가 흡수한다. 규칙 검사는 우리 코드가 맡아 테스트로 보호한다.
- **감수할 점:** DLL을 손으로 관리한다. 버전을 올릴 때는 DLL을 바꾸고 파싱 테스트를 다시 돌린다.
- **기존 시스템 영향:** `Assets/Plugins/CsvHelper/`가 생긴다. `Tools/Lint/Lint.csproj`는 스크립트 스타일만 검사하므로 영향이 없을 것으로 본다(설치 뒤 검사로 확인).
- **향후 고려:** 모바일 IL2CPP 빌드를 하게 되면 그때 동작을 확인한다. 자동 매핑을 쓰지 않으므로 `link.xml`은 필요하지 않을 것으로 본다(추정).
