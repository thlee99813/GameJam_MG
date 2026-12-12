using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>한 판의 화면 흐름을 이끈다. 계산은 PostSession, 표시는 각 View가 맡는다.</summary>
public class LetterPlayController : MonoBehaviour
{
    private const float ADVANCE_GUARD_SECONDS = 0.15f;
    private const string FIRST_GUIDE = "단어를 누르면 가려진다. 다시 누르면 되돌린다.\n도장을 누르면 보낸다.";
    private const string OUTGOING_GUIDE = "‘무엇을’을 가리면 다음 주 답장이 달라져요.";

    [SerializeField] private LetterAssetSet _assets;
    [SerializeField] private SceneReference _titleScene;

    [Header("Views")]
    [SerializeField] private LetterPaperView _paperView;
    [SerializeField] private LetterCharacterView _heroView;
    [Tooltip("MagicPost.json의 friends와 같은 순서")]
    [SerializeField] private LetterCharacterView[] _friendViews;
    [SerializeField] private LetterStoryPanelView _weekPanel;
    [SerializeField] private LetterStoryPanelView _resultPanel;
    [SerializeField] private LetterStoryPanelView _endingPanel;
    [SerializeField] private TMP_Text _progressText;
    [SerializeField] private GameObject _guide;
    [SerializeField] private TMP_Text _guideText;

    [Header("Buttons")]
    [SerializeField] private Button _stampButton;
    [SerializeField] private Button _sendButton;
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _titleButton;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float _weekHoldSeconds = 1f;

    private PostStory _story;
    private PostSession _session;
    private bool _isStampPressed;
    private bool _isAdvancePressed;

    private void OnEnable()
    {
        _paperView.WordClicked += OnWordClicked;
        _stampButton.onClick.AddListener(OnStampClicked);
        _sendButton.onClick.AddListener(OnStampClicked);
        _retryButton.onClick.AddListener(OnRetryClicked);
        _titleButton.onClick.AddListener(OnTitleClicked);
    }

    private void OnDisable()
    {
        _paperView.WordClicked -= OnWordClicked;
        _stampButton.onClick.RemoveListener(OnStampClicked);
        _sendButton.onClick.RemoveListener(OnStampClicked);
        _retryButton.onClick.RemoveListener(OnRetryClicked);
        _titleButton.onClick.RemoveListener(OnTitleClicked);

        if (GameInputManager.Instance == null) return;
        GameInputManager.Instance.SubmitPressed -= OnAdvancePressed;
        GameInputManager.Instance.PointerClicked -= OnPointerClicked;
    }

    private IEnumerator Start()
    {
        SetLetterInput(false);
        GameInputManager.Instance.SubmitPressed += OnAdvancePressed;
        GameInputManager.Instance.PointerClicked += OnPointerClicked;

        _story = _assets.LoadStory();
        if (_story == null)
        {
            yield return ShowLoadError();
            yield break;
        }

        _session = new PostSession(_story);
        _guide.SetActive(false);
        _heroView.Setup(string.Empty, PostSession.STAFF_MAX);
        for (int i = 0; i < _friendViews.Length; i++)
            _friendViews[i].Setup(_story.friends[i].name, PostSession.FRIEND_MAX);

        PlayBgm(_assets.Bgm);
        yield return WaitForTransition();

        int shownWeek = 0;
        while (_session.Phase != PostPhase.Finished)
        {
            if (_session.Week != shownWeek)
            {
                shownWeek = _session.Week;
                yield return ShowWeek(shownWeek);
            }

            if (_session.Phase == PostPhase.Reading) yield return PlayLetter();
            yield return ShowText(_session.Result);
            _session.Continue();
        }

        yield return ShowEndings();
    }

    /// <summary>다시 해도 같은 오류가 나므로 타이틀로 돌아가는 버튼만 남긴다.</summary>
    private IEnumerator ShowLoadError()
    {
        _retryButton.gameObject.SetActive(false);
        ((RectTransform)_titleButton.transform).anchoredPosition = Vector2.zero;
        yield return _endingPanel.Show("편지 파일을 읽지 못했다", "MagicPost.json을 확인한 뒤 다시 시작해 주세요.", false, true);
    }

    private IEnumerator ShowWeek(int week)
    {
        _progressText.text = $"{week}주차";
        yield return _weekPanel.Show($"{week}주차", string.Empty, showContinueHint: false);
        yield return new WaitForSeconds(_weekHoldSeconds);
        yield return _weekPanel.Hide();
    }

