# 시간·일시정지

> 코드 기준, 미검증

## 목적

`Time.timeScale`을 한 곳에서만 바꿔 여러 일시정지가 겹쳐도 서로 풀어 버리지 않게 한다.

## 진입점

- `Assets/01.Scripts/Core/GameTimeManager.cs` (`GameTimeManager.Instance`)
  - `Pause(사유)` · `Resume(사유)` · `Toggle(사유)` · `HasReason(사유)` · `ClearAllPauses()`
  - `SetBaseTimeScale(배속)`: 슬로우 모션 등 기본 배속
  - `HitStop(초)`: 타격감용 짧은 정지
  - `GameplayUnscaledDeltaTime` · `WaitForGameplaySecondsRealtime(초)`: 일시정지와 무관하게 흐르지만 ESC 메뉴에서는 멈추는 시간
  - `PauseReasonsChanged` 이벤트, `IsPaused`
- `Assets/01.Scripts/Core/TimePauseReason.cs`: `SystemPause`(ESC 메뉴), `Cutscene`, `Dialogue`, `HitStop`, `Custom`

## 동작

- 사유가 하나라도 남아 있으면 timeScale은 0이다. 모두 풀리면 기본 배속으로 돌아간다.
- 같은 사유를 여러 번 Pause해도 Resume 한 번이면 풀린다. 횟수를 세지 않는다.
- `fixedDeltaTime`도 배속에 맞춰 함께 바뀐다.
- 히트스톱은 실제 시간으로 재며, 진행 중 다시 부르면 새 시간으로 교체된다.
- [씬 전환](SceneTransition.md)은 로드 직전에 모든 사유를 해제한다. 기본 배속은 그대로 남는다.

## 규칙

- 다른 스크립트에서 `Time.timeScale`을 직접 바꾸지 않는다. 새 종류의 정지가 필요하면 사유를 추가한다.

## 씬 배치·연결

- 첫 씬에 하나를 둔다. 준비된 프리팹이 없고 `Assets/00.Scenes/Main.unity`에도 아직 없다.

## 의존

- 쓰는 곳: [씬 전환](SceneTransition.md), [대화](Dialogue.md), [컷씬](Cutscene.md)
