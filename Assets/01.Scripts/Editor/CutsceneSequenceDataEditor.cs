using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CutsceneSequenceData))]
public class CutsceneSequenceDataEditor : Editor
{
    private const string NO_IMAGE_ID = "None";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var sequence = (CutsceneSequenceData)target;
        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(sequence.SourceText == null))
        {
            if (GUILayout.Button("Import From Source Text", GUILayout.Height(28)))
                Import(sequence);
        }

        EditorGUILayout.HelpBox("형식: # 제목  ·  @image 이미지ID  ·  빈 줄로 화면 구분", MessageType.None);
    }

    public static void Import(CutsceneSequenceData sequence)
    {
        if (sequence.SourceText == null)
        {
            Debug.LogWarning($"[Cutscene] Source Text가 비어 있습니다: {sequence.name}", sequence);
            return;
        }

        var entries = new List<CutsceneEntryData>();
        var missingImages = new HashSet<string>();
        string[] lines = sequence.SourceText.text.Replace("\r\n", "\n").Split('\n');

        string title = string.Empty;
        string imageId = NO_IMAGE_ID;
        bool shouldChangeImage = true;
        var paragraph = new StringBuilder();

        void Flush()
        {
            if (paragraph.Length == 0) return;

            entries.Add(new CutsceneEntryData(title, FindSprite(sequence, imageId, missingImages), paragraph.ToString(), shouldChangeImage));
            paragraph.Clear();
            shouldChangeImage = false;
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            if (line.StartsWith("#"))
            {
                Flush();
                title = line.TrimStart('#').Trim();
                imageId = NO_IMAGE_ID;
                shouldChangeImage = true;
                continue;
            }

            if (line.StartsWith("@image "))
            {
                Flush();
                imageId = line.Substring(7).Trim();
                shouldChangeImage = true;
                continue;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                Flush();
                continue;
            }

            if (paragraph.Length > 0) paragraph.Append('\n');
            paragraph.Append(line);
        }

        Flush();

        Undo.RecordObject(sequence, "Import Cutscene");
        sequence.SetEntries(entries.ToArray());
        EditorUtility.SetDirty(sequence);
        AssetDatabase.SaveAssetIfDirty(sequence);

        if (missingImages.Count > 0)
            Debug.LogWarning($"[Cutscene] {sequence.name}: Image Bindings에 없는 이미지 ID: {string.Join(", ", missingImages)}", sequence);

        Debug.Log($"[Cutscene] {sequence.name}: {entries.Count}개 장면 임포트", sequence);
    }

    private static Sprite FindSprite(CutsceneSequenceData sequence, string imageId, HashSet<string> missingImages)
    {
        if (imageId == NO_IMAGE_ID) return null;

        CutsceneImageBinding[] bindings = sequence.ImageBindings;

        if (bindings != null)
        {
            for (int i = 0; i < bindings.Length; i++)
            {
                if (bindings[i] != null && bindings[i].ImageId == imageId)
                    return bindings[i].Sprite;
            }
        }

        missingImages.Add(imageId);
        return null;
    }
}
