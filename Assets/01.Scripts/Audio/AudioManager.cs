using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// BGM(크로스페이드), Ambient, SFX(풀링) 재생과 믹서 볼륨을 관리한다.
/// 믹서 그룹과 AudioSource를 비워 두면 Init에서 자동으로 찾거나 만든다.
/// </summary>
public class AudioManager : Singleton<AudioManager>
{
    private const string MASTER_VOLUME_PARAMETER = "MasterVolume";
    private const string BGM_VOLUME_PARAMETER = "BgmVolume";
    private const string SFX_VOLUME_PARAMETER = "SfxVolume";
    private const string AMBIENT_VOLUME_PARAMETER = "AmbientVolume";
    private const string VOLUME_PREFS_KEY_PREFIX = "Audio.";
    private const float MINIMUM_DECIBEL = -80f;

    [Header("Mixer")]
    [SerializeField] private AudioMixer _audioMixer;
    [SerializeField] private AudioMixerGroup _bgmGroup;
    [SerializeField] private AudioMixerGroup _sfxGroup;
    [SerializeField] private AudioMixerGroup _ambientGroup;

    [Header("Sources (비워 두면 자동 생성)")]
    [SerializeField] private AudioSource _bgmSourceA;
    [SerializeField] private AudioSource _bgmSourceB;
    [SerializeField] private AudioSource _ambientSource;
    [SerializeField] private Transform _sfxPoolParent;
    [SerializeField, Min(1)] private int _sfxPoolSize = 24;

    [Header("Dialogue Typing")]
    [SerializeField] private AudioCue _dialogueTypingSfx;
    [SerializeField, Min(0f)] private float _dialogueTypingSfxInterval = 0.06f;

    public float MasterVolume { get; private set; } = 1f;
    public float BgmVolume { get; private set; } = 1f;
    public float SfxVolume { get; private set; } = 1f;
    public float AmbientVolume { get; private set; } = 1f;

    private readonly List<AudioSource> _sfxSources = new();
    private readonly Dictionary<AudioCue, float> _lastSfxPlayTimes = new();
    private AudioSource _currentBgmSource;
    private AudioCue _currentBgmCue;
    private Coroutine _bgmFadeRoutine;
    private Coroutine _ambientFadeRoutine;
    private int _nextSfxSourceIndex;

    protected override void Init()
    {
        ResolveMixerGroups();

        if (_bgmSourceA == null) _bgmSourceA = CreateChildSource("AudioSource_BgmA");
        if (_bgmSourceB == null) _bgmSourceB = CreateChildSource("AudioSource_BgmB");
        if (_ambientSource == null) _ambientSource = CreateChildSource("AudioSource_Ambient");

        if (_sfxPoolParent == null)
        {
            _sfxPoolParent = new GameObject("SfxPool").transform;
            _sfxPoolParent.SetParent(transform, false);
        }

        _currentBgmSource = _bgmSourceA;
        CreateSfxPool();
    }

    private void Start()
    {
        // AudioMixer.SetFloat은 Awake에서 적용되지 않으므로 Start에서 불러온다.
        if (Instance != this) return;
        LoadSavedVolumes();
    }

    #region Play

    /// <summary>Cue의 Bus에 맞춰 BGM/SFX/Ambient로 재생한다.</summary>
    public void Play(AudioCue cue)
    {
        if (cue == null) return;

        switch (cue.Bus)
        {
            case AudioBus.Bgm: PlayBgm(cue); break;
            case AudioBus.Ambient: PlayAmbient(cue); break;
            default: PlaySfx(cue); break;
        }
    }

    public void PlayBgm(AudioCue cue)
    {
        if (cue == null) return;
        PlayBgm(cue, cue.Volume, cue.FadeDuration);
    }

    public void PlayBgm(AudioCue cue, float fadeDuration)
    {
        if (cue == null) return;
        PlayBgm(cue, cue.Volume, fadeDuration);
    }

    public void PlayBgm(AudioCue cue, float targetVolume, float fadeDuration)
    {
        AudioSource previousSource = _currentBgmSource;
        AudioSource nextSource = previousSource == _bgmSourceA ? _bgmSourceB : _bgmSourceA;

        if (!ConfigureSource(nextSource, cue, _bgmGroup)) return;

        nextSource.volume = 0f;
        nextSource.Play();

        RestartRoutine(ref _bgmFadeRoutine,
            CrossFade(previousSource, nextSource, Mathf.Clamp01(targetVolume), fadeDuration));

        _currentBgmSource = nextSource;
        _currentBgmCue = cue;
    }

