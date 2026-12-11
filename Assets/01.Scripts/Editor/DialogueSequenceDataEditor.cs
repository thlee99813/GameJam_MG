using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialogueSequenceData))]
public class DialogueSequenceDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var sequence = (DialogueSequenceData)target;
        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(sequence.SourceText == null))
        {
            if (GUILayout.Button("Import From Source Text", GUILayout.Height(28)))
                Import(sequence);
        }

        EditorGUILayout.HelpBox("형식: 화자ID<Tab>대사  ·  # 주석  ·  \\n 줄바꿈  ·  탭 없는 줄은 나레이션", MessageType.None);
    }

    public static void Import(DialogueSequenceData sequence)
    {
        if (sequence.SourceText == null)
        {
            Debug.LogWarning($"[Dialogue] Source Text가 비어 있습니다: {sequence.name}", sequence);
            return;
        }

        string[] lines = sequence.SourceText.text.Replace("\r\n", "\n").Split('\n');
        var entries = new List<DialogueEntryData>();
        var missingSpeakers = new HashSet<string>();

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#")) continue;

            int tabIndex = line.IndexOf('\t');
            string speakerId = tabIndex >= 0 ? line.Substring(0, tabIndex).Trim() : string.Empty;
            string text = (tabIndex >= 0 ? line.Substring(tabIndex + 1) : line).Trim().Replace("\\n", "\n");

            if (string.IsNullOrEmpty(speakerId))
            {
                entries.Add(new DialogueEntryData(string.Empty, string.Empty, null, DialoguePortraitSide.Left, text));
                continue;
            }

            DialogueSpeakerBinding speaker = FindSpeaker(sequence, speakerId);

            if (speaker == null)
            {
                // 바인딩이 없으면 ID를 이름으로 쓰고 경고만 남긴다 (잼 중 빠르게 작업하기 위함).
                missingSpeakers.Add(speakerId);
                entries.Add(new DialogueEntryData(speakerId, speakerId, null, DialoguePortraitSide.Left, text));
                continue;
            }

            entries.Add(new DialogueEntryData(speaker.SpeakerId, speaker.DisplayName, speaker.CharacterSprite, speaker.PortraitSide, text));
        }

        Undo.RecordObject(sequence, "Import Dialogue");
        sequence.SetEntries(entries.ToArray());
        EditorUtility.SetDirty(sequence);
        AssetDatabase.SaveAssetIfDirty(sequence);

        if (missingSpeakers.Count > 0)
            Debug.LogWarning($"[Dialogue] {sequence.name}: Speaker Bindings에 없는 화자 → ID를 이름으로 사용: {string.Join(", ", missingSpeakers)}", sequence);

        Debug.Log($"[Dialogue] {sequence.name}: {entries.Count}줄 임포트", sequence);
    }

    private static DialogueSpeakerBinding FindSpeaker(DialogueSequenceData sequence, string speakerId)
    {
        DialogueSpeakerBinding[] bindings = sequence.SpeakerBindings;
        if (bindings == null) return null;

        for (int i = 0; i < bindings.Length; i++)
        {
            if (bindings[i] != null && bindings[i].SpeakerId == speakerId)
                return bindings[i];
        }

        return null;
    }

    [MenuItem("Tools/Template/Reimport All Dialogue Sequences")]
    private static void ReimportAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueSequenceData");

        foreach (string guid in guids)
        {
            var sequence = AssetDatabase.LoadAssetAtPath<DialogueSequenceData>(AssetDatabase.GUIDToAssetPath(guid));
            if (sequence != null && sequence.SourceText != null) Import(sequence);
        }

        Debug.Log($"[Dialogue] 전체 재임포트 완료: {guids.Length}개");
    }
}
