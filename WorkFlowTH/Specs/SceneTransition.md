# 씬 전환

> 코드 기준. 페이드 없는 전환은 Windows 빌드에서 확인했다.

## 목적

페이드와 오디오 정리를 포함해 씬을 안전하게 바꾼다.

## 진입점

- `Assets/01.Scripts/Core/SceneTransitionManager.cs` (`SceneTransitionManager.Instance`)
  - `LoadScene(SceneReference 또는 이름/경로, beforeLoad)` · `ReloadCurrentScene()` · `QuitGame()`
  - `LoadSceneWithoutFade(SceneReference, isReady)`: 화면과 소리를 끊지 않는 전환. 시작하지 못하면 false
  - 로드 없이 화면만: `FadeScreenOut(초)` · `FadeScreenIn(초)`
  - 상태·이벤트: `IsTransitioning`, `SceneLoaded`(새 씬 활성화 직후, 페이드 인 전)
- `Assets/01.Scripts/Core/SceneReference.cs`: 인스펙터에서 씬 에셋을 드래그해 지정한다.
- `Assets/01.Scripts/UI/SceneTransitionFadeView.cs`: 화면을 덮는 CanvasGroup을 페이드한다.

## 동작

1. 화면 페이드 아웃과 BGM·환경음 페이드 아웃을 함께 시작하고 모두 끝날 때까지 기다린다.
2. 모든 일시정지 사유를 해제하고 `beforeLoad`를 호출한다.
3. 비동기로 씬을 로드한 뒤 `SceneLoaded`를 알리고 페이드 인한다.

- 페이드 없는 전환은 씬을 미리 로드해 두고 `isReady`가 참이 되면 바로 바꾼다. 배경음은 계속 나온다. 두 씬의 마지막 화면과 첫 화면을 똑같이 맞춰야 한다. 로비의 시작 버튼이 쓴다.
- 전환 중 다시 호출하면 무시한다.
- 씬을 로드할 수 없거나 `beforeLoad`가 예외를 던지면 오류를 남기고 현재 씬에 머문 채 화면을 다시 밝힌다. 이후 다시 전환할 수 있다. 이때 꺼진 BGM과 풀린 일시정지는 되돌리지 않는다.
- `SceneLoaded` 구독자가 예외를 던지면 오류를 남기고 나머지 구독자 호출과 페이드 인을 계속한다.
- `_fadeInOnStart`가 켜져 있으면 게임 시작 시 검은 화면에서 밝아진다.

## 씬 배치·연결

- 첫 씬에 `SceneTransitionManager` 하나를 둔다. 프리팹은 `Assets/02.Prefabs/Letter/SceneTransitionManager.prefab`이고 `Assets/00.Scenes/Main.unity`와 `Assets/00.Scenes/Play.unity`에 있다.
- 매니저는 기본값으로 씬이 바뀌어도 남는다. `_fadeView`도 함께 남도록 매니저 자식 Canvas에 둔다. 씬에 따로 두면 첫 전환 후 참조가 끊긴다.
- FadeView는 시작할 때 alpha 1이다. 매니저의 `_fadeView`에 연결하지 않고 켜 두면 검은 화면이 그대로 남는다.
- 전환할 씬은 빌드 프로필에 등록한다. 현재 `Assets/00.Scenes/Main.unity`와 `Assets/00.Scenes/Play.unity`가 순서대로 등록돼 있다. `Assets/00.Scenes/NightPost.unity`는 등록하지 않았다.

## 의존

- 쓰는 곳: [편지 화면](LetterGame.md)
- [오디오](Audio.md), [시간·일시정지](TimePause.md)는 없으면 건너뛴다. 페이드에 DOTween을 쓴다.
