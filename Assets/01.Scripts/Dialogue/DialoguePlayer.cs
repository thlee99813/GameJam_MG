using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 대화창 UI. Play(sequence)로 시작하고, Submit(Enter 등)·클릭으로 타이핑 완료 → 다음 대사로 넘긴다.
/// GameInputManager·GameTimeManager·AudioManager가 씬에 있으면 자동으로 연동하고, 없어도 동작한다.
/// </summary>
public class DialoguePlayer : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject _root;
    [SerializeField] private Image _leftSpeakerImage;
    [SerializeField] private Image _rightSpeakerImage;
    [SerializeField] private GameObject _speakerNameRoot;
    [SerializeField] private TMP_Text _speakerText;
    [SerializeField] private TMP_Text _dialogueText;
    [SerializeField] private GameObject _continueIndicator;

    [Header("Typing")]
    [SerializeField, Min(0f)] private float _characterInterval = 0.04f;
    [SerializeField] private bool _useTypingSound = true;
    [SerializeField] private bool _applyKoreanParticles = true;

    [Header("Advance")]
    [SerializeField] private bool _advanceOnClick = true;
    [SerializeField, Min(0f)] private float _autoAdvanceDelay = 1.2f;

    [Header("Time")]
    [Tooltip("대화 중 게임 시간을 멈춘다 (TimePauseReason.Dialogue)")]
    [SerializeField] private bool _pauseGameWhilePlaying;

    private DialogueSequenceData _sequence;
    private DialogueAdvanceMode _advanceMode;
    private Action _onCompleted;
    private Coroutine _typingRoutine;
    private int _entryIndex;
    private int _playStartedFrame = -1;
    private float _autoAdvanceElapsed;

    public bool IsPlaying { get; private set; }
    public bool IsTyping { get; private set; }
    public int CurrentEntryIndex => _entryIndex;
    public DialogueSequenceData CurrentSequence => _sequence;

    public event Action<int> EntryShown;
    public event Action Completed;

    private void Awake()
    {
        if (_root != null) _root.SetActive(false);
    }

    private void OnEnable() => SubscribeInput();

    // 같은 씬에서 GameInputManager의 Awake가 늦게 실행된 경우를 위해 한 번 더 시도한다.
    private void Start() => SubscribeInput();

    private void OnDisable()
    {
        UnsubscribeInput();
        if (IsPlaying) SetGamePaused(false);
    }

    private GameInputManager _subscribedInput;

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

    private void Update()
    {
        if (!IsPlaying || IsTyping || _advanceMode != DialogueAdvanceMode.Auto)
        {
            _autoAdvanceElapsed = 0f;
            return;
        }

        _autoAdvanceElapsed += GetDeltaTime();
        if (_autoAdvanceElapsed >= _autoAdvanceDelay) Advance();
    }

    public void Play(DialogueSequenceData sequence, Action onCompleted = null)
    {
        Play(sequence, DialogueAdvanceMode.Manual, onCompleted);
    }

    public void Play(DialogueSequenceData sequence, DialogueAdvanceMode advanceMode, Action onCompleted = null)
    {
        if (sequence == null || sequence.Entries == null || sequence.Entries.Length == 0)
        {
            Debug.LogWarning($"[DialoguePlayer] 재생할 대사가 없습니다: {(sequence != null ? sequence.name : "null")}", this);
            onCompleted?.Invoke();
            return;
        }

        _sequence = sequence;
        _advanceMode = advanceMode;
        _onCompleted = onCompleted;
        _entryIndex = 0;
        _playStartedFrame = Time.frameCount; // 대화를 연 입력이 첫 대사를 바로 넘기지 않도록
        IsPlaying = true;

        SetGamePaused(true);
        if (_root != null) _root.SetActive(true);
        ShowCurrentEntry();
    }

    /// <summary>타이핑 중이면 완성, 아니면 다음 대사. 버튼 OnClick에 연결해도 된다.</summary>
    public void Submit()
    {
        if (!IsPlaying || Time.frameCount == _playStartedFrame) return;
        if (GameTimeManager.Instance != null && GameTimeManager.Instance.HasReason(TimePauseReason.SystemPause)) return;

        if (IsTyping)
        {
            CompleteTyping();
            return;
        }

        if (_advanceMode != DialogueAdvanceMode.External)
            Advance();
    }

    public void Advance()
    {
        if (!IsPlaying) return;
        if (IsTyping) CompleteTyping();

        _entryIndex++;

        if (_entryIndex >= _sequence.Entries.Length)
        {
            CompleteSequence();
            return;
        }

        ShowCurrentEntry();
    }

    public void JumpToEntry(int entryIndex)
    {
        if (!IsPlaying) return;
        if (IsTyping) CompleteTyping();

        _entryIndex = Mathf.Clamp(entryIndex, 0, _sequence.Entries.Length - 1);
        ShowCurrentEntry();
    }

    /// <summary>남은 대사를 건너뛰고 끝낸다.</summary>
    public void Skip()
    {
        if (!IsPlaying) return;
        if (IsTyping) CompleteTyping();
        CompleteSequence();
    }

    public void SetAdvanceMode(DialogueAdvanceMode advanceMode)
    {
        _advanceMode = advanceMode;
        RefreshContinueIndicator();
    }

    public void CompleteTyping()
    {
        if (!IsTyping) return;

        if (_typingRoutine != null) StopCoroutine(_typingRoutine);
        _typingRoutine = null;
        IsTyping = false;
        _dialogueText.maxVisibleCharacters = int.MaxValue;
        RefreshContinueIndicator();
    }

    private void OnPointerClicked(Vector2 _)
    {
        if (_advanceOnClick) Submit();
    }

    private void ShowCurrentEntry()
    {
        _autoAdvanceElapsed = 0f;
        DialogueEntryData entry = _sequence.Entries[_entryIndex];

        if (_continueIndicator != null) _continueIndicator.SetActive(false);
        SetPortrait(entry);

        bool hasSpeaker = !string.IsNullOrEmpty(entry.SpeakerName);
        if (_speakerNameRoot != null) _speakerNameRoot.SetActive(hasSpeaker);
        if (_speakerText != null) _speakerText.text = entry.SpeakerName;

        string text = _applyKoreanParticles ? TextUtil.ApplyKoreanParticles(entry.Text) : entry.Text;
        _dialogueText.text = text;
        _dialogueText.maxVisibleCharacters = 0;

        if (_typingRoutine != null) StopCoroutine(_typingRoutine);
        _typingRoutine = StartCoroutine(TypeText());

        EntryShown?.Invoke(_entryIndex);
    }

    private void SetPortrait(DialogueEntryData entry)
    {
        bool hasPortrait = entry.CharacterSprite != null;
        bool showRight = hasPortrait && entry.PortraitSide == DialoguePortraitSide.Right;

        if (_leftSpeakerImage != null) _leftSpeakerImage.gameObject.SetActive(hasPortrait && !showRight);
        if (_rightSpeakerImage != null) _rightSpeakerImage.gameObject.SetActive(showRight);

        if (!hasPortrait) return;

        Image targetImage = showRight ? _rightSpeakerImage : _leftSpeakerImage;
        if (targetImage != null) targetImage.sprite = entry.CharacterSprite;
    }

    private IEnumerator TypeText()
    {
        IsTyping = true;

        _dialogueText.ForceMeshUpdate();
        int visibleCount = _dialogueText.textInfo.characterCount;

        for (int i = 0; i <= visibleCount; i++)
        {
            _dialogueText.maxVisibleCharacters = i;

            if (_useTypingSound)
                DialogueTypingSoundUtility.TryPlay(_dialogueText, i);

            float elapsed = 0f;
            while (elapsed < _characterInterval)
            {
                elapsed += GetDeltaTime();
                yield return null;
            }
        }

        _dialogueText.maxVisibleCharacters = int.MaxValue;
        _typingRoutine = null;
        IsTyping = false;
        RefreshContinueIndicator();
    }

    private void CompleteSequence()
    {
        IsPlaying = false;
        SetGamePaused(false);

        if (_continueIndicator != null) _continueIndicator.SetActive(false);
        if (_root != null) _root.SetActive(false);

        Action completed = _onCompleted;
        _onCompleted = null;
        completed?.Invoke();
        Completed?.Invoke();
    }

    private void RefreshContinueIndicator()
    {
        if (_continueIndicator == null) return;
        _continueIndicator.SetActive(IsPlaying && !IsTyping && _advanceMode != DialogueAdvanceMode.External);
    }

    private void SetGamePaused(bool paused)
    {
        if (!_pauseGameWhilePlaying || GameTimeManager.Instance == null) return;

        if (paused) GameTimeManager.Instance.Pause(TimePauseReason.Dialogue);
        else GameTimeManager.Instance.Resume(TimePauseReason.Dialogue);
    }

    // timeScale과 무관하게 흐르되, ESC 일시정지 중에는 멈춘다.
    private static float GetDeltaTime()
    {
        return GameTimeManager.Instance != null
            ? GameTimeManager.Instance.GameplayUnscaledDeltaTime
            : Time.unscaledDeltaTime;
    }
}
