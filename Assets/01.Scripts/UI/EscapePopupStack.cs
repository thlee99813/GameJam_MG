using System.Collections.Generic;

/// <summary>
/// 열린 팝업을 순서대로 쌓아 두고, ESC를 누르면 가장 위의 것부터 닫는다.
/// 닫을 팝업이 없을 때만 일시정지 메뉴를 여는 식으로 쓴다:
///   if (!EscapePopupStack.TryCloseTop()) OpenPauseMenu();
/// </summary>
public static class EscapePopupStack
{
    private static readonly List<IEscapeClosable> _popups = new();

    public static int Count => _popups.Count;

    public static void Push(IEscapeClosable popup)
    {
        _popups.Remove(popup);
        _popups.Add(popup);
    }

    public static void Remove(IEscapeClosable popup)
    {
        _popups.Remove(popup);
    }

    public static bool TryCloseTop()
    {
        while (_popups.Count > 0)
        {
            IEscapeClosable popup = _popups[^1];

            // 파괴된 MonoBehaviour는 인터페이스 null 비교로 잡히지 않으므로 Unity 방식으로도 확인한다.
            bool destroyed = popup == null || (popup is UnityEngine.Object unityObject && unityObject == null);

            if (destroyed || !popup.IsOpen)
            {
                _popups.RemoveAt(_popups.Count - 1);
                continue;
            }

            popup.CloseByEscape();
            return true;
        }

        return false;
    }

    public static void Clear() => _popups.Clear();
}
