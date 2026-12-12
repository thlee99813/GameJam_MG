using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비의 시작과 끝내기를 처리한다. 시작하면 플레이 화면 크기까지 물러난 뒤 그대로 넘긴다.</summary>
public class LetterTitleController : MonoBehaviour
{
    // 시작 버튼을 두 번 눌러도 바로 건너뛰지 않게 한다.
    private const float SKIP_GUARD_SECONDS = 0.3f;

    [SerializeField] private LetterAssetSet _assets;
    [SerializeField] private SceneReference _playScene;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _quitButton;

    [Header("Lobby")]
    [Tooltip("씬에 놓인 위치와 크기가 로비의 확대 상태다. 시작하면 위치 0, 크기 1로 돌아간다.")]
    [SerializeField] private RectTransform _background;
    [SerializeField] private CanvasGroup _menu;
    [SerializeField, Min(0f)] private float _menuFadeDuration = 0.25f;
    [SerializeField, Min(0f)] private float _zoomDuration = 1.2f;

    private bool _isStarting;
    private bool _isSkipPressed;
    private bool _isZoomFinished;

    private void OnEnable()
    {
        _startButton.onClick.AddListener(OnStartClicked);
        _quitButton.onClick.AddListener(OnQuitClicked);
    }

    private void OnDisable()
    {
        _startButton.onClick.RemoveListener(OnStartClicked);
        _quitButton.onClick.RemoveListener(OnQuitClicked);

        if (GameInputManager.Instance == null) return;
        GameInputManager.Instance.SubmitPressed -= OnSkipPressed;
        GameInputManager.Instance.PointerClicked -= OnPointerClicked;
    }

    private void Start()
    {
        _titleText.text = _assets.GameTitle;
        if (AudioManager.Instance != null && _assets.Bgm != null)
            AudioManager.Instance.PlayBgm(_assets.Bgm);

        GameInputManager.Instance.SubmitPressed += OnSkipPressed;
        GameInputManager.Instance.PointerClicked += OnPointerClicked;
    }

    private void OnStartClicked()
    {
        if (_isStarting || !SceneTransitionManager.Instance.LoadSceneWithoutFade(_playScene, () => _isZoomFinished)) return;

        _isStarting = true;
        _menu.interactable = false;
        _menu.blocksRaycasts = false;
        StartCoroutine(ZoomOut());
    }

    private IEnumerator ZoomOut()
    {
        Sequence sequence = DOTween.Sequence().SetLink(gameObject);
        sequence.Append(_menu.DOFade(0f, _menuFadeDuration));
        sequence.Insert(0f, _background.DOScale(1f, _zoomDuration).SetEase(Ease.InOutSine));
        sequence.Insert(0f, _background.DOAnchorPos(Vector2.zero, _zoomDuration).SetEase(Ease.InOutSine));

        float startTime = Time.time;
        _isSkipPressed = false;
        while (sequence.IsActive() && !sequence.IsComplete())
        {
            if (Time.time - startTime < SKIP_GUARD_SECONDS) _isSkipPressed = false;
            if (_isSkipPressed) sequence.Complete();
            else yield return null;
        }

        LetterPlayController.ShouldPlayEntrance = !_isSkipPressed;
        _isZoomFinished = true;
    }

    private void OnSkipPressed() => _isSkipPressed = true;
    private void OnPointerClicked(Vector2 position) => _isSkipPressed = true;

    private void OnQuitClicked()
    {
        if (!_isStarting) SceneTransitionManager.Instance.QuitGame();
    }
}
