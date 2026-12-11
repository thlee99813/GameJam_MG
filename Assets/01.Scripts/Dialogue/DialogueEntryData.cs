using System;
using UnityEngine;

/// <summary>대사 한 줄. 보통 DialogueSequenceData의 Import 버튼으로 생성된다.</summary>
[Serializable]
public class DialogueEntryData
{
    [SerializeField] private string _speakerId;
    [SerializeField] private string _speakerName;
    [SerializeField] private Sprite _characterSprite;
    [SerializeField] private DialoguePortraitSide _portraitSide;
    [SerializeField, TextArea] private string _text;

    public string SpeakerId => _speakerId;
    public string SpeakerName => _speakerName;
    public Sprite CharacterSprite => _characterSprite;
    public DialoguePortraitSide PortraitSide => _portraitSide;
    public string Text => _text;
    public bool IsNarration => string.IsNullOrEmpty(_speakerId);

    public DialogueEntryData(string speakerId, string speakerName, Sprite characterSprite, DialoguePortraitSide portraitSide, string text)
    {
        _speakerId = speakerId;
        _speakerName = speakerName;
        _characterSprite = characterSprite;
        _portraitSide = portraitSide;
        _text = text;
    }
}
