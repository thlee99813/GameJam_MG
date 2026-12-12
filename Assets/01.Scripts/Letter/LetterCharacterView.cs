using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>주인공이나 동기 한 명을 보여 준다. 동기는 막대가 없어 얼굴로만 상태를 알린다.</summary>
public class LetterCharacterView : MonoBehaviour
{
    private const float SHAKE_DURATION = 0.45f;
    private const float SHAKE_STRENGTH = 14f;
    private const float HIGHLIGHT_ALPHA = 0.85f;
    private const float HIGHLIGHT_DURATION = 0.25f;

    [SerializeField] private LetterAssetSet _assets;
    [SerializeField] private string _characterId;
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private LetterSanityBarView _bar;
    [SerializeField] private Image _highlight;

    private int _maxSanity;
    private Color _fallbackColor;
    private Vector2 _portraitPosition;

    private void Awake()
    {
        _fallbackColor = _portrait.color;
        _portraitPosition = _portrait.rectTransform.anchoredPosition;
    }

    public void Setup(string displayName, int sanity)
    {
        _maxSanity = sanity;
        if (_nameText != null) _nameText.text = displayName;
        if (_bar != null) _bar.SetImmediate(sanity, sanity);
        ShowMood(LetterMood.Normal);
    }

    public void SetPreview(int cost) => _bar.SetPreview(cost);

    public Sprite GetPortrait(int sanity) =>
        _assets.GetPortrait(_characterId, LetterAssetSet.GetMood(sanity, _maxSanity));

    /// <summary>편지를 받는 동안 액자 둘레를 밝힌다.</summary>
    public void SetHighlighted(bool isHighlighted)
    {
        _highlight.DOKill();
        _highlight.DOFade(isHighlighted ? HIGHLIGHT_ALPHA : 0f, HIGHLIGHT_DURATION).SetLink(gameObject);
    }

    /// <summary>얼마나 다쳤는지 드러내지 않고 얼굴만 맞춘다.</summary>
    public void ShowSanity(int sanity) => ShowMood(LetterAssetSet.GetMood(sanity, _maxSanity));

    public void ApplyLoss(int sanity)
    {
        _bar.AnimateTo(sanity);
        ShowSanity(sanity);

        RectTransform portrait = _portrait.rectTransform;
        portrait.DOKill();
        portrait.anchoredPosition = _portraitPosition;
        portrait.DOShakeAnchorPos(SHAKE_DURATION, new Vector2(SHAKE_STRENGTH, 0f), 18, 0f)
            .OnComplete(() => portrait.anchoredPosition = _portraitPosition)
            .SetLink(gameObject);
    }

    private void ShowMood(LetterMood mood)
    {
        Sprite sprite = _assets.GetPortrait(_characterId, mood);
        if (sprite != null)
        {
            LetterSpriteSlot.Apply(_portrait, sprite);
            return;
        }

        _portrait.color = mood switch
        {
            LetterMood.Tired => Color.Lerp(_fallbackColor, Color.black, 0.35f),
            LetterMood.Broken => Color.Lerp(_fallbackColor, Color.black, 0.75f),
            _ => _fallbackColor
        };
    }
}
