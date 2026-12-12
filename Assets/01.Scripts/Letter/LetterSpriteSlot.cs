using UnityEngine;
using UnityEngine.UI;

/// <summary>연결표에서 이름으로 그림을 찾아 2배 크기로 넣는다. 그림이 없으면 지정한 단색을 유지한다.</summary>
[RequireComponent(typeof(Image))]
public class LetterSpriteSlot : MonoBehaviour
{
    private const float PIXEL_SCALE = 2f;

    // 자리보다 조금 큰 그림까지 한 단계 작아지지 않게 한다.
    private const float FIT_TOLERANCE = 1.1f;

    [SerializeField] private LetterAssetSet _assets;
    [SerializeField] private string _spriteName;

    private void Awake()
    {
        Sprite sprite = _assets != null ? _assets.GetSprite(_spriteName) : null;
        if (sprite != null) Apply(GetComponent<Image>(), sprite);
    }

    public static void Apply(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.color = Color.white;
        image.rectTransform.sizeDelta = sprite.rect.size * PIXEL_SCALE;
    }

    /// <summary>칸 수와 비율이 달라도 자리(area)에 맞는 가장 큰 정수 배율을 쓴다. 그림은 늘어나거나 흐려지지 않는다.</summary>
    public static void ApplyFit(Image image, Sprite sprite, Vector2 area)
    {
        Vector2 cells = sprite.rect.size;
        float scale = Mathf.Min(area.x / cells.x, area.y / cells.y) * FIT_TOLERANCE;
        image.sprite = sprite;
        image.color = Color.white;
        image.rectTransform.sizeDelta = cells * Mathf.Max(1f, Mathf.Floor(scale));
    }
}
