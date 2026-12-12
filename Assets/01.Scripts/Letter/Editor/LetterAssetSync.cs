using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>정해진 경로의 그림·소리·데이터를 LetterAssetSet에 연결한다. 파일이 들어오거나 바뀌면 자동으로 다시 맞춘다.</summary>
public class LetterAssetSync : AssetPostprocessor
{
    private const string ASSET_SET_PATH = "Assets/08.Data/Letters/LetterAssetSet.asset";
    private const string STORY_PATH = "Assets/08.Data/MagicPost.json";
    private const string BALANCE_PATH = "Assets/08.Data/MagicPostBalance.json";
    private const string OFFICE_FOLDER = "Assets/04.Art/Textures/PostOffice/";
    private const string CHARACTER_FOLDER = "Assets/04.Art/Textures/Characters/";
    private const string AUDIO_FOLDER = "Assets/06.Audio/Game/";
    private const string POST_AUDIO_FOLDER = "Assets/06.Audio/MagicPost/";

    private const float BORDER_PIXELS = 8f;

    private static readonly string[] _officeSprites =
    {
        "Desk", "LetterPaper", "Envelope", "Stamp", "StampMark", "Pen", "PortraitFrame", "Title",
        "Panel", "Button", "ButtonHover"
    };

    private static readonly string[] _borderedSprites = { "Panel", "Button", "ButtonHover" };

    // 같은 이름이 여러 개면 앞의 형식을 쓴다.
    private static readonly string[] _audioExtensions = { ".wav", ".ogg", ".mp3" };

    private static readonly string[] _characters = { "Hero", "Haru", "Sora", "Iseul" };

    private static bool _isSyncQueued;

    // 임포트 설정을 바꾸면 올려서 이미 들어온 그림도 다시 임포트되게 한다.
    public override uint GetVersion() => 2;

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(OFFICE_FOLDER) && !assetPath.StartsWith(CHARACTER_FOLDER)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;

