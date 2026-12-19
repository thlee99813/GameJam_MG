using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>편지지에 글을 펼치고, 들어오고 보내지는 움직임을 보여 준다.</summary>
public class LetterPaperView : MonoBehaviour
{
    private const float HIDDEN_OFFSET_Y = -1100f;
    private const float SENT_OFFSET_X = 2200f;

    // PostText.words의 순서와 같다.
    private static readonly string[] _roles = { "언제", "어디서", "누가", "왜", "어떻게", "무엇을" };

    [Header("Text")]
    [SerializeField] private TMP_Text _fromText;
    [SerializeField] private TMP_Text _toText;

    [Header("Words")]
    [SerializeField] private RectTransform _wordRoot;
    [SerializeField] private LetterWordView _wordPrefab;
    [SerializeField, Min(0f)] private float _lineHeight = 100f;
    [SerializeField, Min(0f)] private float _wordSpacing = 8f;
    [SerializeField, Min(0f)] private float _wordPadding = 8f;

    [Header("Motion")]
    [SerializeField] private CanvasGroup _paperGroup;
    [SerializeField] private RectTransform _paper;
    [SerializeField] private RectTransform _stampMark;
    [SerializeField] private RectTransform _envelope;
    [SerializeField, Min(0f)] private float _enterDuration = 0.55f;
    [SerializeField, Min(0f)] private float _stampDuration = 0.18f;
    [SerializeField, Min(0f)] private float _foldDuration = 0.35f;
    [SerializeField, Min(0f)] private float _leaveDuration = 0.45f;

    private readonly List<LetterWordView> _words = new();
    private Vector2 _paperPosition;
    private Vector2 _envelopePosition;

    public event Action<int> WordClicked;
    public IReadOnlyList<LetterWordView> Words => _words;

    private void Awake()
    {
        _paperPosition = _paper.anchoredPosition;
        _envelopePosition = _envelope.anchoredPosition;
        Hide();
    }

    public void SetInteractable(bool isInteractable) => _paperGroup.interactable = isInteractable;
    public void SetMasked(int index, bool isMasked) => _words[index].SetMasked(isMasked);

    public IEnumerator Enter(string from, string to, PostText body)
    {
        ClearWords();
        Write(from, to, body, () => Instantiate(_wordPrefab, _wordRoot));
        _stampMark.gameObject.SetActive(false);
        _envelope.gameObject.SetActive(false);
        _paper.localScale = Vector3.one;
        _paper.anchoredPosition = _paperPosition + new Vector2(0f, HIDDEN_OFFSET_Y);
        _paper.gameObject.SetActive(true);

        yield return _paper.DOAnchorPos(_paperPosition, _enterDuration).SetEase(Ease.OutCubic)
            .SetLink(gameObject).WaitForCompletion();
    }

    public IEnumerator Stamp()
    {
        _stampMark.gameObject.SetActive(true);
        _stampMark.localScale = Vector3.one * 1.8f;
        yield return _stampMark.DOScale(1f, _stampDuration).SetEase(Ease.InCubic)
            .SetLink(gameObject).WaitForCompletion();
    }

    /// <summary>편지가 봉투 크기로 접힌 뒤 봉투가 오른쪽으로 나간다.</summary>
    public IEnumerator Leave()
    {
        yield return _paper.DOScale(0.25f, _foldDuration).SetEase(Ease.InCubic)
            .SetLink(gameObject).WaitForCompletion();

        _paper.gameObject.SetActive(false);
        _envelope.anchoredPosition = _envelopePosition;
        _envelope.gameObject.SetActive(true);

        yield return _envelope.DOAnchorPosX(_envelopePosition.x + SENT_OFFSET_X, _leaveDuration).SetEase(Ease.InCubic)
            .SetDelay(0.2f).SetLink(gameObject).WaitForCompletion();
        _envelope.gameObject.SetActive(false);
    }

    private void Hide()
    {
        _paper.gameObject.SetActive(false);
        _envelope.gameObject.SetActive(false);
    }

    /// <summary>앞 편지의 어구와 씬에 놓아 둔 예시 어구를 함께 지운다.</summary>
    private void ClearWords()
    {
        foreach (LetterWordView word in _words) word.Clicked -= OnWordClicked;
        foreach (Transform word in _wordRoot) Destroy(word.gameObject);
    }

    /// <summary>편지 글을 쓰고 어구를 줄에 맞춰 놓는다. 씬에서 보이는 예시 편지도 이 메서드로 채운다.</summary>
    public void Write(string from, string to, PostText body, Func<LetterWordView> createWord)
    {
        _fromText.text = $"보낸 사람  {from}";
        _toText.text = $"받는 사람  {to}";
        _words.Clear();

        float lineWidth = _wordRoot.rect.width;
        float x = 0f;
        float y = 0f;

        // 마지막 칸은 가릴 수 없는 서술어다.
        for (int i = 0; i <= body.words.Length; i++)
        {
            bool isVerb = i == body.words.Length;
            LetterWordView word = createWord();
            float width = Mathf.Min(isVerb
                ? word.Setup(i, body.verb, string.Empty, true, _wordPadding)
                : word.Setup(i, body.words[i], _roles[i], false, _wordPadding), lineWidth);

            if (x > 0f && x + width > lineWidth)
            {
                x = 0f;
                y -= _lineHeight;
            }

            word.RectTransform.anchoredPosition = new Vector2(x, y);
            word.RectTransform.sizeDelta = new Vector2(width, _lineHeight);
            word.Clicked += OnWordClicked;
            _words.Add(word);
            x += width + _wordSpacing;
        }

        // 줄 수가 달라도 편지지 가운데에 오게 높이를 맞춘다.
        _wordRoot.sizeDelta = new Vector2(_wordRoot.sizeDelta.x, _lineHeight - y);
    }

    private void OnWordClicked(int index) => WordClicked?.Invoke(index);
}
