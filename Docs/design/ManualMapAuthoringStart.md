# 수작업 맵 제작 시작점

## 현재 준비된 것

- Hospital, Pool, Office는 각각 독립된 5F → 1F 챕터다.
- Pool/Office 10개 씬은 Build Settings와 RouteGraph에 등록되어 있다.
- 각 씬의 런타임 시스템은 유지하고 `RSceneRoot/RAuthoring/EditableFloor`만 새 제작용으로 비웠다.
- 적 수량은 층별 설계값으로 저장한다. 적 상태머신을 새로 만들지 않는다.
- 조명 스위치는 `RAuthoredLightSwitchInteractable`을 배치하고 제어할 조명 오브젝트만 연결한다.
- `Assets/Resources/Floors/MainEscape`는 레거시다. 새 맵 원본으로 쓰지 않는다.

## 첫 작업 씬

`Assets/Scenes/Pool_5F.unity`

목표는 접수대 → 턴스타일 → 락커 구역 → 직원 카드 → 출구다. 처음에는 장식보다 아래 순서만 완성한다.

1. `Ground`, `Walls`, `Doors`를 칠한다.
2. 수조·벽·큰 가구처럼 이동과 시야를 모두 막는 곳은 `GameplayOverlay/BlockAll`에 칠한다.
3. 벤치·낮은 가구처럼 이동만 막고 시야는 통과하는 곳은 `GameplayOverlay/MoveOnly`에 칠한다.
4. `AuthoringMarkers/PlayerStart` 위치를 정한다.
5. `KeyPlacementMarkers`에 직원 카드 1개, 출구 앞에 기존 키 게이트를 배치한다.
6. `EnemyPlacementMarkers`에 Patrol 시작점 1개를 둔다.
7. 시작 → 카드 → 게이트 → 출구가 연결되는지 확인한다. 우회 루프는 1개만 둔다.

## 사용하는 제작 자산

- 타일 팔레트: `Assets/TilePalettes/MainEscapeEditingPalette.prefab`
- 적·키·아이템 마커: `Assets/Prefabs/MainEscapeEditing/PlaceablePresets/Markers`
- BlockAll/MoveOnly 프리셋: `Assets/Prefabs/MainEscapeEditing/PlaceablePresets`
- 문·목표물: `Assets/Prefabs/MainEscapeEditing/PlaceablePresets/InteractiveProps`
- 공통 조명: `Assets/Prefabs/Environment/MainEscape/Lighting`

## 한 층 완료 기준

- 시작 → 목표 → 출구가 막힘 없이 이어진다.
- Patrol/Sentry/Stalker 중 설계된 역할만 생성된다.
- BlockAll은 이동과 시야를 막고 MoveOnly는 이동만 막는다.
- 추적 후 적이 Search를 거쳐 복귀한다.
- 재시작과 다음 층 이동이 된다.
- 콘솔에 missing reference, relocated enemy, NullReference가 없다.

전체 층의 공간·기믹·적 배치는 `BackroomsFifteenFloorMapAndEnemyDesign.md`를 따른다.
