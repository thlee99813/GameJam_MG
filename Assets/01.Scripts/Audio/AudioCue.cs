using UnityEngine;

public enum AudioBus
{
    Bgm,
    Sfx,
    Ambient
}

[CreateAssetMenu(fileName = "AudioCue", menuName = "Audio/Audio Cue")]
public class AudioCue : ScriptableObject
{
    [SerializeField] private AudioBus _bus = AudioBus.Sfx;
    [SerializeField] private AudioClip[] _clips;
    [SerializeField, Range(0f, 1f)] private float _volume = 1f;
    [SerializeField] private Vector2 _pitchRange = Vector2.one;
    [SerializeField] private bool _loop;
    [SerializeField, Min(0f)] private float _fadeDuration = 0.5f;

    public AudioBus Bus => _bus;
    public float Volume => _volume;
    public bool Loop => _loop;
    public float FadeDuration => _fadeDuration;
    public float Pitch => Random.Range(_pitchRange.x, _pitchRange.y);

    /// <summary>등록된 클립 중 하나를 무작위로 반환한다. 비어 있으면 null.</summary>
    public AudioClip GetClip()
    {
        if (_clips == null || _clips.Length == 0) return null;
        return _clips[Random.Range(0, _clips.Length)];
    }
}
