# 컷씬

> 코드 기준, 미검증

## 목적

이미지와 글로 된 장면을 순서대로 보여 주고 끝나면 호출한 쪽에 알린다.

## 진입점

- `Assets/01.Scripts/Cutscene/CutscenePlayer.cs`
  - `Play(완료 콜백)`: 인스펙터에 지정한 시퀀스
  - `Play(sequence, 완료 콜백)` · `Submit()` · `Skip()`
  - `IsPlaying`, `Finished` 이벤트
- `Assets/01.Scripts/Cutscene/CutsceneSequenceData.cs`: 컷씬 에셋. `Create > Data > Cutscene > Cutscene Sequence`

## 장면 작성

1. `.txt`에 `# 제목`, `@image 이미지ID`, 본문을 쓴다. 빈 줄로 화면을 나누며 이미지는 바꿀 때까지 유지된다. 새 제목이 나오면 이미지가 없는 상태로 돌아간다.
2. 에셋의 Image Bindings에 이미지 ID와 스프라이트를 연결한다.
3. Source Text에 파일을 넣고 **Import From Source Text**를 누른다. 고치면 다시 눌러야 반영된다.

바인딩이 없는 이미지 ID는 경고가 남고 이미지 없이 나온다.

## 동작

- 이미지가 바뀌면 교차 페이드가 끝난 뒤 글을 타이핑한다. 교차 페이드 중에는 Submit으로 넘길 수 없고 `Skip`은 된다.
- Submit은 타이핑 중이면 글을 완성하고, 아니면 다음 장면으로 간다. ESC 일시정지 중에는 무시한다.
- 기본값으로 컷씬 동안 게임 시간을 멈춘다. 마지막 페이드 아웃이 끝나면 일시정지를 풀고 완료를 알린다.
- 타이핑은 ESC 일시정지 중 멈추지만 이미지 페이드는 계속 진행된다.
- 장면이 없으면 경고를 남기고 완료 콜백을 바로 부른다.

## 예외

- 마지막 페이드 아웃 중에 오브젝트를 파괴하면 완료 콜백이 불리지 않고 `Cutscene` 일시정지가 남는다. 씬 전환은 완료 콜백에서 시작한다.

## 씬 배치·연결

- CanvasGroup이 있는 오브젝트에 `CutscenePlayer`를 두고 이미지 두 장과 각 CanvasGroup, `_dialogueText`를 연결한다. `_titleText`는 비워도 된다.
- 준비된 프리팹과 컷씬 에셋이 없다.

## 의존

- [공용 입력](Input.md), [시간·일시정지](TimePause.md), [오디오](Audio.md)(타이핑 소리)는 있으면 연동한다. 페이드에 DOTween을 쓴다.
