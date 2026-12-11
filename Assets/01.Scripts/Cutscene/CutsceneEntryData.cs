using UnityEngine;

/// <summary>컷씬 한 장면(문단). 보통 CutsceneSequenceData의 Import 버튼으로 생성된다.</summary>
[System.Serializable]
public class CutsceneEntryData
{
    [SerializeField] private string _title;
    [SerializeField] private Sprite _cutsceneSprite;
    [SerializeField, TextArea] private string _text;
    [SerializeField] private bool _changeImage = true;

    public string Title => _title;
    public Sprite CutsceneSprite => _cutsceneSprite;
    public string Text => _text;
    public bool ChangeImage => _changeImage;

    public CutsceneEntryData(string title, Sprite cutsceneSprite, string text, bool changeImage)
    {
        _title = title;
        _cutsceneSprite = cutsceneSprite;
        _text = text;
        _changeImage = changeImage;
    }
}
