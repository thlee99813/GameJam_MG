using UnityEngine;

/// <summary>
/// 대화 묶음. 원본 텍스트(.txt)를 넣고 인스펙터의 Import 버튼을 누르면 Entries가 채워진다.
///
/// 텍스트 형식 (한 줄 = 대사 하나, 화자와 대사는 탭으로 구분)
///   # 주석
///   hero	안녕, 처음 보는 얼굴이네.
///   npc	여기는 처음이라서요.\n잘 부탁드려요.     ← \n 은 줄바꿈
///   탭 없이 쓴 줄은 화자 없는 나레이션
/// </summary>
[CreateAssetMenu(fileName = "Dialogue_", menuName = "Data/Dialogue/Dialogue Sequence")]
public class DialogueSequenceData : ScriptableObject
{
    [SerializeField] private TextAsset _sourceText;
    [SerializeField] private DialogueSpeakerBinding[] _speakerBindings;
    [SerializeField] private DialogueEntryData[] _entries;

    public TextAsset SourceText => _sourceText;
    public DialogueSpeakerBinding[] SpeakerBindings => _speakerBindings;
    public DialogueEntryData[] Entries => _entries;

#if UNITY_EDITOR
    public void SetEntries(DialogueEntryData[] entries)
    {
        _entries = entries;
    }
#endif
}
