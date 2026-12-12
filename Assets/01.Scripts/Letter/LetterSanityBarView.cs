using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>정신력 막대와 숫자.</summary>
public class LetterSanityBarView : MonoBehaviour
{
    private const float CHANGE_DURATION = 0.6f;

    [SerializeField] private RectTransform _fill;
    [SerializeField] private RectTransform _preview;
    [SerializeField] private TMP_Text _valueText;
    [SerializeField] private Image _fillImage;
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _tiredColor = Color.white;

    private int _current;
    private int _max = 1;
    private float _shownRatio = 1f;
    private Tween _tween;

    public void SetImmediate(int current, int max)
    {
        _tween?.Kill();
        _max = Mathf.Max(1, max);
        _current = current;
        ShowRatio((float)_current / _max);
        SetPreview(0);
    }

    public void AnimateTo(int current)
    {
        _current = current;
        SetPreview(0);
        _tween?.Kill();
        _tween = DOTween.To(() => _shownRatio, ShowRatio, (float)_current / _max, CHANGE_DURATION)
            .SetEase(Ease.OutCubic).SetLink(gameObject);
    }

    /// <summary>지금 보내면 줄어들 양을 막대 끝에 표시한다.</summary>
    public void SetPreview(int cost)
    {
        int loss = Mathf.Min(cost, _current);

        if (_preview != null)
        {
            _preview.gameObject.SetActive(loss > 0);
            _preview.anchorMin = new Vector2((float)(_current - loss) / _max, 0f);
            _preview.anchorMax = new Vector2((float)_current / _max, 1f);
        }

        if (_valueText != null)
            _valueText.text = loss > 0 ? $"정신력 {_current} <color=#FF8A7A>-{loss}</color>" : $"정신력 {_current}";
    }

    private void ShowRatio(float ratio)
    {
        _shownRatio = ratio;
        _fill.anchorMax = new Vector2(ratio, 1f);
        _fillImage.color = ratio <= 0.5f ? _tiredColor : _normalColor;
    }
}
