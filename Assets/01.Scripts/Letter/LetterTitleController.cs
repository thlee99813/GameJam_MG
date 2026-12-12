using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>타이틀에서 시작과 끝내기를 처리한다.</summary>
public class LetterTitleController : MonoBehaviour
{
    [SerializeField] private LetterAssetSet _assets;
    [SerializeField] private SceneReference _playScene;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _quitButton;

    private void OnEnable()
    {
        _startButton.onClick.AddListener(OnStartClicked);
        _quitButton.onClick.AddListener(OnQuitClicked);
    }

    private void OnDisable()
    {
        _startButton.onClick.RemoveListener(OnStartClicked);
        _quitButton.onClick.RemoveListener(OnQuitClicked);
    }

    private void Start()
    {
        _titleText.text = _assets.GameTitle;
        if (AudioManager.Instance != null && _assets.Bgm != null)
            AudioManager.Instance.PlayBgm(_assets.Bgm);
    }

    private void OnStartClicked() => SceneTransitionManager.Instance.LoadScene(_playScene);
    private void OnQuitClicked() => SceneTransitionManager.Instance.QuitGame();
}
