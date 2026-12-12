using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>글 한 장을 서서히 띄우고 감춘다. 주차 알림, 보낸 결과, 결말이 함께 쓴다.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class LetterStoryPanelView : MonoBehaviour
{
    private const float NO_PORTRAIT_OFFSET_Y = 130f;

    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _bodyText;
    [SerializeField] private Image _portrait;
    [SerializeField] private RectTransform _textRoot;
    [SerializeField] private GameObject _continueHint;
    [SerializeField] private GameObject _buttons;
    [SerializeField, Min(0f)] private float _fadeDuration = 0.3f;

    private CanvasGroup _group;
    private Vector2 _portraitArea;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        _group.alpha = 0f;
        if (_portrait != null) _portraitArea = _portrait.rectTransform.sizeDelta;
        SetInputEnabled(false);
    }

    public IEnumerator Show(string title, string body, bool showContinueHint = true, bool showButtons = false,
        Sprite portrait = null)
    {
        if (_titleText != null) _titleText.text = title;
        if (_bodyText != null) _bodyText.text = body;
        if (_portrait != null)
        {
            _portrait.gameObject.SetActive(portrait != null);
            if (portrait != null) LetterSpriteSlot.ApplyFit(_portrait, portrait, _portraitArea);

            // 얼굴이 없는 장은 글을 가운데로 올린다.
            _textRoot.anchoredPosition = new Vector2(0f, portrait != null ? 0f : NO_PORTRAIT_OFFSET_Y);
        }

        if (_continueHint != null) _continueHint.SetActive(showContinueHint);
        if (_buttons != null) _buttons.SetActive(showButtons);

        SetInputEnabled(true);
        yield return Fade(1f);
    }

    public IEnumerator Hide()
    {
        SetInputEnabled(false);
        yield return Fade(0f);
    }

    private IEnumerator Fade(float alpha)
    {
        _group.DOKill();
        yield return _group.DOFade(alpha, _fadeDuration).SetLink(gameObject).WaitForCompletion();
    }

    private void SetInputEnabled(bool isEnabled)
    {
        _group.interactable = isEnabled;
        _group.blocksRaycasts = isEnabled;
    }
}
