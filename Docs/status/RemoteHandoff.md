# Remote Handoff

## 기준

- Unity: `6000.3.9f1` (`ProjectSettings/ProjectVersion.txt`)
- Git branch: `agent/15f-backrooms-handoff`
- 원격 기준점: 이 문서가 포함된 `origin/agent/15f-backrooms-handoff`; 새 PC에서 `git rev-parse HEAD`로 실제 commit을 확인한다.
- 자동화 방식: Unity CLI only. 배치 실행 전 같은 프로젝트를 연 Unity Editor를 닫는다.
- 저장소 작업 규칙: [AGENTS.md](../../AGENTS.md)

## 새 PC에서 이어받기

```powershell
git clone https://github.com/park12347789/horrorescape.git
Set-Location horrorescape
git switch --track origin/agent/15f-backrooms-handoff
$projectPath = (Resolve-Path .).Path
unity --no-banner --non-interactive run $projectPath --timeout 1800 -- -logFile "$env:TEMP\horrorescape-import.log" -quit
```

Unity Hub에서 `6000.3.9f1`을 먼저 설치한다. 마지막 명령은 패키지 import와 C# compile 확인용이다. 수작업 맵 편집은 Hub에서 프로젝트를 연 뒤 시작한다.

## 현재 구현 상태

- Hospital, Pool, Office가 각각 독립적인 `5F -> 1F` 챕터다. Lobby에서 세 챕터를 선택한다.
- Pool/Office용 10개 scene shell, 두 `ChapterDefinition`, 두 `RouteGraphDefinition`, Build Settings 등록이 완료됐다.
- 새 scene shell은 `RSceneRoot/RAuthoring/EditableFloor` 아래 `Ground`, `Walls`, `Doors`, `GameplayOverlay`, marker root를 가진다.
- 층별 Patrol/Sentry/Stalker quota가 scene authoring 값으로 연결됐다. quota `0`은 fallback patrol과 delayed stalker를 생성하지 않는다.
- Vent enemy는 유효한 authored vent route에서만 생성된다. Hospital 5F만 vent-only이며 Pool/Office는 ground AI만 쓴다.
- `RAuthoredLightSwitchInteractable`은 Inspector에 연결한 조명 오브젝트만 토글하고 reset 시 `startsOn` 상태로 돌아간다.
- Lobby chapter button은 `RChapterStartButton`으로 해당 `ChapterDefinition`을 `RRunSessionController`에 전달한다.
- 과거의 큰 자동수정 validator는 제거했다. 현재 validator는 읽기 전용 계약 검사만 담당한다.

핵심 파일:

- [15층 설계](../design/BackroomsFifteenFloorMapAndEnemyDesign.md)
- [출시 범위와 컷라인](../design/FifteenFloorReleasePlan.md)
- [수작업 맵 시작 순서](../design/ManualMapAuthoringStart.md)
- [공개 프로젝트 참고 조사](../reference/PublicTopDownStealthGameReferences.md)
- [챕터 골격 생성기](../../Assets/Scripts/Rebuild/Editor/RChapterScaffoldSetup.cs)
- [골격 validator](../../Assets/Scripts/Rebuild/Editor/RChapterScaffoldValidator.cs)
- [15층 encounter 정책](../../Assets/Scripts/Rebuild/Editor/RFifteenFloorEncounterPolicySetup.cs)
- [런타임 enemy 생성](../../Assets/Scripts/Rebuild/Runtime/REncounterSpawner.cs)
- [조명 스위치](../../Assets/Scripts/Objectives/RAuthoredLightSwitchInteractable.cs)

## CLI 검증

```powershell
$projectPath = (Resolve-Path .).Path
$resultPath = Join-Path $env:TEMP 'horrorescape-results'
New-Item -ItemType Directory -Force $resultPath | Out-Null

unity --no-banner --non-interactive run $projectPath --timeout 1800 -- -executeMethod RChapterScaffoldValidator.ValidateForCli -logFile (Join-Path $resultPath 'scaffold.log') -quit
unity --no-banner --non-interactive run $projectPath --timeout 1800 -- -executeMethod RFifteenFloorEncounterPolicySetup.ValidateForCli -logFile (Join-Path $resultPath 'encounter-policy.log') -quit
unity --no-banner --non-interactive run $projectPath --timeout 1800 -- -executeMethod RLobbyChapterButtonSetup.ValidateForCli -logFile (Join-Path $resultPath 'lobby-buttons.log') -quit

unity --no-banner --non-interactive test $projectPath --mode EditMode --filter REncounterPolicyEditModeTests --output (Join-Path $resultPath 'encounter-policy.xml') --timeout 1800
unity --no-banner --non-interactive test $projectPath --mode EditMode --filter RAuthoredLightSwitchInteractableEditModeTests --output (Join-Path $resultPath 'light-switch.xml') --timeout 1800
unity --no-banner --non-interactive test $projectPath --mode EditMode --filter RChapterStartButtonEditModeTests --output (Join-Path $resultPath 'chapter-button.xml') --timeout 1800
```

성공 sentinel:

- `MAIN_ESCAPE_CHAPTER_SCAFFOLD_VALIDATION_PASS chapters=2 routes=2 scenes=10`
- `MAIN_ESCAPE_15F_ENCOUNTER_POLICY_VALIDATE_PASS scenes=15`
- `R_LOBBY_CHAPTER_BUTTONS_PASS`

2026-08-13 원본 작업 PC에서 compile, validator 3개, 관련 EditMode 테스트 `4 + 2 + 1`개가 통과했다. 새 PC에서는 위 명령으로 다시 확인한다.

## 바로 다음 작업

첫 수작업 대상은 `Assets/Scenes/Pool_5F.unity`다. [수작업 맵 시작 순서](../design/ManualMapAuthoringStart.md)에 따라 `Ground -> Walls -> Doors -> BlockAll/MoveOnly -> PlayerStart -> key -> Patrol` 순으로 배치한다.

## 알려진 제한

- Pool/Office 10개 scene은 구조만 준비된 빈 맵이다. 동선, 타일, 가구, objective marker와 enemy marker는 아직 수작업 대상이다.
- 신규 맵 전체 PlayMode 통과는 아직 증명되지 않았다. 빈 맵이라 출시 판정 대상이 아니다.
- `Assets/Resources/Floors/MainEscape`는 legacy다. 새 챕터 제작이나 검증의 source of truth로 사용하지 않는다.
- 변경이 섞인 작업 트리에서는 반드시 `git status --short`와 `git diff -- <path>`를 확인하고, 소유 파일만 선택적으로 stage한다.
