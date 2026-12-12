using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>LetterSceneBuilder가 쓰는 UI 조각과 직렬화 참조 연결 도구.</summary>
public static class LetterUiFactory
{
    public static readonly Vector2 Center = new(0.5f, 0.5f);
    public static readonly Vector2 ScreenSize = new(1920f, 1080f);

    public static readonly Color Ink = new(0.2f, 0.14f, 0.12f);
    public static readonly Color InkSoft = new(0.45f, 0.34f, 0.27f);
    public static readonly Color Cream = new(0.97f, 0.91f, 0.78f);
    public static readonly Color Amber = new(0.9f, 0.6f, 0.35f);
    public static readonly Color Panel = new(0.07f, 0.08f, 0.13f, 0.82f);
    public static readonly Color Clear = new(1f, 1f, 1f, 0f);

    public static TMP_FontAsset TextFont { get; set; }
    public static LetterAssetSet Assets { get; set; }

    public static RectTransform CreateCanvas(string canvasName)
    {
        var canvasObject = new GameObject(canvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // 화면 비율이 달라도 1920×1080 안에서만 보이게 자른다.
        RectTransform root = CreateRect("Screen", canvasObject.transform, Center, Vector2.zero, ScreenSize);
        root.gameObject.AddComponent<RectMask2D>();

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<EventSystem>().sendNavigationEvents = false;
        return root;
    }

    public static RectTransform CreateRect(string objectName, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static Image CreateImage(string objectName, Transform parent, Color color, Vector2 anchor, Vector2 position,
        Vector2 size, bool isRaycastTarget = false)
    {
        var image = CreateRect(objectName, parent, anchor, position, size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = isRaycastTarget;
        return image;
    }

    /// <summary>그림이 들어오면 바뀌는 이미지. 그림이 없으면 color 단색으로 보인다.</summary>
    public static Image CreateSprite(string objectName, Transform parent, string spriteName, Color color, Vector2 position,
        Vector2 size, bool isRaycastTarget = false)
    {
        Image image = CreateImage(objectName, parent, color, Center, position, size, isRaycastTarget);
        var slot = image.gameObject.AddComponent<LetterSpriteSlot>();
        Connect(slot, ("_assets", Assets));
        SetString(slot, "_spriteName", spriteName);
        return image;
    }

    public static TMP_Text CreateText(string objectName, Transform parent, string content, float size, Color color,
        Vector2 position, Vector2 area, TextAlignmentOptions alignment)
    {
        var text = CreateRect(objectName, parent, Center, position, area).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TextFont;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>9분할 테두리 그림을 다른 도트 그림처럼 2배 크기로 넣는다. 그림이 없으면 단색을 유지한다.</summary>
    public static void ApplyBorder(Image image, string spriteName)
    {
        Sprite sprite = Assets.GetSprite(spriteName);
        if (sprite == null) return;

        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 0.5f;
        image.color = Color.white;
    }

    /// <summary>어두운 판 위에 글자를 올린다.</summary>
    public static TMP_Text CreateLabel(string objectName, Transform parent, string content, float size, Vector2 position,
        Vector2 area)
    {
        Image back = CreateImage(objectName, parent, Panel, Center, position, area);
        return CreateText("Text", back.transform, content, size, Cream, Vector2.zero, area, TextAlignmentOptions.Center);
    }

    public static Button CreateTextButton(string objectName, Transform parent, string label, float fontSize, Vector2 position,
        Vector2 size)
    {
        Image back = CreateImage(objectName, parent, Color.white, Center, position, size, true);
        CreateText("Text", back.transform, label, fontSize, Cream, Vector2.zero, size, TextAlignmentOptions.Center);
        ApplyBorder(back, "Button");

        var button = AddButton(back, Color.white, Color.white, Color.white, Color.white);
        Sprite hover = Assets.GetSprite("ButtonHover");
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState { highlightedSprite = hover, pressedSprite = hover };
        return button;
    }

    public static Button AddButton(Graphic graphic, Color normal, Color highlighted, Color pressed, Color disabled)
    {
        var button = graphic.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.colors = new ColorBlock
        {
            normalColor = normal,
            highlightedColor = highlighted,
            pressedColor = pressed,
            selectedColor = normal,
            disabledColor = disabled,
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };
        return button;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>부모 위쪽에 붙이고 폭은 부모를 따르게 한다.</summary>
    public static void StretchTop(RectTransform rect, float y, float height, float horizontalInset = 0f)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(-horizontalInset, height);
    }

    public static void Connect(Component target, params (string Field, UnityEngine.Object Value)[] references)
    {
        var serialized = new SerializedObject(target);
        foreach ((string field, UnityEngine.Object value) in references)
            FindProperty(serialized, field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void ConnectArray(Component target, string field, UnityEngine.Object[] values)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty array = FindProperty(serialized, field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void ConnectScene(Component target, string field, string scenePath)
    {
        var serialized = new SerializedObject(target);
        FindProperty(serialized, field + "._sceneAsset").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        FindProperty(serialized, field + "._scenePath").stringValue = scenePath;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetString(Component target, string field, string value)
    {
        var serialized = new SerializedObject(target);
        FindProperty(serialized, field).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetColor(Component target, string field, Color value)
    {
        var serialized = new SerializedObject(target);
        FindProperty(serialized, field).colorValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SerializedProperty FindProperty(SerializedObject serialized, string field) =>
        serialized.FindProperty(field) ??
        throw new InvalidOperationException($"{serialized.targetObject.GetType().Name}에 {field} 필드가 없습니다.");
}
