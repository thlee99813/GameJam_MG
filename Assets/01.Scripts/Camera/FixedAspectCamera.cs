using UnityEngine;

/// <summary>
/// 화면비가 달라도 목표 비율(기본 16:9)을 유지하도록 카메라 Viewport에 레터박스/필러박스를 넣는다.
/// 창 크기가 바뀌면 자동으로 다시 계산한다.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class FixedAspectCamera : MonoBehaviour
{
    [SerializeField] private Vector2 _targetAspect = new Vector2(16f, 9f);

    private Camera _camera;
    private int _lastScreenWidth;
    private int _lastScreenHeight;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        ApplyAspect();
    }

    private void Update()
    {
        if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            ApplyAspect();
    }

    private void OnValidate()
    {
        if (_camera != null) ApplyAspect();
    }

    public void ApplyAspect()
    {
        _lastScreenWidth = Screen.width;
        _lastScreenHeight = Screen.height;

        if (_lastScreenHeight == 0 || _targetAspect.y <= 0f) return;

        float targetAspect = _targetAspect.x / _targetAspect.y;
        float screenAspect = (float)_lastScreenWidth / _lastScreenHeight;

        if (screenAspect > targetAspect)
        {
            float viewportWidth = targetAspect / screenAspect;
            _camera.rect = new Rect((1f - viewportWidth) * 0.5f, 0f, viewportWidth, 1f);
        }
        else if (screenAspect < targetAspect)
        {
            float viewportHeight = screenAspect / targetAspect;
            _camera.rect = new Rect(0f, (1f - viewportHeight) * 0.5f, 1f, viewportHeight);
        }
        else
        {
            _camera.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }
}
