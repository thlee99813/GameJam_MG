using DG.Tweening;
using UnityEngine;

/// <summary>화면 전체를 덮는 CanvasGroup을 페이드한다. 시작할 때는 검은 화면(alpha 1)이다.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class SceneTransitionFadeView : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;

    private void Awake()
    {
        if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        _canvasGroup.alpha = 1f;
        _canvasGroup.blocksRaycasts = true;
    }

    public Tween FadeOut(float duration)
    {
        _canvasGroup.DOKill();
        _canvasGroup.blocksRaycasts = true;
        return _canvasGroup.DOFade(1f, duration).SetUpdate(true);
    }

    public Tween FadeIn(float duration)
    {
        _canvasGroup.DOKill();
        return _canvasGroup.DOFade(0f, duration).SetUpdate(true).OnComplete(() => _canvasGroup.blocksRaycasts = false);
    }
}
