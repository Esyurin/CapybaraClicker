# GameAtlas

게임 개발자를 위한 레퍼런스 탐색·수집 앱입니다. IGDB의 게임 메타데이터·스크린샷·아트워크를 찾아보고, 프로젝트별 컬렉션에 게임·이미지 레퍼런스를 메모·태그와 함께 저장합니다. CapybaraClicker 프로젝트 안에 있지만 게임 코드와 독립된 씬·어셈블리로 동작합니다.

## 실행 방법

### Unity Editor

1. `Assets/GameAtlas/Scenes/GameAtlas.unity`를 엽니다.
2. Game 뷰 해상도를 1920×1080(또는 16:9)으로 둡니다.
3. Play를 누릅니다.

### Windows 빌드

- 빌드 프로필: `Assets/GameAtlas/Settings/GameAtlas Windows.asset` (씬 목록에 GameAtlas 씬만 있음, 전역 Build Settings는 바꾸지 않음)
- File > Build Profiles에서 이 프로필을 골라 Build 하거나, 에디터 스크립트로 `BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions { buildProfile = ..., locationPathName = "Builds/GameAtlas/GameAtlas.exe" })`
- 창 모드로 실행: `GameAtlas.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900`

## IGDB 인증 설정

IGDB는 Twitch OAuth Client Credentials로 인증합니다.

1. https://dev.twitch.tv/console/apps 에서 앱을 등록합니다 (OAuth Redirect URL은 `http://localhost`, Category는 아무거나, Client Type은 Confidential).
2. Client ID와 Client Secret을 발급받습니다.
3. 다음 둘 중 하나로 넣습니다.
   - **환경 변수(권장)**: 사용자 환경 변수 `IGDB_CLIENT_ID`, `IGDB_CLIENT_SECRET`을 지정하고 Unity Hub/Editor(또는 빌드 exe)를 다시 실행합니다. 시작할 때 자동으로 읽고 실제 IGDB 모드로 시작합니다.
     ```powershell
     [Environment]::SetEnvironmentVariable("IGDB_CLIENT_ID", "<id>", "User")
     [Environment]::SetEnvironmentVariable("IGDB_CLIENT_SECRET", "<secret>", "User")
     ```
   - **세션 입력**: 앱의 `설정` 화면에 입력하고 `연결 테스트`를 누릅니다. 이번 실행 동안 메모리에만 두며 디스크에 쓰지 않습니다.
4. Access Token은 메모리에만 두고, 만료 5분 전이거나 401을 받으면 다시 받습니다.

인증 정보는 소스·ScriptableObject·Resources·StreamingAssets·씬·빌드 어디에도 들어가지 않습니다.

인증 정보가 없으면 **Mock 모드**로 시작합니다. Mock 데이터는 이름마다 `[MOCK]`이 붙고, 상단 배너와 사이드바 배지로 실제 데이터가 아님을 표시합니다.

## 저장 위치

`Application.persistentDataPath/GameAtlas/` (Windows: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\CapybaraClicker\GameAtlas\`)

- `Data/workspace.json`: 프로젝트·컬렉션·레퍼런스·메모·태그 (사용자 데이터)
- `Cache/Images/<size>/<image_id>.jpg`: 이미지 캐시
- `Cache/Metadata/filters.json`: 필터 목록 캐시 (7일)

설정 화면의 캐시 삭제는 `Cache`만 지우고 `Data`는 남깁니다.

## 문서

- [ProductOverview.md](ProductOverview.md) 서비스 개요
- [MvpSpec.md](MvpSpec.md) MVP 범위와 완료 조건
- [Architecture.md](Architecture.md) 구조와 데이터 흐름
- [Tasks.md](Tasks.md) 작업과 진행 상태
