using UnityEngine;

/// <summary>편지 위에 포인터가 있을 때 펜 그림이 따라다닌다.</summary>
public class LetterPenView : MonoBehaviour
{
    [SerializeField] private RectTransform _pen;
    [SerializeField] private RectTransform _paper;
    [SerializeField] private CanvasGroup _paperGroup;

    private void Update()
    {
        GameInputManager input = GameInputManager.Instance;
        bool isVisible = input != null && _paperGroup.interactable && _paper.gameObject.activeInHierarchy &&
                         RectTransformUtility.RectangleContainsScreenPoint(_paper, input.PointerPosition);

        if (_pen.gameObject.activeSelf != isVisible) _pen.gameObject.SetActive(isVisible);
        if (!isVisible) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)_pen.parent, input.PointerPosition, null, out Vector2 position);
        _pen.anchoredPosition = position;
    }
}
