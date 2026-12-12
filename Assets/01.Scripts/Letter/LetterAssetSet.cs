using System;
using UnityEngine;

public enum LetterMood
{
    Normal,
    Tired,
    Broken
}

[Serializable]
public class LetterPortraitSet
{
    public string id;
    public Sprite normal;
    public Sprite tired;
    public Sprite broken;
}

[Serializable]
public class LetterSpriteEntry
{
    public string name;
    public Sprite sprite;
}

/// <summary>
/// 편지 게임이 쓰는 데이터·그림·소리 연결표. 파일이 정해진 경로에 들어오면 LetterAssetSync가 자동으로 채운다.
/// 비어 있는 그림은 화면에서 단색으로, 비어 있는 소리는 무음으로 처리한다.
/// </summary>
public class LetterAssetSet : ScriptableObject
{
    [SerializeField] private string _gameTitle = "Return to Magical Girls";
    [SerializeField] private TextAsset _story;
    [SerializeField] private TextAsset _balance;
    [SerializeField] private LetterSpriteEntry[] _sprites = Array.Empty<LetterSpriteEntry>();
    [SerializeField] private LetterPortraitSet[] _portraits = Array.Empty<LetterPortraitSet>();

    [Header("Audio")]
    [SerializeField] private AudioCue _mark;
    [SerializeField] private AudioCue _unmark;
    [SerializeField] private AudioCue _stamp;
    [SerializeField] private AudioCue _envelope;
    [SerializeField] private AudioCue _sanityDown;
    [SerializeField] private AudioCue _break;
    [SerializeField] private AudioCue _gameOver;
    [SerializeField] private AudioCue _bgm;

    public string GameTitle => _gameTitle;
    public AudioCue Mark => _mark;
    public AudioCue Unmark => _unmark;
    public AudioCue Stamp => _stamp;
    public AudioCue Envelope => _envelope;
    public AudioCue SanityDown => _sanityDown;
    public AudioCue Break => _break;
    public AudioCue GameOver => _gameOver;
    public AudioCue Bgm => _bgm;

    /// <summary>편지 글을 읽는다. 읽을 수 없으면 원인을 오류로 남기고 null을 돌려준다.</summary>
    public PostStory LoadStory()
    {
        PostStory story = Load<PostStory>(_story, "MagicPost.json", loaded => loaded.Validate());
        if (story == null) return null;

        for (int i = 0; i < story.letters.Length; i++)
        {
            if (story.letters[i].IsOutgoing && !story.HasMisreadText(i))
                Debug.LogWarning($"[LetterAssetSet] {i + 1}번 편지에 오해한 글이 없어 그대로 전해진 것으로 처리합니다.", _story);
        }
        return story;
    }

    /// <summary>편지의 숨은 수치를 읽는다. 읽을 수 없으면 원인을 오류로 남기고 null을 돌려준다.</summary>
    public PostBalance LoadBalance(PostStory story) =>
        Load<PostBalance>(_balance, "MagicPostBalance.json", loaded => loaded.Validate(story));

    private T Load<T>(TextAsset file, string fileName, Action<T> validate) where T : class
    {
        if (file == null)
        {
            Debug.LogError($"[LetterAssetSet] {fileName}이 연결되지 않았습니다.", this);
            return null;
        }

        try
        {
            T data = JsonUtility.FromJson<T>(file.text);
            if (data == null) throw new FormatException("파일이 비어 있습니다.");

            validate(data);
            return data;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            Debug.LogError($"[LetterAssetSet] {fileName}을 읽지 못했습니다: {exception.Message}", file);
            return null;
        }
    }

    public Sprite GetSprite(string spriteName) =>
        Array.Find(_sprites, entry => entry.name == spriteName)?.sprite;

    /// <summary>표정 그림이 아직 없으면 기본 얼굴을 돌려준다.</summary>
    public Sprite GetPortrait(string id, LetterMood mood)
    {
        LetterPortraitSet portrait = Array.Find(_portraits, entry => entry.id == id);
        if (portrait == null) return null;

        Sprite sprite = mood switch
        {
            LetterMood.Tired => portrait.tired,
            LetterMood.Broken => portrait.broken != null ? portrait.broken : portrait.tired,
            _ => portrait.normal
        };
        return sprite != null ? sprite : portrait.normal;
    }

    public static LetterMood GetMood(int sanity, int maxSanity)
    {
        if (sanity <= 0) return LetterMood.Broken;
        return sanity * 2 <= maxSanity ? LetterMood.Tired : LetterMood.Normal;
    }
}
