# 백룸 15층 맵·적 설계

## 1. 출시 구조

총 15층은 하나의 15→1 루트가 아니라 독립된 5층 챕터 세 개로 구성한다.

```text
Lobby
├─ Hospital: 5F → 4F → 3F → 2F → 1F → Lobby
├─ Pool:     5F → 4F → 3F → 2F → 1F → Lobby
└─ Office:   5F → 4F → 3F → 2F → 1F → Lobby
```

병원은 현재 완성 콘텐츠를 다듬는 대상이다. 수영장과 사무실은 같은 제작 계약을
사용하는 신규 챕터다. 각 층 목표 플레이 시간은 4~7분, 챕터 전체는 25~35분으로
잡는다.

## 2. 조사에서 가져온 공간 문법

- 병원: 주 복도는 부서와 병실을 연결하고, 병동은 병실·욕실·환자 지원실·창고·
  유틸리티·직원 구역의 반복으로 구성한다. 게임에서는 긴 주 복도와 짧은 병실
  가지를 기본 모듈로 쓴다.
- 수영장: 접수, 건식 탈의, 습식 탈의·샤워, 풀홀·관람, 응급/직원실, 기계실이
  단계적으로 연결된다. 기계실은 수처리 설비, 배관, 별도 화학물질 보관, 통제된
  출입을 시각 언어로 쓴다.
- 사무실: 로비, 개방형 업무석, 개인실, 회의실, 복사/지원 공간, 기록 보관,
  설비·창고가 핵심이다. 책상과 캐비닛은 시야선과 이동 폭을 만드는 모듈이다.
- 잠입 AI: 플레이어가 적의 시야와 소음 반응을 예측할 수 있어야 한다. `Idle →
  Investigate → Chase → Search` 전이가 읽혀야 하며, 소리로 적의 위치와 시야를
  조작하는 선택을 보장한다.

참고 자료:

