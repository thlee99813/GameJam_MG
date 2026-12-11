/// <summary>ESC로 닫을 수 있는 팝업. 열 때 EscapePopupStack.Push, 닫을 때 Remove를 호출한다.</summary>
public interface IEscapeClosable
{
    bool IsOpen { get; }
    void CloseByEscape();
}
