using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 페이드 아웃 → (BGM/Ambient 페이드) → 비동기 로드 → 페이드 인 순서로 씬을 전환한다.
/// 전환 중 중복 호출은 무시한다. FadeView가 없으면 페이드 없이 전환한다.
/// </summary>
public class SceneTransitionManager : Singleton<SceneTransitionManager>
{
    [Header("Fade")]
    [SerializeField] private SceneTransitionFadeView _fadeView;
    [SerializeField, Min(0f)] private float _fadeOutDuration = 0.5f;
    [SerializeField, Min(0f)] private float _fadeInDuration = 0.5f;
    [SerializeField] private bool _fadeInOnStart = true;

    [Header("Audio")]
    [SerializeField] private bool _fadeOutAudio = true;
    [SerializeField, Min(0f)] private float _audioFadeOutDuration = 0.8f;

    public bool IsTransitioning { get; private set; }

    /// <summary>새 씬이 활성화된 직후, 페이드 인 전에 호출된다.</summary>
    public event Action<Scene> SceneLoaded;

    protected override void Init()
    {
    }

    private IEnumerator Start()
    {
        if (Instance != this || !_fadeInOnStart || _fadeView == null) yield break;
        yield return _fadeView.FadeIn(_fadeInDuration).WaitForCompletion();
    }

    public void LoadScene(SceneReference scene, Action beforeLoad = null) => LoadScene(scene.ScenePath, beforeLoad);

    /// <summary>씬 이름 또는 경로(Assets/.../Main.unity)로 전환한다.</summary>
    public void LoadScene(string sceneNameOrPath, Action beforeLoad = null)
    {
        if (IsTransitioning) return;

        if (string.IsNullOrEmpty(sceneNameOrPath))
        {
            Debug.LogError("[SceneTransitionManager] 씬 이름이 비어 있습니다.");
            return;
        }

        IsTransitioning = true;
        StartCoroutine(TransitionRoutine(sceneNameOrPath, beforeLoad));
    }

    /// <summary>
    /// 화면과 소리를 끊지 않고 전환한다. 미리 로드해 두고 isReady가 참이 되면 바로 바꾼다.
    /// 두 씬의 화면을 똑같이 맞춰 두어야 자연스럽다. 시작하지 못하면 false를 돌려준다.
    /// </summary>
    public bool LoadSceneWithoutFade(SceneReference scene, Func<bool> isReady)
    {
        if (IsTransitioning) return false;

        AsyncOperation operation = SceneManager.LoadSceneAsync(scene.ScenePath);
        if (operation == null)
        {
            Debug.LogError($"[SceneTransitionManager] 씬을 로드할 수 없습니다. 빌드 프로필에 등록됐는지 확인하세요: {scene.ScenePath}");
            return false;
        }

        IsTransitioning = true;
        operation.allowSceneActivation = false;
        StartCoroutine(SeamlessRoutine(operation, isReady));
        return true;
    }

    public void ReloadCurrentScene() => LoadScene(SceneManager.GetActiveScene().path);

    public Tween FadeScreenOut(float duration) => _fadeView != null ? _fadeView.FadeOut(duration) : null;
    public Tween FadeScreenIn(float duration) => _fadeView != null ? _fadeView.FadeIn(duration) : null;

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator TransitionRoutine(string sceneNameOrPath, Action beforeLoad)
    {
        Coroutine bgmFade = null;
        Coroutine ambientFade = null;

        if (_fadeOutAudio && AudioManager.Instance != null)
        {
            bgmFade = StartCoroutine(AudioManager.Instance.StopBgmAndWait(_audioFadeOutDuration));
            ambientFade = StartCoroutine(AudioManager.Instance.StopAmbientAndWait(_audioFadeOutDuration));
        }

        if (_fadeView != null)
            yield return _fadeView.FadeOut(_fadeOutDuration).WaitForCompletion();

        if (bgmFade != null) yield return bgmFade;
        if (ambientFade != null) yield return ambientFade;

        ResetRuntimeState();

        if (!TryInvokeBeforeLoad(beforeLoad))
        {
            if (_fadeView != null) yield return _fadeView.FadeIn(_fadeInDuration).WaitForCompletion();
            IsTransitioning = false;
            yield break;
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneNameOrPath);

        if (operation == null)
        {
            Debug.LogError($"[SceneTransitionManager] 씬을 로드할 수 없습니다. 빌드 프로필에 등록됐는지 확인하세요: {sceneNameOrPath}");
            if (_fadeView != null) yield return _fadeView.FadeIn(_fadeInDuration).WaitForCompletion();
            IsTransitioning = false;
            yield break;
        }

        while (!operation.isDone)
            yield return null;

        yield return null;
        NotifySceneLoaded(SceneManager.GetActiveScene());

        if (_fadeView != null)
            yield return _fadeView.FadeIn(_fadeInDuration).WaitForCompletion();

        IsTransitioning = false;
    }

    private IEnumerator SeamlessRoutine(AsyncOperation operation, Func<bool> isReady)
    {
        while (!isReady()) yield return null;

        ResetRuntimeState();
        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;

        NotifySceneLoaded(SceneManager.GetActiveScene());
        IsTransitioning = false;
    }

    /// <summary>콜백이 예외를 던져도 전환 코루틴이 끊겨 검은 화면에 갇히지 않게 한다.</summary>
    private static bool TryInvokeBeforeLoad(Action beforeLoad)
    {
        try
        {
            beforeLoad?.Invoke();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Debug.LogError("[SceneTransitionManager] beforeLoad에서 예외가 발생해 씬 전환을 취소합니다.");
            return false;
        }
    }

    /// <summary>구독자 하나가 예외를 던져도 나머지 구독자 호출과 페이드 인을 계속한다.</summary>
    private void NotifySceneLoaded(Scene scene)
    {
        if (SceneLoaded == null) return;

        foreach (Action<Scene> handler in SceneLoaded.GetInvocationList())
        {
            try
            {
                handler(scene);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }

    private static void ResetRuntimeState()
    {
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.ClearAllPauses();
        else
            Time.timeScale = 1f;
    }
}