    public bool IsBgmPlaying(AudioCue cue) => _currentBgmCue == cue && _currentBgmSource.isPlaying;

    public void FadeBgmVolume(float targetVolume, float duration)
    {
        RestartRoutine(ref _bgmFadeRoutine,
            FadeVolume(_currentBgmSource, Mathf.Clamp01(targetVolume), duration, stopAtEnd: false));
    }

    public void StopBgm(float fadeDuration)
    {
        RestartRoutine(ref _bgmFadeRoutine, FadeVolume(_currentBgmSource, 0f, fadeDuration, stopAtEnd: true));
    }

    public IEnumerator StopBgmAndWait(float fadeDuration)
    {
        StopRoutine(ref _bgmFadeRoutine);
        yield return FadeVolume(_currentBgmSource, 0f, fadeDuration, stopAtEnd: true);
    }

    public void PlayAmbient(AudioCue cue)
    {
        if (cue == null) return;
        PlayAmbient(cue, cue.FadeDuration);
    }

    public void PlayAmbient(AudioCue cue, float fadeDuration)
    {
        if (!ConfigureSource(_ambientSource, cue, _ambientGroup)) return;

        _ambientSource.volume = 0f;
        _ambientSource.Play();

        RestartRoutine(ref _ambientFadeRoutine, FadeVolume(_ambientSource, cue.Volume, fadeDuration, stopAtEnd: false));
    }

    public void StopAmbient(float fadeDuration)
    {
        RestartRoutine(ref _ambientFadeRoutine, FadeVolume(_ambientSource, 0f, fadeDuration, stopAtEnd: true));
    }

    public IEnumerator StopAmbientAndWait(float fadeDuration)
    {
        StopRoutine(ref _ambientFadeRoutine);
        yield return FadeVolume(_ambientSource, 0f, fadeDuration, stopAtEnd: true);
    }

    public AudioSource PlaySfx(AudioCue cue)
    {
        AudioSource source = GetAvailableSfxSource();
        if (!ConfigureSource(source, cue, _sfxGroup)) return null;

        source.volume = cue.Volume;
        source.Play();
        return source;
    }

    /// <summary>같은 Cue가 minInterval(초) 안에 다시 호출되면 무시한다. 타이핑·피격음처럼 연타되는 소리용.</summary>
    public AudioSource PlaySfx(AudioCue cue, float minInterval)
    {
        if (cue == null) return null;

        if (_lastSfxPlayTimes.TryGetValue(cue, out float lastTime) &&
            Time.unscaledTime - lastTime < minInterval)
            return null;

        _lastSfxPlayTimes[cue] = Time.unscaledTime;
        return PlaySfx(cue);
    }

    public void PlayDialogueTypingSfx()
    {
        PlaySfx(_dialogueTypingSfx, _dialogueTypingSfxInterval);
    }

    #endregion

    #region Volume

    public void SetMasterVolume(float volume)
    {
        MasterVolume = Mathf.Clamp01(volume);
        ApplyMixerVolume(MASTER_VOLUME_PARAMETER, MasterVolume);
    }

    public void SetBgmVolume(float volume)
    {
        BgmVolume = Mathf.Clamp01(volume);
        ApplyMixerVolume(BGM_VOLUME_PARAMETER, BgmVolume);
    }

    public void SetSfxVolume(float volume)
    {
        SfxVolume = Mathf.Clamp01(volume);
        ApplyMixerVolume(SFX_VOLUME_PARAMETER, SfxVolume);
    }

    public void SetAmbientVolume(float volume)
    {
        AmbientVolume = Mathf.Clamp01(volume);
        ApplyMixerVolume(AMBIENT_VOLUME_PARAMETER, AmbientVolume);
    }

    public void SetVolumes(float masterVolume, float bgmVolume, float sfxVolume, float ambientVolume)
    {
        SetMasterVolume(masterVolume);
        SetBgmVolume(bgmVolume);
        SetSfxVolume(sfxVolume);
        SetAmbientVolume(ambientVolume);
    }

    /// <summary>현재 볼륨을 PlayerPrefs에 저장한다. 옵션 창을 닫을 때 호출.</summary>
    public void SaveCurrentVolumes()
    {
        PlayerPrefs.SetFloat(VOLUME_PREFS_KEY_PREFIX + MASTER_VOLUME_PARAMETER, MasterVolume);
        PlayerPrefs.SetFloat(VOLUME_PREFS_KEY_PREFIX + BGM_VOLUME_PARAMETER, BgmVolume);
        PlayerPrefs.SetFloat(VOLUME_PREFS_KEY_PREFIX + SFX_VOLUME_PARAMETER, SfxVolume);
        PlayerPrefs.SetFloat(VOLUME_PREFS_KEY_PREFIX + AMBIENT_VOLUME_PARAMETER, AmbientVolume);
        PlayerPrefs.Save();
    }

