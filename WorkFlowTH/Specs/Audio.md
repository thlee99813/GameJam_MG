# 오디오

> 코드·에셋 기준, 미검증

## 목적

BGM·환경음·효과음을 한 곳에서 재생하고 버스별 볼륨을 관리한다.

## 진입점

- `Assets/01.Scripts/Audio/AudioManager.cs` (`AudioManager.Instance`)
  - 재생: `Play(cue)`는 Cue의 Bus에 따라 나눈다. 직접 부를 때는 `PlayBgm` · `PlayAmbient` · `PlaySfx`, 같은 배경음이 나오는 중인지는 `IsBgmPlaying(cue)`
  - 연타되는 효과음: `PlaySfx(cue, minInterval)`
  - 정지·페이드: `StopBgm` · `StopAmbient` · `FadeBgmVolume`, 대기가 필요하면 `StopBgmAndWait` · `StopAmbientAndWait`
  - 볼륨: `SetMasterVolume` · `SetBgmVolume` · `SetSfxVolume` · `SetAmbientVolume` · `SetVolumes` · `SaveCurrentVolumes`
- `Assets/01.Scripts/Audio/AudioCue.cs`: 클립 묶음, Bus, 볼륨, 피치 범위, 반복, 페이드 시간. `Create > Audio > Audio Cue`로 만든다.

## 동작

- BGM은 두 AudioSource를 교차 페이드한다. 같은 Cue를 다시 재생해도 처음부터 새로 시작한다.
- 효과음은 24개 소스를 돌려 쓴다. 모두 재생 중이면 순서대로 기존 소리를 끊는다.
- Cue에 클립이 여러 개면 무작위로 하나를 고른다. 클립이 없으면 경고만 남기고 재생하지 않는다.
- 페이드는 실시간 기준이라 일시정지 중에도 진행된다.
- 저장된 볼륨은 `Start`에서 PlayerPrefs(`Audio.*`)로 불러온다. 볼륨을 바꿔도 `SaveCurrentVolumes`를 부르기 전에는 저장되지 않는다.

## 씬 배치·연결

- `Assets/02.Prefabs/Manager/AudioManager.prefab`을 첫 씬에 둔다. `Assets/00.Scenes/Main.unity`와 `Assets/00.Scenes/Play.unity`에 있다. `Assets/00.Scenes/NightPost.unity`에도 있지만 빌드에 들어가지 않는다.
- 프리팹에 `Assets/06.Audio/Mixers/GameAudioMixer.mixer`와 세 그룹, 타이핑 효과음 Cue가 연결돼 있다. AudioSource는 비어 있으며 실행 시 자동 생성된다.
- 믹서에 `MasterVolume` · `BgmVolume` · `SfxVolume` · `AmbientVolume`이 노출돼 있어야 볼륨이 적용된다. 현재 네 개 모두 있다.
- Cue 에셋은 `Assets/06.Audio/Ambient/`, `Assets/06.Audio/SFX/`에 있다. 게임의 배경음, 봉투, 펜, 도장은 `Assets/06.Audio/MagicPost/`, 되돌리기, 정신력 감소, 무너짐, 게임오버는 `Assets/06.Audio/Game/`에 있다. 클립 일부는 비공개 서브모듈 `Assets/06.Audio/Licensed`에 있을 수 있다.

## 의존

- 쓰는 곳: [편지 화면](LetterGame.md), [게임 규칙](MagicPost.md), [씬 전환](SceneTransition.md), [대화](Dialogue.md), [컷씬](Cutscene.md)

## 미정

- 옵션 화면이 없어 볼륨 변경·저장을 호출하는 곳이 없다.
