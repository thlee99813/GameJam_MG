using System;
using UnityEngine;

public enum DialoguePortraitSide
{
    Left,
    Right
}

/// <summary>대사 텍스트의 화자 ID를 표시 이름·초상화·위치와 연결한다.</summary>
[Serializable]
public class DialogueSpeakerBinding
{
    [SerializeField] private string _speakerId;
    [SerializeField] private string _displayName;
    [SerializeField] private Sprite _characterSprite;
    [SerializeField] private DialoguePortraitSide _portraitSide;

    public string SpeakerId => _speakerId;
    public string DisplayName => string.IsNullOrEmpty(_displayName) ? _speakerId : _displayName;
    public Sprite CharacterSprite => _characterSprite;
    public DialoguePortraitSide PortraitSide => _portraitSide;
}
