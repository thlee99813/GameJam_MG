# 별빛 우편국

우편국 직원이 편지의 어구를 가리고 발송해 동기 세 명과 자신의 정신력을 관리한다. [여섯 주의 편지](../Planning/Letters.md)에 인물과 분기별 줄거리가 있다. 화면 배치와 그림 연결은 [편지 화면](LetterGame.md)을 따른다.

## 시작과 연결

- `Assets/00.Scenes/NightPost.unity`를 열어 재생한다. 기본 Main 씬과 독립적으로 작업한다. 제출용 화면은 [편지 화면](LetterGame.md)의 Main과 Play 씬이다. Windows 빌드는 `Assets/01.Scripts/Editor/NightPostBuild.cs`의 메뉴 `Magic Post/Build Windows x64`를 쓰며 빌드 목록에 켜진 씬을 담는다. 출력은 `Builds/NightPost/NightPost.exe`다.
- `Assets/01.Scripts/MagicPost/PostDeskController.cs`에 편지 JSON, View, 배경음과 세 효과음 Cue를 연결한다. `Assets/02.Prefabs/Manager/AudioManager.prefab`과 `Assets/06.Audio/MagicPost/`를 사용한다. 배경음은 처음부터 반복하며 편지 열기, 가리기와 복원, 발송 때 각 효과음을 한 번 재생한다.
- `Assets/01.Scripts/MagicPost/PostDeskView.cs`는 주차와 번호, 정신력, 편지와 결과를 그린다. EventSystem은 프로젝트 Input System의 UI/Point와 UI/Click을 쓴다. 버튼은 씬에서 Begin, Toggle(0~5), Send, Continue에 연결한다.

## 편지와 상태

- `Assets/08.Data/MagicPost.json`을 `Assets/01.Scripts/MagicPost/PostStory.cs` 형식으로 읽는다. friends 순서가 매주 세 통의 담당 순서다. letters 배열의 첫 항목이 1번이다. 본부와 가족은 수신인일 때만 분기를 만들며 다음 주에 같은 동기에게 답장해야 한다. 어구 여섯 개와 고정 서술어가 필요하다.
- `Assets/01.Scripts/MagicPost/PostSession.cs`가 한 판을 소유한다. Begin은 새 인스턴스를 만든다. Reading에서 Toggle은 언제, 어디서, 누가, 왜, 어떻게, 무엇을 순으로 0~5번을 반전한다. Send 성공 시 Sent에 편지 번호와 가린 어구 비트 마스크를 한 번 기록한다. 예를 들어 0번과 5번을 가리면 33이다.
- 가린 개수는 직원 36에서 빼고 나머지는 수신 동기 16에서 뺀다. 하한은 0이다. 본부와 가족은 차감하지 않는다. 5번을 가리면 해당 동기의 다음 답장만 alternate를 쓰고 비공개 결과를 출력한다.
- Receipt에서 결과를 읽고 Continue로 진행한다. Health(i)가 0이면 결과에 반송 안내를 추가하고 해당 동기의 다음 차례부터 Returned로 처리한다. 발송과 차감 없이 Continue만 가능하다.
- 직원 정신력 0이 우선이며, 현재까지의 기록으로 끝낸다. 그 외에는 마지막 편지 처리 후 동기별 연락 두절 또는 공개 횟수 0, 1, 2에 대응하는 결말을 읽는다. 중간 저장은 없다.

## 확인

- 기대 동작은 편지별로 한 번만 차감되고, 분기 어구를 가리면 다음 주 해당 동기에게만 대체 답장이 오는 것이다.
- Unity에서 JSON과 씬을 다시 열어 버튼 10개와 필수 참조, 표시 글자의 폰트 지원을 확인했다. 공개 여부 64조합, 가리기 취소, 발송 후 재입력 차단, 전원 반송과 직원 정신력 소진을 검사했다.
- Windows 테스트 플레이어에서 Input System 마우스 이벤트로 18통 발송, 재시작, 6번째 편지에서 게임오버, 12통 발송 후 6통 반송을 확인했다. 직원 정신력이 소진되면 동기별 마지막 소식이 남는다. 1280×720과 1280×800에서 화면을 확인했다.
- 테스트 환경에서 출력 장치 초기화가 실패했다. 배경음과 효과음 3종의 AudioSource 재생은 각각 확인했고 실제 청취는 남았다.
- 자동 입력 코드를 제거한 Windows ZIP을 풀어 실행했다. 첫 편지의 ‘귀환 주문을’만 가려 보내면 직원 35, 하루 11, 소라와 이슬은 16으로 유지되는 것을 확인했다.
