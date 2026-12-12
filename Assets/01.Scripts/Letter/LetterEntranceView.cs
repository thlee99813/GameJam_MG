using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>로비에서 넘어왔을 때 주인공을 먼저 세우고 나머지 UI를 차례로 띄운다.</summary>
public class LetterEntranceView : MonoBehaviour
{
    [Tooltip("화면 왼쪽 밖에서 책상 뒤를 따라 들어온다. 그림 크기는 상관없다.")]
    [SerializeField] private RectTransform _hero;
    [Tooltip("위에서부터 차례로 나타난다. 모양이 바뀌면 새 CanvasGroup만 연결한다.")]
    [SerializeField] private CanvasGroup[] _panels;

    [Header("Timing")]
    [SerializeField, Min(0f)] private float _heroDuration = 0.8f;
    [SerializeField, Min(0f)] private float _panelDelay = 0.55f;
    [SerializeField, Min(0f)] private float _panelInterval = 0.08f;
    [SerializeField, Min(0f)] private float _panelDuration = 0.3f;

    private Vector2 _heroPosition;

    /// <summary>첫 화면이 그려지기 전에 불러야 다 놓인 화면이 잠깐 보이지 않는다.</summary>
    public void Prepare()
    {
        _heroPosition = _hero.anchoredPosition;

        // 그림의 오른쪽 끝이 화면 왼쪽 끝에 닿는 만큼 옮긴다.
        var corners = new Vector3[4];
        _hero.GetWorldCorners(corners);
        var screen = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        float right = screen.InverseTransformPoint(corners[2]).x;
        _hero.anchoredPosition = _heroPosition + Vector2.left * (right - screen.rect.xMin);

        foreach (CanvasGroup panel in _panels) panel.alpha = 0f;
    }

    /// <summary>shouldSkip이 참이 되면 남은 등장을 바로 끝낸다.</summary>
    public IEnumerator Play(Func<bool> shouldSkip)
    {
        Sequence sequence = DOTween.Sequence().SetLink(gameObject);
        sequence.Append(_hero.DOAnchorPos(_heroPosition, _heroDuration).SetEase(Ease.OutCubic));
        for (int i = 0; i < _panels.Length; i++)
            sequence.Insert(_panelDelay + i * _panelInterval, _panels[i].DOFade(1f, _panelDuration));

        while (sequence.IsActive() && !sequence.IsComplete())
        {
            if (shouldSkip()) sequence.Complete();
            else yield return null;
        }
    }
}
