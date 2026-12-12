# 대화

> 코드 기준, 미검증

## 목적

대사 묶음을 대화창에 타이핑으로 보여 주고 끝나면 호출한 쪽에 알린다.

## 진입점

- `Assets/01.Scripts/Dialogue/DialoguePlayer.cs`
  - `Play(sequence, 진행 방식, 완료 콜백)`: 진행 방식을 생략하면 Manual
  - `Submit()`: 타이핑 중이면 완성, 아니면 다음 대사. 버튼에 연결할 수 있다.
  - `Advance()` · `JumpToEntry(번호)` · `Skip()` · `SetAdvanceMode(방식)`
  - 이벤트: `EntryShown(번호)`, `Completed`
- `Assets/01.Scripts/Dialogue/DialogueSequenceData.cs`: 대사 에셋. `Create > Data > Dialogue > Dialogue Sequence`
- `Assets/01.Scripts/Dialogue/DialogueAdvanceMode.cs`: `Manual`(입력), `Auto`(일정 시간 뒤), `External`(코드에서 `Advance` 호출)

## 대사 작성

1. `.txt`에 한 줄에 대사 하나씩 `화자ID<Tab>대사`로 쓴다. `#` 줄은 주석, `\n`은 줄바꿈, 탭이 없는 줄은 나레이션이다.
2. 에셋의 Speaker Bindings에 화자 ID별 이름·초상화·좌우 위치를 적는다.
3. Source Text에 파일을 넣고 **Import From Source Text**를 누른다. 텍스트나 바인딩을 고치면 다시 눌러야 반영된다.

전체를 다시 가져오려면 `Tools > Template > Reimport All Dialogue Sequences`를 쓴다. 바인딩이 없는 화자는 ID가 이름으로 나오고 경고가 남는다.

## 동작

- 대화를 연 입력이 첫 대사를 바로 넘기지 않도록 시작한 프레임의 Submit은 무시한다.
- 타이핑과 자동 진행은 timeScale과 무관하게 흐르고 ESC 일시정지 중에는 멈춘다. 그동안 입력도 무시한다.
- `_pauseGameWhilePlaying`을 켜면 대화 동안 게임 시간을 멈춘다. 기본값은 꺼짐이다.
- `을/를`, `이/가`, `은/는`, `과/와`, `으로/로`는 앞 글자 받침에 맞게 바뀐다.
- 대사가 없으면 경고를 남기고 완료 콜백을 바로 부른다.
- 재생 중 다시 `Play`하면 새 대화로 바뀌고 이전 완료 콜백은 불리지 않는다.

## 씬 배치·연결

- 대화창 UI와 `DialoguePlayer`를 씬에 만들고 `_root`, `_dialogueText`, 화자 이름·초상화·계속 표시를 연결한다. `_dialogueText`는 필수고 나머지는 비워도 된다.
- `DialoguePlayer`는 `_root` 바깥의 켜진 오브젝트에 둔다. `_root`는 대화가 없을 때 꺼진다.
- 준비된 프리팹과 대사 에셋이 없다.

## 의존

- [공용 입력](Input.md), [시간·일시정지](TimePause.md), [오디오](Audio.md)(타이핑 소리)는 있으면 연동하고 없어도 동작한다. 입력이 없으면 `Submit`을 버튼 등에 직접 연결한다.