        if (_borderedSprites.Any(spriteName => assetPath == $"{OFFICE_FOLDER}{spriteName}.png"))
            importer.spriteBorder = Vector4.one * BORDER_PIXELS;
    }

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (_isSyncQueued || !imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(IsWatched)) return;

        _isSyncQueued = true;
        EditorApplication.delayCall += () =>
        {
            _isSyncQueued = false;
            Sync();
        };
    }

    private static bool IsWatched(string path) =>
        path == STORY_PATH || path == BALANCE_PATH || path.StartsWith(OFFICE_FOLDER) || path.StartsWith(CHARACTER_FOLDER) ||
        (path.StartsWith(AUDIO_FOLDER) && _audioExtensions.Any(path.EndsWith));

    [MenuItem("Tools/Letter/Sync Assets")]
    private static void SyncFromMenu() => Sync();

    public static LetterAssetSet Load() => AssetDatabase.LoadAssetAtPath<LetterAssetSet>(ASSET_SET_PATH);

    public static void Sync()
    {
        LetterAssetSet assets = Load();
        if (assets == null)
        {
            assets = ScriptableObject.CreateInstance<LetterAssetSet>();
            AssetDatabase.CreateAsset(assets, ASSET_SET_PATH);
        }

        var target = new SerializedObject(assets);
        target.FindProperty("_story").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(STORY_PATH);
        target.FindProperty("_balance").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(BALANCE_PATH);

        SerializedProperty sprites = target.FindProperty("_sprites");
        sprites.arraySize = _officeSprites.Length;
        for (int i = 0; i < _officeSprites.Length; i++)
        {
            SerializedProperty entry = sprites.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("name").stringValue = _officeSprites[i];
            entry.FindPropertyRelative("sprite").objectReferenceValue = LoadSprite(OFFICE_FOLDER + _officeSprites[i]);
        }

        SerializedProperty portraits = target.FindProperty("_portraits");
        portraits.arraySize = _characters.Length;
        for (int i = 0; i < _characters.Length; i++)
        {
            string path = CHARACTER_FOLDER + _characters[i];
            SerializedProperty entry = portraits.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("id").stringValue = _characters[i].ToLowerInvariant();
            entry.FindPropertyRelative("normal").objectReferenceValue = LoadSprite(path);
            entry.FindPropertyRelative("tired").objectReferenceValue = LoadSprite(path + "_Tired");
            entry.FindPropertyRelative("broken").objectReferenceValue = LoadSprite(path + "_Broken");
        }

        LinkPostCue(target, "_bgm", "NightPost");
        LinkPostCue(target, "_envelope", "Envelope");
        LinkPostCue(target, "_mark", "Pen");
        LinkPostCue(target, "_stamp", "Stamp");
        SetCue(target, "_unmark", "Unmark", 0.7f, 0.05f);
        SetCue(target, "_sanityDown", "SanityDown", 0.8f, 0f);
        SetCue(target, "_break", "Break", 0.9f, 0f);
        SetCue(target, "_gameOver", "GameOver", 0.9f, 0f);

        if (target.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssetIfDirty(assets);
    }

    private static Sprite LoadSprite(string pathWithoutExtension) =>
        AssetDatabase.LoadAssetAtPath<Sprite>(pathWithoutExtension + ".png");

    /// <summary>이미 만들어 둔 Cue를 그대로 연결한다. 볼륨과 클립은 그 Cue에서 고친다.</summary>
    private static void LinkPostCue(SerializedObject target, string field, string cueName)
    {
        var cue = AssetDatabase.LoadAssetAtPath<AudioCue>($"{POST_AUDIO_FOLDER}{cueName}.asset");
        if (cue == null)
        {
            Debug.LogWarning($"[LetterAssetSync] {POST_AUDIO_FOLDER}{cueName}.asset이 없습니다. 지금 연결을 유지합니다.");
            return;
        }

        target.FindProperty(field).objectReferenceValue = cue;
    }

    /// <summary>
    /// 이름이 맞는 소리를 Cue에 넣고 연결한다. 이미 있는 Cue는 조절한 값을 지키고 빠진 클립만 채운다.
    /// 소리 파일이 없으면 지금 연결을 그대로 두고 경고한다.
    /// </summary>
    private static void SetCue(SerializedObject target, string field, string fileName, float volume, float pitchSpread)
    {
        AudioClip clip = LoadClip(fileName);
        if (clip == null)
        {
            Debug.LogWarning($"[LetterAssetSync] {AUDIO_FOLDER}{fileName} 소리 파일(wav, ogg, mp3)이 없습니다. 지금 연결을 유지합니다.");
            return;
        }

        string cuePath = $"{AUDIO_FOLDER}Cue_{fileName}.asset";
        var cue = AssetDatabase.LoadAssetAtPath<AudioCue>(cuePath);
        if (cue == null)
        {
            cue = CreateCue(volume, pitchSpread);
            AssetDatabase.CreateAsset(cue, cuePath);
        }

        FillMissingClip(cue, clip);
        target.FindProperty(field).objectReferenceValue = cue;
    }

    private static AudioClip LoadClip(string fileName)
    {
        AudioClip[] clips = _audioExtensions
            .Select(extension => AssetDatabase.LoadAssetAtPath<AudioClip>(AUDIO_FOLDER + fileName + extension))
            .Where(clip => clip != null).ToArray();

        if (clips.Length > 1)
            Debug.LogWarning($"[LetterAssetSync] {fileName} 소리가 여러 형식으로 있습니다. 쓰지 않는 파일을 지워 주세요: " +
                             string.Join(", ", clips.Select(AssetDatabase.GetAssetPath)));
        return clips.FirstOrDefault();
    }

    private static AudioCue CreateCue(float volume, float pitchSpread)
    {
        var cue = ScriptableObject.CreateInstance<AudioCue>();
        var serialized = new SerializedObject(cue);
        serialized.FindProperty("_bus").intValue = (int)AudioBus.Sfx;
        serialized.FindProperty("_volume").floatValue = volume;
        serialized.FindProperty("_pitchRange").vector2Value = new Vector2(1f - pitchSpread, 1f + pitchSpread);
        serialized.FindProperty("_loop").boolValue = false;
        serialized.FindProperty("_fadeDuration").floatValue = 0f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return cue;
    }

    /// <summary>Cue의 클립 목록이 비었거나 파일이 사라진 칸이 있으면 그 자리에 넣는다.</summary>
    private static void FillMissingClip(AudioCue cue, AudioClip clip)
    {
        var serialized = new SerializedObject(cue);
        SerializedProperty clips = serialized.FindProperty("_clips");
        if (clips.arraySize == 0) clips.arraySize = 1;

        for (int i = 0; i < clips.arraySize; i++)
        {
            SerializedProperty slot = clips.GetArrayElementAtIndex(i);
            if (slot.objectReferenceValue == null) slot.objectReferenceValue = clip;
        }

        if (!serialized.ApplyModifiedPropertiesWithoutUndo()) return;
        EditorUtility.SetDirty(cue);
        AssetDatabase.SaveAssetIfDirty(cue);
    }
}