    private IEnumerator PlayLetter()
    {
        PostLetter letter = _session.Letter;
        LetterCharacterView friendView = _friendViews[_session.Owner];

        if (!letter.IsOutgoing) friendView.SetHighlighted(true);
        ShowGuide(letter);
        PlaySfx(_assets.Envelope);
        yield return _paperView.Enter(letter.from, letter.to, _session.Body);

        _isStampPressed = false;
        ShowCost();
        SetLetterInput(true);
        while (!_isStampPressed) yield return null;
        SetLetterInput(false);

        PlaySfx(_assets.Stamp);
        yield return _paperView.Stamp();
        yield return _paperView.Leave();
        friendView.SetHighlighted(false);
        _guide.SetActive(false);

        SendLetter(friendView);
    }

    private void ShowGuide(PostLetter letter)
    {
        _guideText.text = letter.IsOutgoing ? OUTGOING_GUIDE : FIRST_GUIDE;
        _guide.SetActive(letter.IsOutgoing || _session.Number == 1);
    }

    /// <summary>지금 보내면 직원과 받는 동기가 잃을 양을 막대에 보여 준다. 본부와 가족은 잃지 않는다.</summary>
    private void ShowCost()
    {
        _heroView.SetPreview(_session.HiddenCount);
        if (!_session.Letter.IsOutgoing)
            _friendViews[_session.Owner].SetPreview(PostText.WORD_COUNT - _session.HiddenCount);
    }

    private void SendLetter(LetterCharacterView friendView)
    {
        int owner = _session.Owner;
        int staffBefore = _session.Staff;
        int friendBefore = _session.Health(owner);
        _session.Send();

        int staff = _session.Staff;
        int friend = _session.Health(owner);
        _heroView.SetPreview(0);
        friendView.SetPreview(0);
        if (staff < staffBefore) _heroView.ApplyLoss(staff);
        if (friend < friendBefore) friendView.ApplyLoss(friend);

        // 정신력이 남은 동기에게만 편지가 오므로 0이면 이번에 무너진 것이다.
        if (staff == 0 || friend == 0) PlaySfx(_assets.Break);
        else if (staff < staffBefore || friend < friendBefore) PlaySfx(_assets.SanityDown);
    }

    private IEnumerator ShowText(string text)
    {
        yield return _resultPanel.Show(string.Empty, text);
        yield return WaitForAdvance();
        yield return _resultPanel.Hide();
    }

    /// <summary>동기별 결말을 한 장씩 보여 준다. 직원이 쓰러졌으면 그 글이 먼저 나온다.</summary>
    private IEnumerator ShowEndings()
    {
        if (_session.Staff == 0)
        {
            StopBgm();
            PlaySfx(_assets.GameOver);
            yield return _endingPanel.Show("마지막 소인", _story.gameOver);
            yield return WaitForAdvance();
        }

        for (int i = 0; i < _friendViews.Length; i++)
        {
            bool isLast = i == _friendViews.Length - 1;
            PlaySfx(_assets.Envelope);
            yield return _endingPanel.Show(_story.friends[i].name, _session.Ending(i), !isLast, isLast,
                _friendViews[i].GetPortrait(_session.Health(i)));
            if (!isLast) yield return WaitForAdvance();
        }
    }

    private IEnumerator WaitForAdvance()
    {
        yield return new WaitForSeconds(ADVANCE_GUARD_SECONDS);
        _isAdvancePressed = false;
        while (!_isAdvancePressed) yield return null;
    }

    private static IEnumerator WaitForTransition()
    {
        while (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning)
            yield return null;
    }

    private void SetLetterInput(bool isEnabled)
    {
        _paperView.SetInteractable(isEnabled);
        _stampButton.interactable = isEnabled;
        _sendButton.interactable = isEnabled;
    }

    private void OnWordClicked(int index)
    {
        if (!_session.Toggle(index)) return;

        bool isMasked = _session.IsHidden(index);
        _paperView.SetMasked(index, isMasked);
        ShowCost();
        PlaySfx(isMasked ? _assets.Mark : _assets.Unmark);
    }

    private void OnStampClicked() => _isStampPressed = true;
    private void OnAdvancePressed() => _isAdvancePressed = true;
    private void OnPointerClicked(Vector2 position) => _isAdvancePressed = true;
    private void OnRetryClicked() => SceneTransitionManager.Instance.ReloadCurrentScene();
    private void OnTitleClicked() => SceneTransitionManager.Instance.LoadScene(_titleScene);

    private static void PlaySfx(AudioCue cue)
    {
        if (cue != null && AudioManager.Instance != null) AudioManager.Instance.PlaySfx(cue);
    }

    private static void PlayBgm(AudioCue cue)
    {
        if (cue != null && AudioManager.Instance != null) AudioManager.Instance.PlayBgm(cue);
    }

    private static void StopBgm()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgm(0.8f);
    }
}
