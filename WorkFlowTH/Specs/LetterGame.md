# 편지 화면

> 코드·에셋 기준. 실제로 확인한 것은 [확인 상태](#확인-상태)에 따로 적는다.

## 목적

타이틀(Main)과 플레이(Play) 씬에서 [게임 규칙](MagicPost.md)의 규칙을 화면으로 보여 준다. 정신력, 분기, 결말 계산은 `PostSession`이 맡고 이 화면은 결과만 표시한다.

## 글 바꾸는 법

1. `Assets/08.Data/MagicPost.json`을 UTF-8로 열어 고치고 저장한다. 항목의 뜻은 [여섯 주의 편지](../Planning/Letters.md#글을-고칠-때)에 있다.
2. Unity로 돌아와 `Assets/00.Scenes/Main.unity`에서 Play를 누른다.

- 문법이 틀리거나 필요한 항목이 비면 "편지 파일을 읽지 못했다" 화면이 나온다. 원인은 Console에 남는다.
- 숫자는 `Assets/08.Data/MagicPostBalance.json`에서 고친다. 뜻은 [게임 규칙](MagicPost.md#편지와-상태)에 있다.
- 게임 제목은 `Assets/08.Data/Letters/LetterAssetSet.asset`의 `Game Title`에서 바꾼다.
- 동기의 지역 이름은 `Assets/01.Scripts/Letter/Editor/LetterSceneBuilder.cs`의 `regions`와 Play 씬의 `Character_*/Region`에 있다.

## 소리 바꾸는 법

| 소리 | Cue | 나오는 때 |
| --- | --- | --- |
| 배경음 | `Assets/06.Audio/MagicPost/NightPost.asset` | 로비와 플레이. 시작을 누르면 끊기지 않고 이어지고, 다시 하기와 타이틀로는 처음부터 다시 나온다 |
| 봉투 | `Assets/06.Audio/MagicPost/Envelope.asset` | 편지가 올라올 때, 결말 장을 넘길 때 |
| 펜 | `Assets/06.Audio/MagicPost/Pen.asset` | 어구를 가릴 때 |
| 도장 | `Assets/06.Audio/MagicPost/Stamp.asset` | 보낼 때 |
| 되돌리기 | `Assets/06.Audio/Game/Cue_Unmark.asset` | 가린 어구를 되돌릴 때 |
| 정신력 감소 | `Assets/06.Audio/Game/Cue_SanityDown.asset` | 직원의 정신력이 깎일 때. 동기가 다친 것은 알리지 않는다 |
| 무너짐 | `Assets/06.Audio/Game/Cue_Break.asset` | 직원이나 동기의 정신력이 0이 될 때. 정신력 감소 대신 나온다 |
| 게임오버 | `Assets/06.Audio/Game/Cue_GameOver.asset` | 직원이 쓰러진 뒤 첫 장. 배경음은 멈춘다 |

- 같은 이름의 소리 파일로 덮어쓰면 바로 바뀐다. 볼륨과 음높이는 Cue에서 고친다.
- `Assets/06.Audio/Game/`은 `.wav`, `.ogg`, `.mp3`를 이름으로 찾아 연결한다. 형식을 바꾼 직후에는 몇 초 기다리거나 `Tools > Letter > Sync Assets`를 누른다. 파일이 없으면 연결을 그대로 두고 경고한다.

## 진입점

- `Assets/01.Scripts/Letter/LetterPlayController.cs`: `PostSession`을 만들고 편지, 결과, 결말 순서를 이끈다.
- `Assets/01.Scripts/Letter/LetterTitleController.cs`: 로비의 시작과 끝내기. 시작하면 배경을 플레이 크기까지 물린다.
- `Assets/01.Scripts/Letter/LetterEntranceView.cs`: 로비에서 넘어온 판의 주인공과 UI 등장.
- `Assets/01.Scripts/Letter/LetterAssetSet.cs`: 글, 그림, 소리를 모은 연결표. `LoadStory()`가 글을 읽고 검사한다.
- `Assets/01.Scripts/Letter/LetterScreenLayout.cs`: 씬에 펼쳐 둔 화면을 실행할 때 제자리로 옮긴다.
- `Assets/01.Scripts/Letter/Editor/LetterScenePreview.cs`: 씬에 실제 그림과 예시 글을 채운다.
- `Assets/01.Scripts/Letter/LetterPaperView.cs`: 어구 여섯 개와 서술어를 줄에 맞춰 놓고 편지의 움직임을 보여 준다.

## 동작

1. 시작을 누르면 [로비에서 등장](#로비와-등장)으로 이어진다. 주차가 바뀌면 주차를 알린다.
2. 편지가 올라오면 어구를 눌러 가리거나 되돌린다. 직원이 잃을 양만 막대와 숫자로 미리 보여 준다. 받는 동기의 액자를 밝힌다.
3. 첫 편지에만 조작 안내를 보여 준다.
4. 도장이나 보내기를 누르면 한 번만 보내고 결과 글을 보여 준다. 연락이 끊긴 동기의 차례에는 반송 글만 나온다.
5. 끝나면 동기별 결말을 얼굴과 함께 한 장씩 보여 준다. 직원이 쓰러졌으면 게임오버 글이 먼저 나온다.
6. 마지막 장에서 다시 하기는 등장 없이 플레이 씬을 새로 열고, 타이틀로는 처음 상태의 로비로 돌아간다.

- 동기의 정신력, 잃을 양, 답장이 달라진다는 사실은 화면에 드러내지 않는다. 동기의 상태는 얼굴로만 알 수 있다.
- 정신력이 절반 이하면 지친 얼굴, 0이면 그림자 얼굴을 쓴다.
- 시험할 때는 Play 씬 `PlayCanvas`의 `LetterPlayController`에서 `Seed`에 0이 아닌 값을 넣으면 같은 판이 나온다.
- 중간 저장은 없다.

## 로비와 등장

1. 로비(Main)는 플레이와 같은 배경을 1.5배로 확대하고 제목과 버튼만 보여 준다.
2. 시작을 누르면 제목과 버튼이 사라지고 1.2초 동안 플레이 크기까지 물러난다. 그동안 플레이 씬을 미리 읽어 두고 같은 화면에서 바로 바꾼다.
3. 주인공이 왼쪽에서 책상 뒤를 따라 들어온다. 이어서 동기 칸, 정신력, 나머지 조작 UI가 차례로 나타나고 1주차를 알린다. 시작부터 1주차까지 약 2.5초다.

- 클릭이나 확인 키로 남은 과정을 건너뛴다. 시작을 누른 뒤 0.3초 동안의 입력은 무시한다. 여러 번 눌러도 한 번만 시작한다.
- 로비의 확대 상태는 Main 씬 `TitleCanvas/Screen/Desk`의 위치와 크기다. 시간은 `TitleCanvas`의 `LetterTitleController`와 `PlayCanvas`의 `LetterEntranceView`에서 고친다.
- UI 모양을 바꾸면 새 UI에 `CanvasGroup`을 붙여 `LetterEntranceView`의 `Panels`에 나타날 순서대로 연결한다. 주인공은 `Hero`에 연결한다.

## 씬에서 보고 고치기

실행하지 않아도 씬에 실제 그림과 첫 편지, 예시 글이 보인다. Play 씬의 Scene 뷰에는 화면들이 세로로 펼쳐져 있다.

| 위치 | 화면 |
| --- | --- |
| 맨 위 (Y 0) | 플레이 화면. 게임 화면과 같은 자리다 |
| 가운데 (Y -800) | `WeekPanel`(주차 알림)과 `ResultPanel`(보낸 결과) |
| 맨 아래 (Y -1600) | `EndingPanel`(결말) |

- 펼친 세 화면의 실행 위치는 `PlayCanvas/Screen`의 `LetterScreenLayout`에 있는 `Play Position`이다. 씬에 놓인 위치는 편집용이다. 화면 안쪽의 배치와 크기는 씬에서 고친 그대로 게임에 나온다.
- `Screen`의 `RectMask2D`는 펼친 화면이 잘리지 않게 씬에서 꺼 두고 실행하면 켠다.
- 씬의 글과 얼굴은 예시다. 실행하면 같은 자리에 실제 내용이 들어간다. 글은 `MagicPost.json`에서, 그림은 `Assets/04.Art/Textures/`에서 바꾼다.
- 글이나 그림 크기를 바꾼 뒤 예시를 새로 맞추려면 씬을 열고 `Tools > Letter > Refresh Preview`를 누른 다음 저장한다. 손으로 옮긴 배치는 유지된다.

## 화면 배치와 그림 규칙

- 왼쪽에 직원, 가운데에 편지, 오른쪽에 하루, 소라, 이슬의 얼굴이 있다.
- 기준 화면은 1920×1080이다. 그림은 칸 수대로 저장하고 정수 배율로만 키운다. 얼굴 외의 그림은 2배다.
- 인물 그림은 `LetterCharacterView`의 `Portrait Area`(주인공 432×580, 동기 260×260)에 맞는 가장 큰 정수 배율을 자동으로 쓴다. 216×290은 2배, 432×580은 1배다. 자리를 10%까지 넘는 그림은 받아 준다. 비율이 달라도 늘어나지 않고 주인공의 아래 끝은 책상 윗선에 맞는다.
- 자리와 배수가 맞지 않으면 작게 보인다. 예를 들어 300×384는 2배로 키우면 정신력 칸을 덮어서 1배로 나온다.
- 직원(`Hero`)은 원본 그림(Ref98)에서 배경만 오려내고 Pixel Snapper만 거친 도트다. 얼굴을 다시 그리지 않는다.
- `_Tired`와 `_Broken`은 새로 그린 그림이 아니라 기본 그림의 색과 그늘을 바꾼 것이다.
- 편지지, 봉투, 펜, 도장, 액자, 버튼은 `Assets/04.Art/Textures/PostOffice/`에 있다. 같은 폴더의 밤 배경 `Title.png`는 이제 쓰지 않는다.

## 플레이 배경과 주인공

- Main의 `TitleCanvas/Screen/Desk`와 Play의 `PlayCanvas/Screen/Desk`는 `Assets/04.Art/Textures/PostOfficeLoop.png`를 쓴다. 기존 책상 높이에 맞춘 480×270 그림 72장을 왼쪽 위부터 8열 9행으로 배치했다. 배경은 1920×1080에서 4배로 보인다.
- `Assets/01.Scripts/Letter/LetterBackgroundView.cs`가 게임 시간에 맞춰 초당 12장씩 재생한다. 로비와 플레이가 같은 시계를 써서 씬이 바뀌어도 장면이 이어진다. 햇빛과 먼지는 6초마다 반복된다. 배경은 클릭을 받지 않는다.
- 직원은 `Assets/04.Art/Textures/Characters/Hero*.png`의 정지 그림을 쓴다. `Assets/01.Scripts/Letter/LetterCharacterView.cs`가 정신력에 맞춰 그림만 교체한다. 정신력이 줄어도 그림은 흔들리지 않고 막대가 줄어든다.

## 씬 배치·연결

- 빌드 목록에는 `Assets/00.Scenes/Main.unity`와 `Assets/00.Scenes/Play.unity`가 순서대로 있다. `Magic Post/Build Windows x64` 메뉴가 이 목록으로 `Builds/ReturnToMagicalGirls/ReturnToMagicalGirls.exe`를 만든다.
- 두 씬 모두 `AudioManager`, `GameInputManager`, `SceneTransitionManager` 프리팹이 있다. 뒤의 둘과 `LetterWord`, `LetterCharacter` 프리팹은 `Assets/02.Prefabs/Letter/`에 있다.
- 동기 칸의 순서는 `MagicPost.json`의 `friends` 순서(하루, 소라, 이슬)와 같아야 한다. 얼굴은 `Assets/04.Art/Textures/Characters/`의 `Haru`, `Sora`, `Iseul`과 `_Tired`, `_Broken`이다. 직원은 같은 폴더의 `Hero`를 쓴다.
- `Assets/01.Scripts/Letter/Editor/LetterAssetSync.cs`가 정해진 이름의 그림, 소리, 글을 연결표에 자동으로 넣는다.
- `Tools > Letter > Build Scenes`(`Assets/01.Scripts/Letter/Editor/LetterSceneBuilder.cs`)는 두 씬의 UI와 편지 프리팹을 새로 만든다. **손으로 고친 배치가 사라진다.**

## 의존

- [게임 규칙](MagicPost.md), [오디오](Audio.md), [씬 전환](SceneTransition.md), [공용 입력](Input.md). 움직임에는 DOTween, 글자에는 TextMesh Pro를 쓴다.
- 한글이 단어 중간에서 끊기지 않으려면 `Assets/TextMesh Pro/Resources/TMP Settings.asset`의 `Use Modern Line Breaking`이 켜져 있어야 한다.

## 확인 상태

- Windows 확인용 빌드에서 로비부터 첫 편지까지 매 프레임을 찍었다. 로비의 마지막 화면과 플레이의 첫 화면이 픽셀까지 같고 검은 화면이 없었다. 시작 연타, 물러나는 중과 등장 중의 건너뛰기, 다시 하기, 로비로 돌아가기를 확인했다.
- 로비가 들어간 확인용 빌드에서 세 경로를 두 판씩 끝까지 진행했다. 창 1920×1080과 1280×720, 전체 화면 1920×1200에서 예외가 없었다.
- 주인공 그림 다섯 크기와 동기 그림 네 크기에서 비율과 책상 윗선을 확인했다.
- Unity 6000.3.23f1 복사본의 Play 모드에서 배경이 6초에 71번에서 0번으로 돌아왔다. 첫 편지를 보내는 동안 직원의 위치가 유지됐다. 1920×1080 렌더에서 직원과 책상 윗선이 맞는 것을 확인했다.
- 에디터 Play 모드에서 확인: 모두 가리기(5통째 게임오버), 안 가리기, 핵심만 가리기(세 명 생존), 세 갈래 답장, 다시 하기, 타이틀로, 같은 씨앗의 재현, 동기 칸에 숫자와 막대가 없는 것.
- 씬에 그림과 화면을 펼친 뒤 에디터 Play 모드에서 로비부터 두 판을 자동으로 진행했다. 화면 78개의 배치, 그림, 글이 펼치기 전과 같았고 예외가 없었다. `Build Scenes`로 새로 만든 씬도 편집 화면이 같았다. 이 변경이 들어간 Windows 빌드는 미검증이다.
- `PostSession` 코드를 Unity 밖에서 전략마다 2만 판 돌려 결말 12개와 편지 갈래 30개가 모두 나오는 것을 확인했다.
- 배포용 `Builds/ReturnToMagicalGirls-Win64.zip`은 압축을 풀어 실행되는 것까지 확인했다.
- 미검증: 사람이 처음부터 끝까지 해 보기, 소리를 직접 듣기, 다른 PC에서 실행하기.
