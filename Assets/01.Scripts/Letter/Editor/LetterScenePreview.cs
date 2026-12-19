using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 실행하지 않아도 씬에서 실제 그림과 글이 보이게 첫 편지와 예시 글을 채운다.
/// 실행하면 게임이 같은 자리에 진짜 내용을 다시 넣는다. 손으로 고친 배치는 건드리지 않는다.
/// </summary>
public static class LetterScenePreview
{
    private static readonly string[] _scenePaths = { "Assets/00.Scenes/Main.unity", "Assets/00.Scenes/Play.unity" };

    // 플레이 화면 아래로 주차와 결과, 그 아래로 결말을 펼친다.
    private static readonly (string Name, Vector2 EditPosition)[] _screens =
    {
        ("WeekPanel", new Vector2(-480f, -800f)),
        ("ResultPanel", new Vector2(480f, -800f)),
        ("EndingPanel", new Vector2(0f, -1600f))
    };

    [MenuItem("Tools/Letter/Refresh Preview")]
    private static void RefreshOpenScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        Apply(scene);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    /// <summary>배치 실행용. 타이틀과 플레이 씬의 미리보기를 채우고 저장한다.</summary>
    public static void RefreshAllScenes()
    {
        foreach (string path in _scenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Apply(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    public static void Apply(Scene scene)
    {
        LetterAssetSet assets = LetterAssetSync.Load();
        PostStory story = assets.LoadStory();
        PostBalance balance = story != null ? assets.LoadBalance(story) : null;
        if (balance == null) throw new InvalidOperationException("편지 데이터를 읽지 못해 미리보기를 채울 수 없습니다.");

        foreach (LetterTitleController title in FindAll<LetterTitleController>(scene))
            Get<TMP_Text>(title, "_titleText").text = assets.GameTitle;

        foreach (LetterSpriteSlot slot in FindAll<LetterSpriteSlot>(scene))
        {
            Sprite sprite = assets.GetSprite(new SerializedObject(slot).FindProperty("_spriteName").stringValue);
            if (sprite != null) LetterSpriteSlot.Apply(slot.GetComponent<Image>(), sprite);
        }

        foreach (LetterPlayController play in FindAll<LetterPlayController>(scene))
            FillPlay(play, story, balance);

        foreach (GameObject root in scene.GetRootGameObjects()) RecordPrefabChanges(root);
    }

    private static void FillPlay(LetterPlayController play, PostStory story, PostBalance balance)
    {
        PostLetter letter = story.letters[0];

        var hero = Get<LetterCharacterView>(play, "_heroView");
        KeepPortraitArea(hero);
        hero.Setup(string.Empty, balance.staff);

        SerializedProperty friends = new SerializedObject(play).FindProperty("_friendViews");
        for (int i = 0; i < friends.arraySize; i++)
        {
            var friend = (LetterCharacterView)friends.GetArrayElementAtIndex(i).objectReferenceValue;
            KeepPortraitArea(friend);
            friend.Setup(story.friends[i].name, balance.friend);
        }

        FillPaper(Get<LetterPaperView>(play, "_paperView"), letter);
        Get<TMP_Text>(play, "_progressText").text = "1주차";
        Get<LetterStoryPanelView>(play, "_weekPanel").SetContent("1주차", string.Empty, false, false);
        Get<LetterStoryPanelView>(play, "_resultPanel").SetContent(string.Empty, letter.result, true, false);

        var ending = Get<LetterStoryPanelView>(play, "_endingPanel");
        KeepPortraitArea(ending);
        var firstFriend = (LetterCharacterView)friends.GetArrayElementAtIndex(0).objectReferenceValue;
        ending.SetContent(story.friends[0].name, story.friends[0].open, false, true, firstFriend.GetPortrait(balance.friend));

        SpreadScreens(play.transform.Find("Screen"));
    }

    private static void FillPaper(LetterPaperView paper, PostLetter letter)
    {
        var wordRoot = Get<RectTransform>(paper, "_wordRoot");
        for (int i = wordRoot.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(wordRoot.GetChild(i).gameObject);

        var prefab = Get<LetterWordView>(paper, "_wordPrefab");
        paper.Write(letter.from, letter.to, letter,
            () => (LetterWordView)PrefabUtility.InstantiatePrefab(prefab, wordRoot));
    }

    /// <summary>겹쳐 있던 화면을 처음 한 번만 펼친다. 이미 펼친 씬은 옮겨 둔 위치를 지킨다.</summary>
    private static void SpreadScreens(Transform screen)
    {
        if (screen.TryGetComponent(out LetterScreenLayout _)) return;

        var layout = new SerializedObject(screen.gameObject.AddComponent<LetterScreenLayout>());
        SerializedProperty slots = layout.FindProperty("_screens");
        slots.arraySize = _screens.Length;
        for (int i = 0; i < _screens.Length; i++)
        {
            var panel = (RectTransform)screen.Find(_screens[i].Name);
            if (panel == null) throw new InvalidOperationException($"펼칠 화면을 찾지 못했습니다: {_screens[i].Name}");

            SerializedProperty slot = slots.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("screen").objectReferenceValue = panel;
            slot.FindPropertyRelative("playPosition").vector2Value = panel.anchoredPosition;
            panel.anchoredPosition = _screens[i].EditPosition;
        }
        layout.ApplyModifiedPropertiesWithoutUndo();
        screen.GetComponent<RectMask2D>().enabled = false;
    }

    /// <summary>그림을 넣으면 칸 크기가 그림에 맞게 바뀌므로, 원래 자리 크기를 먼저 적어 둔다.</summary>
    private static void KeepPortraitArea(Component view)
    {
        var serialized = new SerializedObject(view);
        SerializedProperty area = serialized.FindProperty("_portraitArea");
        if (area.vector2Value != Vector2.zero) return;

        area.vector2Value = Get<Image>(view, "_portrait").rectTransform.sizeDelta;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void RecordPrefabChanges(GameObject root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(child)) continue;

            PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            foreach (Component component in child.GetComponents<Component>())
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
    }

    private static IEnumerable<T> FindAll<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private static T Get<T>(Component target, string field) where T : UnityEngine.Object
    {
        var value = new SerializedObject(target).FindProperty(field)?.objectReferenceValue as T;
        return value != null ? value : throw new InvalidOperationException($"{target.name}의 {field} 연결이 비었습니다.");
    }
}
