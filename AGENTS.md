# Horror Escape 작업 규칙

- Unity `6000.3.9f1`을 사용한다. 현재 자동화와 검증은 Unity CLI로만 진행한다.
- OOP와 기존 코드 스타일을 따른다. 인터페이스 스크립트와 타입 이름은 `I`로 시작한다.
- 문제가 생기면 보강 코드를 먼저 넣지 않는다. 호출 흐름, 참조, 씬 Hierarchy, Inspector 연결에서 원인을 찾는다.
- 맵과 기믹은 코드 생성보다 Prefab, Hierarchy, Scene 직접 배치를 기본으로 한다.
- 요청과 직접 관련된 최소 범위만 수정한다. 애매한 가정은 먼저 드러내고 새 추상화나 기능은 만들지 않는다.
- 라이브 맵 원본은 `Assets/Scenes`의 authored scene이다. `Assets/Resources/Floors/MainEscape`를 새 맵의 원본이나 런타임 의존성으로 사용하지 않는다.
- 작업 트리는 다른 작업이 섞일 수 있다. `git add -A`, reset, clean을 금지하고 소유 파일만 경로를 명시해 선택적으로 stage한다.
- 변경 뒤에는 가장 작은 관련 EditMode 테스트와 CLI validator를 실행하고, sentinel과 결과 파일을 확인한다.
- 새 PC 인계 상태와 실행 명령은 `Docs/status/RemoteHandoff.md`를 기준으로 한다.
