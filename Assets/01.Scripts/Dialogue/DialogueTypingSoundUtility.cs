using TMPro;

public static class DialogueTypingSoundUtility
{
    /// <summary>방금 보인 글자가 공백·문장부호가 아니면 타이핑 효과음을 낸다. (AudioManager가 없으면 무시)</summary>
    public static void TryPlay(TMP_Text text, int visibleCharacterCount)
    {
        if (AudioManager.Instance == null || visibleCharacterCount <= 0) return;
        if (visibleCharacterCount > text.textInfo.characterCount) return;

        char character = text.textInfo.characterInfo[visibleCharacterCount - 1].character;

        if (char.IsWhiteSpace(character) || char.IsPunctuation(character))
            return;

        AudioManager.Instance.PlayDialogueTypingSfx();
    }
}
