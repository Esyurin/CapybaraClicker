# GameAtlas 작업

마감: 2026-12-14 16:00 KST

| 작업 | 상태 | 비고 |
| --- | --- | --- |
| 프로젝트·패키지·MCP 조사 | 완료 | Unity 6000.3.22f1, URP 2D, UniTask, Newtonsoft(전이 의존성), Input System 전용 |
| 폴더·asmdef 구성 | 완료 | `Assets/GameAtlas`, `GameAtlas.asmdef` |
| 데이터 모델 | 완료 | |
| Twitch 인증·토큰 만료 | 완료 | 실제 토큰 발급 확인 |
| IGDB 클라이언트(요청 제한·재시도·중복 제거·캐시) | 완료 | 실제 호출 확인 |
| Mock 소스 | 완료 | |
| 씬·PanelSettings·테마 | 완료 | |
| 공통 레이아웃·내비게이션 | 완료 | |
| Explore(검색·필터·더 불러오기·상태) | 완료 | |
| 게임 상세 | 완료 | |
| Archive·확대 보기 | 완료 | Esc·방향키 자동 검증 불가 |
| Workspace·저장 대화상자 | 완료 | |
| JSON 영속화 | 완료 | 재시작 유지 확인 |
| 이미지 캐시(메모리·디스크) | 완료 | 실제 CDN 다운로드 확인 |
| EditMode 테스트 | 완료 | GameAtlas 8개, 전체 139/139 |
| Windows 빌드 프로필·빌드·실행 | 완료 | |
| 문서 | 완료 | |
| 실제 IGDB 인증으로 전체 시나리오 | 완료 | 검색에서 모드·번들·이식판·업데이트·에디션 제외 |

## 다음 작업 후보

- 실제 IGDB 데이터로 검색 결과 품질 확인(검색어 + 필터 조합, 버전/에디션 중복 정리)
- 정렬 옵션, 프로젝트·컬렉션 이름 변경 UI
- 화면 밖 카드의 이미지 지연 로딩
- 안전한 자격 증명 저장(Windows Credential Manager)
- 빌드 창 제목을 GameAtlas로 (현재 Player Settings의 제품 이름 CapybaraClicker를 공유)
