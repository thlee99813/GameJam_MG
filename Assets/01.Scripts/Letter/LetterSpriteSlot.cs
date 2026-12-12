using UnityEngine;
using UnityEngine.UI;

/// <summary>연결표에서 이름으로 그림을 찾아 2배 크기로 넣는다. 그림이 없으면 지정한 단색을 유지한다.</summary>
[RequireComponent(typeof(Image))]
public class LetterSpriteSlot : MonoBehaviour
{
    private const float PIXEL_SCALE = 2f;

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
}
