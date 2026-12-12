# 공용 입력

> 코드·에셋 기준, 미검증

## 목적

확인·취소·클릭 입력을 이벤트로 나눠 주어 UI 시스템이 입력 장치를 직접 다루지 않게 한다.

## 진입점

- `Assets/01.Scripts/Core/GameInputManager.cs` (`GameInputManager.Instance`)
  - `SubmitPressed`: `UI/Submit`
  - `PausePressed`: `UI/Cancel`(ESC 등)
  - `PointerClicked(화면 좌표)`: `UI/Click`을 누르는 순간
  - `PointerPosition`: 현재 포인터 화면 좌표

## 동작

- 프로젝트 전역 액션 `Assets/Settings/InputSystem_Actions.inputactions`에서 이름으로 액션을 찾아 켠다. 이름은 인스펙터에서 바꿀 수 있다.
- 액션을 찾지 못하면 경고를 남기고 해당 입력만 동작하지 않는다.
- 일시정지 여부를 걸러 주지 않는다. 일시정지 중 입력을 막는 일은 구독하는 쪽이 맡는다.
- 이벤트는 모든 구독자에게 전달된다. 대화와 컷씬이 동시에 재생되면 둘 다 넘어간다.

## 씬 배치·연결

- 첫 씬에 하나를 둔다. 프리팹은 `Assets/02.Prefabs/Letter/GameInputManager.prefab`이고 `Assets/00.Scenes/Main.unity`와 `Assets/00.Scenes/Play.unity`에 있다.
- 구독하는 쪽은 `OnEnable`과 `Start`에서 구독을 시도하고 `OnDisable`에서 해제한다. `OnEnable` 시점에는 매니저가 아직 없을 수 있다.

## 의존

- 쓰는 곳: [편지 화면](LetterGame.md)(글 넘기기, 펜 위치), [대화](Dialogue.md), [컷씬](Cutscene.md)

## 미정

- `Player` 맵(Move, Attack 등)은 이 매니저가 다루지 않는다. 게임 조작을 읽는 방식은 정해지지 않았다.
- `PausePressed`를 구독하는 일시정지 메뉴가 아직 없다.
