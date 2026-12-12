using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>한 판의 화면 흐름을 이끈다. 계산은 PostSession, 표시는 각 View가 맡는다.</summary>
public class LetterPlayController : MonoBehaviour
{
    private const float ADVANCE_GUARD_SECONDS = 0.15f;

    [SerializeField] private LetterAssetSet _assets;
    [SerializeField] private SceneReference _titleScene;

    [Header("Views")]
    [SerializeField] private LetterPaperView _paperView;
    [SerializeField] private LetterCharacterView _heroView;
    [Tooltip("MagicPost.json의 friends와 같은 순서")]
    [SerializeField] private LetterCharacterView[] _friendViews;
    [SerializeField] private LetterEntranceView _entrance;
    [SerializeField] private LetterStoryPanelView _weekPanel;
    [SerializeField] private LetterStoryPanelView _resultPanel;
    [SerializeField] private LetterStoryPanelView _endingPanel;
    [SerializeField] private TMP_Text _progressText;
    [SerializeField] private GameObject _guide;

    [Header("Buttons")]
    [SerializeField] private Button _stampButton;
    [SerializeField] private Button _sendButton;
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _titleButton;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float _weekHoldSeconds = 1f;

    [Header("Test")]
    [Tooltip("같은 값과 같은 선택이면 같은 결과가 나온다. 0이면 매번 다르다.")]
    [SerializeField] private int _seed;

    /// <summary>로비가 켜 두면 다음 판을 주인공의 등장으로 시작한다. 한 번 쓰면 꺼진다.</summary>
    public static bool ShouldPlayEntrance { private get; set; }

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
        bool hasEntrance = ShouldPlayEntrance;
        ShouldPlayEntrance = false;
        SetLetterInput(false);
        GameInputManager.Instance.SubmitPressed += OnAdvancePressed;
        GameInputManager.Instance.PointerClicked += OnPointerClicked;

        _story = _assets.LoadStory();
        PostBalance balance = _story != null ? _assets.LoadBalance(_story) : null;
        if (balance == null)
        {
            yield return ShowLoadError();
            yield break;
        }

        _session = new PostSession(_story, balance, _seed != 0 ? _seed : null);
        _guide.SetActive(false);
        _heroView.Setup(string.Empty, _session.StaffMax);
        for (int i = 0; i < _friendViews.Length; i++)
            _friendViews[i].Setup(_story.friends[i].name, _session.FriendMax);

        PlayBgm(_assets.Bgm);
        if (hasEntrance) _entrance.Prepare();
        yield return WaitForTransition();
        if (hasEntrance)
        {
            _isAdvancePressed = false;
            yield return _entrance.Play(() => _isAdvancePressed);
        }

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
        yield return _endingPanel.Show("편지 파일을 읽지 못했다", "MagicPost.json과 MagicPostBalance.json을 확인한 뒤\n다시 시작해 주세요.", false, true);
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
        _guide.SetActive(_session.Number == 1);
        PlaySfx(_assets.Envelope);
        yield return _paperView.Enter(letter.from, letter.to, _session.Body);

        _isStampPressed = false;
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

    private void SendLetter(LetterCharacterView friendView)
    {
        int staffBefore = _session.Staff;
        _session.Send();

        int staff = _session.Staff;
        int friend = _session.Health(_session.Owner);
        _heroView.SetPreview(0);
        if (staff < staffBefore) _heroView.ApplyLoss(staff);
        friendView.ShowSanity(friend);

        // 동기가 다친 것은 소리로도 알리지 않는다. 0이 되면 이야기가 끊기므로 그때만 알린다.
        if (staff == 0 || friend == 0) PlaySfx(_assets.Break);
        else if (staff < staffBefore) PlaySfx(_assets.SanityDown);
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
        _heroView.SetPreview(_session.Cost);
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
        // 로비에서 이어진 배경음은 처음으로 되돌리지 않는다.
        if (cue != null && AudioManager.Instance != null && !AudioManager.Instance.IsBgmPlaying(cue))
            AudioManager.Instance.PlayBgm(cue);
    }

    private static void StopBgm()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgm(0.8f);
    }
}
