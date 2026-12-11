using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 이미지 + 텍스트 컷씬. 이미지가 바뀔 때 두 Image를 교차 페이드하고, 텍스트는 타이핑으로 출력한다.
/// 모든 연출은 실시간 기준이라 게임이 일시정지(timeScale 0)여도 재생된다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class CutscenePlayer : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private CutsceneSequenceData _sequence;

    [Header("UI")]
    [SerializeField] private Image _currentImage;
    [SerializeField] private CanvasGroup _currentImageCanvasGroup;
    [SerializeField] private Image _nextImage;
    [SerializeField] private CanvasGroup _nextImageCanvasGroup;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _dialogueText;

    [Header("Timing")]
    [SerializeField] private bool _useTypewriter = true;
    [SerializeField] private bool _useTypingSound = true;
    [SerializeField, Min(0f)] private float _characterInterval = 0.04f;
    [SerializeField, Min(0f)] private float _imageFadeDuration = 0.55f;
    [SerializeField, Min(0f)] private float _cutsceneFadeOutDuration = 0.5f;

    [Header("Behaviour")]
    [SerializeField] private bool _advanceOnClick = true;
    [Tooltip("컷씬 동안 게임 시간을 멈춘다 (TimePauseReason.Cutscene)")]
    [SerializeField] private bool _pauseGameWhilePlaying = true;

    private CanvasGroup _rootCanvasGroup;
    private Action _onFinished;
    private Coroutine _typingCoroutine;
    private Sequence _imageTween;
    private GameInputManager _subscribedInput;
    private Sprite _currentSprite;
    private int _entryIndex;
    private int _playStartedFrame = -1;
    private bool _isTyping;
    private bool _canSubmit;

    public bool IsPlaying { get; private set; }
    public event Action Finished;

    private void Awake()
    {
        _rootCanvasGroup = GetComponent<CanvasGroup>();
        _rootCanvasGroup.alpha = 0f;
        _rootCanvasGroup.blocksRaycasts = false;
    }

    private void OnEnable() => SubscribeInput();
    private void Start() => SubscribeInput();

    private void OnDisable()
    {
        UnsubscribeInput();
        if (IsPlaying) SetGamePaused(false);
    }

    private void OnDestroy()
    {
        _imageTween?.Kill();
        _rootCanvasGroup.DOKill();
    }

    /// <summary>인스펙터에 지정한 시퀀스를 재생한다.</summary>
    public void Play(Action onFinished = null) => Play(_sequence, onFinished);

    public void Play(CutsceneSequenceData sequence, Action onFinished = null)
    {
        if (sequence == null || sequence.Entries == null || sequence.Entries.Length == 0)
        {
            Debug.LogWarning($"[CutscenePlayer] 재생할 장면이 없습니다: {(sequence != null ? sequence.name : "null")}", this);
            onFinished?.Invoke();
            return;
        }

        _sequence = sequence;
        _onFinished = onFinished;
        _entryIndex = 0;
        _playStartedFrame = Time.frameCount;
        IsPlaying = true;
        _canSubmit = false;
        _currentSprite = null;

        _currentImage.sprite = null;
        _nextImage.sprite = null;
        _currentImageCanvasGroup.alpha = 0f;
        _nextImageCanvasGroup.alpha = 0f;

        _rootCanvasGroup.DOKill();
        _rootCanvasGroup.alpha = 1f;
        _rootCanvasGroup.blocksRaycasts = true;

        SetGamePaused(true);
        ShowEntry();
    }

    /// <summary>타이핑 중이면 완성, 아니면 다음 장면.</summary>
    public void Submit()
    {
        if (!IsPlaying || !_canSubmit || Time.frameCount == _playStartedFrame) return;
        if (GameTimeManager.Instance != null && GameTimeManager.Instance.HasReason(TimePauseReason.SystemPause)) return;

        if (_isTyping)
        {
            CompleteTyping();
            return;
        }

        NextEntry();
    }

    /// <summary>남은 장면을 건너뛰고 끝낸다.</summary>
    public void Skip()
    {
        if (!IsPlaying) return;

        _imageTween?.Kill();
        CompleteTyping();
        EndCutscene();
    }

    private void OnPointerClicked(Vector2 _)
    {
        if (_advanceOnClick) Submit();
    }

    private void ShowEntry()
    {
        CutsceneEntryData entry = _sequence.Entries[_entryIndex];

        _canSubmit = false;
        _dialogueText.text = string.Empty;
        if (_titleText != null) _titleText.text = entry.Title;

        if (!entry.ChangeImage || entry.CutsceneSprite == _currentSprite)
        {
            StartTyping(entry.Text);
            return;
        }

        _currentSprite = entry.CutsceneSprite;

        if (_currentImage.sprite == null || _imageFadeDuration <= 0f)
        {
            _currentImage.sprite = entry.CutsceneSprite;
            _currentImageCanvasGroup.alpha = entry.CutsceneSprite != null ? 1f : 0f;
            _nextImageCanvasGroup.alpha = 0f;
            StartTyping(entry.Text);
            return;
        }

        _nextImage.sprite = entry.CutsceneSprite;
        _nextImageCanvasGroup.alpha = 0f;

        _imageTween?.Kill();
        _imageTween = DOTween.Sequence()
            .SetUpdate(true)
            .Join(_currentImageCanvasGroup.DOFade(0f, _imageFadeDuration))
            .Join(_nextImageCanvasGroup.DOFade(entry.CutsceneSprite != null ? 1f : 0f, _imageFadeDuration))
            .AppendCallback(SwapImages)
            .OnComplete(() => StartTyping(entry.Text));
    }

    private void SwapImages()
    {
        (_currentImage, _nextImage) = (_nextImage, _currentImage);
        (_currentImageCanvasGroup, _nextImageCanvasGroup) = (_nextImageCanvasGroup, _currentImageCanvasGroup);

        _currentImageCanvasGroup.alpha = _currentImage.sprite != null ? 1f : 0f;
        _nextImageCanvasGroup.alpha = 0f;
    }

    private void StartTyping(string text)
    {
        _dialogueText.text = TextUtil.ApplyKoreanParticles(text);
        _canSubmit = true;

        if (!_useTypewriter)
        {
            _dialogueText.maxVisibleCharacters = int.MaxValue;
            _isTyping = false;
            return;
        }

        _dialogueText.maxVisibleCharacters = 0;
        _typingCoroutine = StartCoroutine(TypeText());
    }

    private IEnumerator TypeText()
    {
        _isTyping = true;

        _dialogueText.ForceMeshUpdate();
        int visibleCount = _dialogueText.textInfo.characterCount;

        for (int i = 0; i <= visibleCount; i++)
        {
            _dialogueText.maxVisibleCharacters = i;
            if (_useTypingSound) DialogueTypingSoundUtility.TryPlay(_dialogueText, i);

            float elapsed = 0f;
            while (elapsed < _characterInterval)
            {
                elapsed += GameTimeManager.Instance != null
                    ? GameTimeManager.Instance.GameplayUnscaledDeltaTime
                    : Time.unscaledDeltaTime;
                yield return null;
            }
        }

        _typingCoroutine = null;
        _isTyping = false;
    }

    private void CompleteTyping()
    {
        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);

        _typingCoroutine = null;
        _dialogueText.maxVisibleCharacters = int.MaxValue;
        _isTyping = false;
    }

    private void NextEntry()
    {
        _entryIndex++;

        if (_entryIndex >= _sequence.Entries.Length)
        {
            EndCutscene();
            return;
        }

        ShowEntry();
    }

    private void EndCutscene()
    {
        IsPlaying = false;
        _canSubmit = false;

        _rootCanvasGroup.DOFade(0f, _cutsceneFadeOutDuration)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _rootCanvasGroup.blocksRaycasts = false;
                SetGamePaused(false);

                Action finished = _onFinished;
                _onFinished = null;
                finished?.Invoke();
                Finished?.Invoke();
            });
    }

    private void SetGamePaused(bool paused)
    {
        if (!_pauseGameWhilePlaying || GameTimeManager.Instance == null) return;

        if (paused) GameTimeManager.Instance.Pause(TimePauseReason.Cutscene);
        else GameTimeManager.Instance.Resume(TimePauseReason.Cutscene);
    }

    private void SubscribeInput()
    {
        if (_subscribedInput != null || GameInputManager.Instance == null) return;

        _subscribedInput = GameInputManager.Instance;
        _subscribedInput.SubmitPressed += Submit;
        _subscribedInput.PointerClicked += OnPointerClicked;
    }

    private void UnsubscribeInput()
    {
        if (_subscribedInput == null) return;

        _subscribedInput.SubmitPressed -= Submit;
        _subscribedInput.PointerClicked -= OnPointerClicked;
        _subscribedInput = null;
    }
}
