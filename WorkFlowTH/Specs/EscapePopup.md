# ESC 팝업 닫기

> 코드 기준, 미검증

## 목적

ESC를 누르면 가장 나중에 연 팝업부터 닫고, 닫을 것이 없을 때만 일시정지 메뉴를 연다.

## 진입점

- `Assets/01.Scripts/UI/EscapePopupStack.cs` (정적 클래스)
  - `Push(popup)` · `Remove(popup)` · `TryCloseTop()` · `Clear()` · `Count`
- `Assets/01.Scripts/UI/IEscapeClosable.cs`: `IsOpen`, `CloseByEscape()`

## 동작

- 팝업은 열 때 `Push`, 닫을 때 `Remove`를 부른다. 이미 있는 팝업을 다시 `Push`하면 맨 위로 온다.
- `TryCloseTop`은 파괴됐거나 이미 닫힌 팝업을 건너뛰고 하나만 닫는다. 닫았으면 true를 반환한다.
- 스택은 씬이 바뀌어도 저절로 비워지지 않는다. 파괴된 팝업은 다음 `TryCloseTop`에서 정리된다.

## 씬 배치·연결

- 씬 배치는 필요 없다. ESC 처리 쪽에서 [공용 입력](Input.md)의 `PausePressed`를 받아 다음처럼 쓴다.

```csharp
if (!EscapePopupStack.TryCloseTop()) OpenPauseMenu();
```

## 의존

- 일시정지 메뉴는 [시간·일시정지](TimePause.md)의 `SystemPause` 사유를 쓴다.

## 미정

- `PausePressed`를 받아 이 스택을 부르는 코드, `IEscapeClosable`을 구현한 팝업, 일시정지 메뉴가 아직 없다.
