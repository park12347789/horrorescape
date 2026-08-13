# 공개 GitHub 2D 탑뷰 스텔스·탈출 게임 조사

조사일: 2026-08-13

## 결론

현재 `HorrorStealth`와 완전히 같은 Unity 2D 실시간 공포·스텔스·다층 탈출
프로젝트는 찾지 못했다. 가장 가까운 공개 저장소들은 각각 일부만 일치한다.

- 게임 루프 최인접: `Escape!`
- Unity 시야·순찰 최인접: `Unity_Stealth_Game`
- 빛·소음·다층 침투 설계 최인접: `Harmonist`
- 상업 프로젝트에서 코드 참고 가능한 최소 기반: `StealthGameBase`

현재 프로젝트는 이미 시야 누적 감지, LOS, 소음 우선순위, 수색, 문·키, Fog,
노출 조명, 배터리, 투척 유인, 층 전환을 갖고 있다. 외부 프로젝트를 통째로
가져오지 않고, 레벨 문법과 피드백만 참고한다.

## 핵심 후보

| 저장소 | 엔진·형태 | 유사점 | 라이선스 | 사용 판단 |
| --- | --- | --- | --- | --- |
| [Fabien-Eme/flame_game_jam_2026](https://github.com/Fabien-Eme/flame_game_jam_2026) | Flutter/Flame 1.35.1, 2026 | 감시 카메라, 키카드, 문, 체크포인트, 3개 작성 레벨, 탈출 | 없음 | **가장 가까운 플레이 참고. 코드·에셋 복사 금지** |
| [HenrySpartGlobal/Unity_Stealth_Game](https://github.com/HenrySpartGlobal/Unity_Stealth_Game) | Unity 5.6.2, C#, 2017 | 탑뷰 이동, 순찰 경비, 장애물 LOS, 시야 콘, 안전지대 도달 | 없음 | **Unity 연출 참고. 코드·에셋 복사 금지** |
| [DiscoveringGodot/4_Heist_Meisters](https://github.com/DiscoveringGodot/4_Heist_Meisters) | Godot 3 계열, 2018 | 경비·카메라, 의심도, 잠긴 문, 전리품, 출구, 시야 모드 | 정식 LICENSE 없음 | **게임 구조 참고. 상업 사용 전 별도 확인** |
| [farazahmed84/save-me-commander](https://github.com/farazahmed84/save-me-commander) | Phaser, JavaScript, 2026 | 정지·순찰·수색 적, 엄폐, 5개 손제작 레벨, 출구 | 없음 | **층별 시야 퍼즐 참고. 코드·에셋 복사 금지** |
| [kevorz/StealthGameBase](https://github.com/kevorz/StealthGameBase) | Godot Mono/C#, 2022 | LOS, 소음 감지, 보안 카메라 화면, 상호작용 상속 | MIT | 코드 개념 참고 가능. Unity 이식보다 현재 시스템 유지가 쌈 |
| [anaseto/harmonist](https://github.com/anaseto/harmonist) | Go, 턴제 탑뷰, 8층 침투 | 빛·소음·지형·적 시야 콘, 다층 목표, 간결한 아이템 | ISC | **15층 기믹·완급 설계 참고** |
| [Dragynrain/RogueSignalProtocol](https://github.com/Dragynrain/RogueSignalProtocol) | Python/TCOD, 턴제, 2026 | 10~15분 탈출 런, 사각지대, 추적자, 적 행동 예고 | MIT | 챕터 길이·추적 압력·정보 표시 참고 |

## 현재 설계에 가져올 것

### 1. 시야 표시는 실제 판정보다 약간 넉넉하게

`Unity_Stealth_Game`은 보이는 Spotlight 끝보다 실제 감지 거리를 짧게 둔다.
플레이어가 시야 경계를 억울하게 느끼지 않게 만드는 방식이다. 현재
`EnemyVisionVisualizer`도 실제 감지보다 5~10% 넓은 경고 표현을 먼저 시험한다.

### 2. 카메라·경비·문을 같은 시야 퍼즐로 취급

`Escape!`과 `Heist Meisters`는 감시 카메라, 경비, 잠긴 문, 출구를 한 레벨의
동선 퍼즐로 묶는다. 새 카메라 AI는 지금 만들지 않는다. 먼저 Sentry facing,
문 소음, `BlockAll`/`MoveOnly`, 조명 노출로 같은 선택을 만든다.

### 3. 빛·소음·지형을 층마다 한 가지씩 강조

`Harmonist`는 복잡한 성장보다 빛, 소음, 지형, 시야 콘 조합에 집중한다. 현재
15층도 키·소음·노출·배터리·엄폐·추적 여섯 문법만 순환시키는 방향을 유지한다.

### 4. 추적자는 긴장 게이지가 찼을 때만

`Rogue Signal Protocol`의 강한 추적자는 누적 위험이 커졌을 때 등장한다. 현재
1F Stalker도 다른 일반 적과 함께 상시 사용하지 않고, 카드 획득 뒤 귀환 구간의
최고 압력으로만 사용한다.

## 가져오지 않을 것

- 외부 FOV/Fog 패키지: 현재 `VisionSensor2D`, `EnemyVisionVisualizer`,
  `FlashlightFogOfWarOverlay`가 문·조명·노출과 이미 통합되어 있다.
- 외부 경비 상태 머신: 현재 `EnemyStateMachine`이 Idle/Investigate/Chase/Search,
  목격 기억, 소음, 경로 복구를 이미 처리한다.
- 절차 생성: 공개 로그라이크의 장점이지만 2주 손제작 출시 일정과 맞지 않는다.
- 턴제 행동 예고 UI: 실시간 공포의 긴장을 깨고 UI 제작비를 늘린다.
- 외부 에셋: 코드 라이선스와 별개일 수 있으므로 사용하지 않는다.

## 라이선스 주의

GitHub에 공개됐다는 사실만으로 사용 허가가 생기지 않는다. LICENSE가 없는
`Escape!`, `Unity_Stealth_Game`, `Save Me, Commander!`는 읽기·실행·아이디어
참고만 한다. `Brexity 2031`은 공개 Unity 2D 스텔스 게임이지만 상업 사용을
금지하는 커스텀 라이선스라 출시 프로젝트 참고 대상에서 제외했다.

MIT/ISC 저장소도 코드와 동봉 아트·음원의 권리가 다를 수 있다. 실제 코드 인용이
필요해질 때만 해당 파일의 저작권 고지와 에셋 출처를 다시 확인한다.

## 최종 추천

1. `Escape!` 플레이 영상·레벨 흐름: 키카드→카메라 시야→문→탈출 참고.
2. `Unity_Stealth_Game`: 보이는 시야가 실제 판정보다 넓은 공정한 경고 참고.
3. `Harmonist`: 빛·소음·지형을 한 층 한 규칙으로 제한하는 방식 참고.
4. `Rogue Signal Protocol`: 10~15분 단위 압력과 후반 추적자 참고.
5. 외부 코드는 지금 가져오지 않는다. 현재 시스템의 스폰 gate와 배치부터 고친다.