    private void LoadSavedVolumes()
    {
        SetVolumes(
            PlayerPrefs.GetFloat(VOLUME_PREFS_KEY_PREFIX + MASTER_VOLUME_PARAMETER, 1f),
            PlayerPrefs.GetFloat(VOLUME_PREFS_KEY_PREFIX + BGM_VOLUME_PARAMETER, 1f),
            PlayerPrefs.GetFloat(VOLUME_PREFS_KEY_PREFIX + SFX_VOLUME_PARAMETER, 1f),
            PlayerPrefs.GetFloat(VOLUME_PREFS_KEY_PREFIX + AMBIENT_VOLUME_PARAMETER, 1f));
    }

    private void ApplyMixerVolume(string parameterName, float volume)
    {
        if (_audioMixer == null) return;

        float decibel = volume <= 0.0001f ? MINIMUM_DECIBEL : Mathf.Log10(volume) * 20f;
        _audioMixer.SetFloat(parameterName, decibel);
    }

    #endregion

    #region Setup

    private void ResolveMixerGroups()
    {
        if (_audioMixer == null) return;

        if (_bgmGroup == null) _bgmGroup = FindMixerGroup("BGM");
        if (_sfxGroup == null) _sfxGroup = FindMixerGroup("SFX");
        if (_ambientGroup == null) _ambientGroup = FindMixerGroup("Ambient");
    }

    private AudioMixerGroup FindMixerGroup(string groupName)
    {
        AudioMixerGroup[] groups = _audioMixer.FindMatchingGroups(groupName);
        return groups.Length > 0 ? groups[0] : null;
    }

    private AudioSource CreateChildSource(string sourceName)
    {
        var sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform, false);

        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    private void CreateSfxPool()
    {
        for (int i = 0; i < _sfxPoolSize; i++)
        {
            var sourceObject = new GameObject($"SFX_Source_{i:00}");
            sourceObject.transform.SetParent(_sfxPoolParent, false);

            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = _sfxGroup;

            _sfxSources.Add(source);
        }
    }

    private AudioSource GetAvailableSfxSource()
    {
        for (int i = 0; i < _sfxSources.Count; i++)
        {
            if (!_sfxSources[i].isPlaying)
                return _sfxSources[i];
        }

        // 모두 재생 중이면 순서대로 돌아가며 가장 오래된 소리를 끊는다.
        AudioSource source = _sfxSources[_nextSfxSourceIndex];
        _nextSfxSourceIndex = (_nextSfxSourceIndex + 1) % _sfxSources.Count;
        return source;
    }

    private bool ConfigureSource(AudioSource source, AudioCue cue, AudioMixerGroup mixerGroup)
    {
        if (cue == null) return false;

        AudioClip clip = cue.GetClip();
        if (clip == null)
        {
            Debug.LogWarning($"[AudioManager] '{cue.name}'에 클립이 없습니다.", cue);
            return false;
        }

        source.clip = clip;
        source.pitch = cue.Pitch;
        source.loop = cue.Loop;
        source.outputAudioMixerGroup = mixerGroup;
        return true;
    }

    #endregion

    #region Fade

    private void RestartRoutine(ref Coroutine routine, IEnumerator enumerator)
    {
        StopRoutine(ref routine);
        routine = StartCoroutine(enumerator);
    }

    private void StopRoutine(ref Coroutine routine)
    {
        if (routine == null) return;
        StopCoroutine(routine);
        routine = null;
    }

    private IEnumerator CrossFade(AudioSource previousSource, AudioSource nextSource, float targetVolume, float duration)
    {
        float previousStartVolume = previousSource.volume;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

            previousSource.volume = Mathf.Lerp(previousStartVolume, 0f, t);
            nextSource.volume = Mathf.Lerp(0f, targetVolume, t);
            yield return null;
        }

        previousSource.Stop();
        previousSource.volume = 0f;
        nextSource.volume = targetVolume;
    }

    private IEnumerator FadeVolume(AudioSource source, float targetVolume, float duration, bool stopAtEnd)
    {
        float startVolume = source.volume;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);
            source.volume = Mathf.Lerp(startVolume, targetVolume, t);
            yield return null;
        }

        source.volume = targetVolume;
        if (stopAtEnd) source.Stop();
    }

    #endregion
}
