using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 공용 입력 이벤트. Project Settings > Input System의 프로젝트 전역 액션(InputSystem_Actions)을 이름으로 찾아 쓴다.
/// 액션 이름은 인스펙터에서 바꿀 수 있다.
/// </summary>
public class GameInputManager : Singleton<GameInputManager>
{
    [SerializeField] private string _submitActionName = "UI/Submit";
    [SerializeField] private string _pauseActionName = "UI/Cancel";
    [SerializeField] private string _pointerPositionActionName = "UI/Point";
    [SerializeField] private string _pointerClickActionName = "UI/Click";

    private InputAction _submitAction;
    private InputAction _pauseAction;
    private InputAction _pointerPositionAction;
    private InputAction _pointerClickAction;

    public event Action SubmitPressed;
    public event Action PausePressed;
    public event Action<Vector2> PointerClicked;

    public Vector2 PointerPosition => _pointerPositionAction != null ? _pointerPositionAction.ReadValue<Vector2>() : Vector2.zero;

    protected override void Init()
    {
        _submitAction = Bind(_submitActionName, OnSubmit);
        _pauseAction = Bind(_pauseActionName, OnPause);
        _pointerClickAction = Bind(_pointerClickActionName, OnPointerClick);
        _pointerPositionAction = Bind(_pointerPositionActionName, null);
    }

    protected override void OnDestroy()
    {
        if (Instance == this)
        {
            Unbind(_submitAction, OnSubmit);
            Unbind(_pauseAction, OnPause);
            Unbind(_pointerClickAction, OnPointerClick);
        }

        base.OnDestroy();
    }

    private static InputAction Bind(string actionName, Action<InputAction.CallbackContext> onPerformed)
    {
        InputActionAsset actions = InputSystem.actions;
        InputAction action = actions != null ? actions.FindAction(actionName) : null;

        if (action == null)
        {
            Debug.LogWarning($"[GameInputManager] 입력 액션을 찾을 수 없습니다: {actionName}");
            return null;
        }

        if (onPerformed != null) action.performed += onPerformed;
        action.Enable();
        return action;
    }

    private static void Unbind(InputAction action, Action<InputAction.CallbackContext> onPerformed)
    {
        if (action != null) action.performed -= onPerformed;
    }

    private void OnSubmit(InputAction.CallbackContext context) => SubmitPressed?.Invoke();
    private void OnPause(InputAction.CallbackContext context) => PausePressed?.Invoke();

    private void OnPointerClick(InputAction.CallbackContext context)
    {
        if (context.ReadValueAsButton())
            PointerClicked?.Invoke(PointerPosition);
    }
}