- [NHS 병원 순환 공간 지침](https://www.england.nhs.uk/publication/designing-stairways-lifts-and-corridors-in-healthcare-buildings-hbn-00-04/)
- [NHS 성인 입원 병동 지침](https://www.england.nhs.uk/publication/adult-in-patient-facilities-planning-and-design-hbn-04-01/)
- [Sport England 수영장 설계 지침](https://sportengland-production-files.s3.eu-west-2.amazonaws.com/s3fs-public/swimming-pools-dgn-2013.pdf)
- [CDC 2024 수영시설 지침](https://www.cdc.gov/model-aquatic-health-code/media/pdfs/2024/11/5th-Ed-MAHC-Code-508.pdf)
- [WBDG 사무실 공간 유형](https://legacy.wbdg.org/building-types/office-building)
- [OSHA 사무실 통로·보관 원칙](https://www.osha.gov/laws-regs/regulations/standardnumber/1910/1910.176)
- [잠입 게임의 예측 가능한 시야·상태 설계](https://www.gamedeveloper.com/design/stealth-game-design)

자료의 평면을 복제하지 않는다. 공간 기능과 인접 관계만 사용한다.

## 3. 통합 맵 제작 방식

맵 방식은 `Tilemap + 독립 프롭 + 독립 충돌/시야 오버레이` 하이브리드 하나로
고정한다.

```text
RSceneRoot
└─ RAuthoring/EditableFloor
   ├─ Ground
   ├─ Walls
   ├─ Doors
   ├─ GameplayOverlay
   │  ├─ BlockAll
   │  └─ MoveOnly
   ├─ Visual
   │  ├─ Tiles
   │  ├─ Props
   │  └─ Lights
   ├─ InteractiveProps
   └─ AuthoringMarkers
      ├─ PlayerStart
      ├─ KeyPlacementMarkers
      ├─ ItemPlacementMarkers
      ├─ EnemyPlacementMarkers
      ├─ ChaserPlacementMarkers
      └─ ScareMarkers
```

규칙:

1. 바닥·벽은 Tilemap으로 제작한다.
2. 책상, 침대, 사물함, 배관은 프롭으로 직접 배치한다.
3. 프롭 그림에는 충돌을 넣지 않는다. 실제 차단은 `BlockAll` 또는 `MoveOnly`로
   한 번만 작성한다.
4. `BlockAll`은 이동과 시야를 막는다. `MoveOnly`는 이동만 막고 손전등과 적
   시야는 통과시킨다.
5. 층마다 방 모듈 6~9개, 메인 루프 1개, 막다른 방 1~2개만 사용한다.
6. 시작→목표→출구의 주 경로 하나를 먼저 만들고 프롭은 마지막에 넣는다.
7. 절차 생성과 런타임 방 조립은 출시 이후까지 사용하지 않는다.

공용 모듈은 8개만 만든다: 직선 복도, 코너, T분기, 엘리베이터 로비, 소형실,
중형실, 대형 홀, 설비/창고. 테마별로 벽·바닥·프롭만 교체한다.

## 4. 공통 적 설계

새 상태 머신을 만들지 않는다. 기존 `EnemyStateMachine`, `NoiseSystem`,
`VisionSensor2D`, 병 투척 기절을 사용한다.

| 역할 | 기본 행동 | 레벨 설계 목적 | 배치 원칙 |
| --- | --- | --- | --- |
| Patrol | 지정 경로 순찰, 소음 조사, 추격 후 수색 | 이동 타이밍 학습 | 짧은 폐쇄 루프 1개 |
| Sentry | 한 지점 감시, 소음 조사 | 긴 시야선 압박 | 목표나 지름길을 보되 시작점은 보지 않음 |
| Stalker | 플레이어 흔적 추적, 늦게 진입 | 목표 획득 후 퇴로 압박 | 1F 탈출 구간 전용 |
| Vent | 환기망 이동·환경음 | 병원 정체성·간접 위협 | 병원 전용, 신규 챕터 배치 금지 |

AI 읽기성:

- Patrol 경로는 최소 한 번 안전한 위치에서 관찰 가능해야 한다.
- Sentry 시야에는 반드시 두 개 이상의 가림 지점이 있어야 한다.
- 소음 지름길을 넣으면 조용한 우회로도 제공한다.
- Chase 진입은 시각·음향 피드백을 동반한다.
- Search 종료 후 원래 역할로 돌아가는 것을 플레이어가 확인할 수 있어야 한다.
- 일반 층은 적 1마리, 강한 층만 2마리까지 허용한다. Stalker와 다른 추적형을
  동시에 쓰지 않는다.

AI 다듬기 우선순위:

1. **생성 규칙 정상화**: 병원 5F만 `ventOnlyEncounter`를 켠다. 기존
   `EnemyPlacementQuota.PatrolCount`와 `ChaserCount`가 0이면 해당 적을 만들지
   않는다. Vent는 작성된 route가 있을 때만 만든다.
2. **배치로 역할 강화**: Patrol은 관찰 가능한 짧은 루프, Sentry는 시작점을
   보지 않는 긴 감시축, Stalker는 미리 보여준 귀환 루프에만 배치한다.
3. **상태 피드백 정리**: Idle→Investigate→Chase→Search 전환 때 기존
   시야 표시·발견음·수색 회전을 유지한다. 새 상태는 추가하지 않는다.
4. **소음 규칙 유지**: 일반 문·상호작용·병 충돌은 즉시 조사한다. 유리 파편은
   기존 규칙대로 8초 안에 두 번 밟았을 때 조사한다.
5. **수치 데이터화는 후순위**: 배치만으로 해결되지 않을 때 Patrol/Sentry/
   Stalker `EnemyArchetype` 에셋 세 개만 공용 연결한다. 층별 프로필은 금지한다.

현재 `EnemyStateMachine`은 누적 시야 감지, 마지막 목격 위치, 소음 우선순위,
수색, 막힌 경로 복구, 투척 기절을 이미 갖는다. 새 AI 상태나 Behaviour Tree는
만들지 않는다. 먼저 스폰 수량과 레벨 배치가 의도대로 작동하게 만든다.

초기 수치는 현재 런타임 값을 그대로 쓴다. Patrol은 시야 `5.8 / 54°`, 청각
`6.4`, 추격 속도 `3.0`; Sentry는 시야 `6.2 / 52°`, 청각 `7.0`, 추격 속도
`3.2`; Stalker는 시야 `4.25 / 32°`, 청각 `4.5`, 추격 속도 `3.7`이다. 수치를
층마다 바꾸지 않고 마커 위치, 순찰 방향, `BlockAll`, `MoveOnly`, 조명과 소음으로
난이도를 만든다.

적 설계 참고 자료:

- [Frictional Games: 공간·자원 제약에 맞춘 적 설계](https://frictionalgames.com/2011-03-birth-of-a-monster-part-1/)
- [Game AI Pro: The Last of Us의 시야 원뿔·가림·누적 감지](https://www.gameaipro.com/GameAIPro2/GameAIPro2_Chapter34_Human_Enemy_AI_in_The_Last_of_Us.pdf)
- [GDC: Alien Isolation의 감각 기반 공포 AI](https://www.gdcvault.com/play/1021852/Building-Fear-in-Aliens)
- [Frictional Games: 놀람보다 예고와 긴장을 우선하는 공포 설계](https://frictionalgames.com/2019-10-9-years-9-lessons-on-horror/)

현재 기술 제약:

- `REncounterSpawner`는 Patrol/Sentry/Stalker 수치를 런타임에 하드코딩해 만든다.
- 비-환기 전용 층은 Patrol 수량이 0이어도 fallback을 만들고, Chaser 수량이 0이어도
  12초 뒤 Stalker를 자동 생성한다. 층별 설계와 맞지 않는다.
- 병원 1F~5F 모두 작성된 환기 노드를 갖고 있으므로 `ventRoute.IsValid`는
  환기 전용 여부 판정에 사용할 수 없다.
- 최소 수정은 씬에 직접 저장되는 `ventOnlyEncounter` 하나를 추가하고 병원 5F만
  켜는 것이다. Patrol과 Stalker는 새 설정을 만들지 않고 이미 있는
  `EnemyPlacementQuota.PatrolCount`와 `ChaserCount`가 각각 실제 스폰 조건이 되게
  연결한다. Vent는 `ventRoute.IsValid`일 때만 생성한다.
- 역할 수치 조정이 필요해질 때만 Patrol/Sentry/Stalker `EnemyArchetype` 에셋
  세 개를 연결한다. 층마다 새 AI 에셋을 만들지 않는다.

## 5. Hospital 챕터

색 문법: 청록 의료등, 녹색 출구 표지, 회백색 타일, 붉은 응급등. 기존 병원
에셋과 현재 씬 배치를 최대한 보존한다.

| 층 | 공간 구성 | 목표와 고유 메커니즘 | 적 | 점프스케어 |
| --- | --- | --- | --- | --- |
| 5F 입원 병동 | 엘리베이터 로비, 간호 스테이션, 병실 3, 린넨실 | 조명 랜드마크 3개로 방향 학습. 병실 카드 획득, Vent 소리로 다음 구간 예고 | Sentry 1 + Vent 1, 환기 전용 모드 | 없음, 환기음 예고만 |
| 4F 격리 병동 | 전실, 격리실 3, 세척실, 서비스 복도 | 닫힌 문은 시야를 끊지만 열면 Door 소음 발생. 조용한 긴 우회와 빠른 문 경로 | Patrol 1 + Vent 1 | 없음 |
| 3F 영상·검사 | 대기실, 촬영실, 조정실, 좁은 연결 복도 | 두 긴 복도를 잇는 중앙 초크. 손전등으로 유리 너머 적 위치를 먼저 읽음 | Sentry 1 + Vent 1 | 유리 너머 FlashlightReveal 1회 |
| 2F 의무기록·보안 | 기록실, 사무실, 보안실, 좁은 서가 | 밝고 긴 복도와 어둡고 짧은 배터리 경로 선택. 보안 카드로 출구 개방 | Patrol 1 + Vent 1 | 없음 |
| 1F 응급·로비 | 접수, 처치실, 대기홀, 구급 출입구 | 출구 카드 획득 뒤 엘리베이터까지 짧은 귀환 추격 | Stalker 1 + Vent 1 | 환경형 생략, 포획 연출만 사용 |

병원 다듬기 우선순위:

1. 기존 Variant 의미 `Base5F / Segmented4F / Choke3F / Security2F / Lobby1F`를
   위 표와 맞춘다.
2. 각 층에 한눈에 읽히는 랜드마크 하나를 둔다.
3. 5F 외 층의 Stalker 자동 생성을 끈다.
4. 모든 층의 환기 노드는 유지하되 5F만 환기 전용 행동을 사용한다.

현재 씬의 적 수량 설정은 목표보다 훨씬 높다. `Patrol/Sentry/Chaser`가 각각
5F `0/4/0`, 4F `2/1/1`, 3F `2/2/1`, 2F `2/2/1`, 1F `3/2/1`이다.
병원 구조는 재작성하지 않고 위 목표 표에 맞춰 수량만 줄인 뒤 직접 플레이한다.

## 6. Pool 챕터

색 문법: 탈색된 청록, 젖은 흰 타일, 노란 안전선, 주황 기계실 경고등. 실제
수영·수위·산소 시스템은 만들지 않는다. 물은 바닥 반사, 소리, 표지와 프롭으로
표현한다.

| 층 | 공간 구성 | 목표와 고유 메커니즘 | 적 | 점프스케어 |
| --- | --- | --- | --- | --- |
| 5F 접수·건식 탈의 | 접수, 신발장, 사물함 열 3, 직원실 | 비슷한 사물함 방을 색·표지 랜드마크로 구분. 회원 카드 획득 | Patrol 1 | 사물함 열 사이 Peripheral 1회 |
| 4F 습식 탈의·샤워 | 샤워 열, 화장실, 탈의 벤치, 풀 진입 전실 | 깨진 거울 파편을 두 번 밟아 Sentry를 조사 위치로 유인. 조용한 긴 우회도 제공 | Sentry 1 | 없음 |
| 3F 메인 풀홀 | 큰 풀 데크, 관람석, 안전요원대, 장비창고 | 수조는 BlockAll. 벤치는 MoveOnly, 칸막이는 BlockAll로 서로 다른 엄폐 제공 | Patrol 1 | 없음 |
| 2F 여과·기계실 | 펌프실, 배관 통로, 전기실, 잠긴 화학 보관실 | 차단기로 조명을 켜면 길은 보이지만 노출도 증가. Door 소음으로 Sentry를 감시축에서 유인 | Sentry 1 | 없음 |
| 1F 응급·직원 출구 | 응급실, 감독실, 직원 복도, 비상구 | 응급 출구 카드 획득 뒤 풀홀 가장자리를 되돌아가는 추격 | Stalker 1 | 환경형 생략, 포획 연출만 사용 |

수영장 신규 아트 최소 목록:

- 바닥 3종: 건식 타일, 젖은 타일, 기계실 바닥.
- 벽/가장자리 3종: 일반 벽, 풀 가장자리, 배수구.
- 프롭 8종: 사물함, 벤치, 샤워 칸막이, 안전요원 의자, 구조 튜브, 배관,
  펌프, 탱크.
- 기존 문, 조명, 카드, 배터리, 유리 패널, 엘리베이터 프리팹은 재사용한다.

## 7. Office 챕터

색 문법: 회청색 카펫, 누런 형광등, 검은 모니터, 붉은 서버 LED. 현재 2F의
`OfficeRecordsProps_2F`, 컴퓨터 책상, 게시판, 파일 캐비닛을 모듈 원본으로 쓴다.

| 층 | 공간 구성 | 목표와 고유 메커니즘 | 적 | 점프스케어 |
| --- | --- | --- | --- | --- |
| 5F 접수·큐비클 | 접수, 대기, 큐비클 군집, 탕비실 | 낮은 칸막이는 MoveOnly. 조명 랜드마크로 자동 순찰 큐비클 열을 판독 | Patrol 1 | 없음 |
| 4F 기록 보관 | 서가 열 4, 기록 담당실, 파쇄실, 잠긴 보관실 | 닫힌 문은 Sentry 시야 엄폐지만 열면 소음 발생. 카드로 기록실 개방 | Sentry 1 | 서가 끝 Threshold 1회 |
| 3F 회의·복사 | 회의실 2, 복사실, 휴게실, 유리 복도 | 조용한 카펫 우회와 유리 파편 복사실 지름길. Patrol 유인 선택 | Patrol 1 | 없음 |
| 2F 콜센터·서버 | 콜센터 열, 관리자실, 서버 전실, 배터리 창고 | 서로 수직인 감시축 두 개. blind corner 2곳과 안전 대기칸 1곳을 읽는 타이밍 층 | Sentry 2 | 없음 |
| 1F 서버·시설관리 | 서버 랙 루프, UPS실, 시설관리실, 로비 | 서버 카드 획득 뒤 좁은 랙 루프를 이용해 Stalker를 따돌리고 엘리베이터 호출 | Stalker 1 | 환경형 생략, 포획 연출만 사용 |

사무실 신규 아트 최소 목록:

- 기존 병원 2F 사무 프롭을 우선 재사용한다.
- 추가 프롭은 큐비클 칸막이, 사무 의자, 복사기, 서버 랙 4종만 만든다.
- 카펫과 서버실 바닥 2종만 새 타일로 만든다.

## 8. 신규 기믹 경계

기존 기능 조합을 우선 사용하고, 새 런타임 컴포넌트는 조명 스위치 하나만 허용한다.

### `RAuthoredLightSwitchInteractable`

- `PlayerInteractable2D`를 상속한다. 새 인터페이스나 관리자를 만들지 않는다.
- Inspector에서 직접 연결한 조명 GameObject 그룹만 켜거나 끈다.
- `AuthoredVisibilityLight2D`가 이미 Fog reveal과 플레이어 exposure를 함께 계산하므로
  별도 AI 연결 코드는 없다.
- 첫 사용처는 Pool 2F 한 곳이다. 조명을 켜면 탐색은 쉬워지지만 Sentry에게 더 잘
  보이는 선택이 된다.
- 재시작하면 씬의 작성 초기 상태로 복원한다. 저장 시스템은 추가하지 않는다.

최소 검증:

1. OFF 상태에서 연결된 조명만 꺼져 있고 진행 경로는 여전히 보행 가능하다.
2. ON 상태에서 Fog reveal과 exposure가 같이 증가한다.
3. 연결하지 않은 조명과 다른 층에는 영향이 없다.
4. 여러 번 상호작용해도 상태와 표시가 어긋나지 않는다.

목표 획득 순간 Stalker를 생성하는 별도 트리거는 만들지 않는다. 현재 12초 지연을
먼저 플레이하고, 목표보다 먼저 등장해 1F 연출을 반복해서 망칠 때만
`RFloorObjectiveChaseTrigger`를 추가한다.

제외: 수영, 미끄러짐, 수위 변화, 염소가스 피해, 동적 범람, 배관 연결 퍼즐,
새 적 상태 머신. 모두 맵·AI·아트·QA 비용을 동시에 키운다.

## 9. 층별 완성 기준

각 층은 아래 항목을 모두 만족해야 완료다.

1. 시작→목표→출구가 실제 이동 가능하다.
2. 목표 없이 출구를 사용할 수 없다.
3. `Walls`, `Doors`, `BlockAll`, `MoveOnly`가 이동·시야 결과와 일치한다.
4. 배치된 적이 Idle/Investigate/Chase/Search를 한 번씩 수행한다.
5. 소음 기믹 층은 소음 지름길과 조용한 우회가 모두 작동한다.
6. 점프스케어는 한 번만 발동하고 진행을 막지 않는다.
7. 사망 시 현재 층 재시작, 1F 성공 시 로비 복귀가 된다.
8. 씬 저장 후 출시용 검증기와 직접 플레이 1회를 통과한다.

출시용 검증기는 하나만 둔다. 씬을 고치거나 재생성하지 않는 읽기 전용 검사로,
필수 Tilemap/Overlay, 시작·목표·출구, 적 quota를 만족할 마커 수, Chapter route와
Build Settings 등록만 확인한다. 삭제한 병원 전용 마이그레이션·재빌드·튜닝
검증기는 되살리지 않는다.

## 10. 제작 순서

1. `Pool_4F`: 새 제작 계약과 소음 바닥을 증명하는 첫 세로 슬라이스.
2. `Pool_3F`: 큰 홀 시야와 Sentry를 증명.
3. Pool 나머지 3층과 챕터 라우팅.
4. `Office_5F`: 큐비클 모듈 원본 제작.
5. Office 나머지 4층.
6. 병원 5층은 새 계약으로 재작성하지 않고 랜드마크·AI 설정·진행 불가만
   다듬는다.

일정이 밀리면 환경형 점프스케어, 두 번째 적, 장식 프롭 순서로 줄인다. 주 경로,
목표, 출구, 적 한 마리, 재시작과 챕터 복귀는 줄이지 않는다.

2주 기준:

- D1: 적 스폰 gate와 씬 계약.
- D2: 공용 방 모듈 8종.
- D3~D7: Pool 5개 층과 조명 스위치 1개.
- D8~D11: Office 5개 층.
- D12: 로비 선택과 두 신규 Chapter route.
- D13: Hospital/Pool/Office 전체 회귀.
- D14: 빌드와 직접 플레이.

점프스케어는 H3, Pool 5F, Office 4F에만 둔다. 총 3회다. 추적·상호작용·로딩
직후에는 발동하지 않는다. 일정이 밀리면 `점프스케어 → 선택 아이템 우회 → 두
번째 적 → 장식 변형` 순서로 제거한다.

압력 곡선은 세 챕터 모두 `낮음 → 중간 → 높음 → 완화 → 최고`를 따른다. 1F
추격 공간은 카드 획득 전에 먼저 안전하게 보여주고, 귀환 경로에는 갈림길을 주되
막다른 길은 두지 않는다.

페이싱 참고:

- [Game Developer: 감정 곡선 중심 레벨 페이싱](https://www.gamedeveloper.com/audio/action-adventure-level-design-pacing-content-and-mood)
- [Game Developer: 추격 전 공간 학습과 선택 경로](https://www.gamedeveloper.com/design/creating-horror-through-level-design-tension-jump-scares-and-chase-sequences)
- [공개 GitHub 2D 탑뷰 스텔스·탈출 게임 비교](../reference/PublicTopDownStealthGameReferences.md)
