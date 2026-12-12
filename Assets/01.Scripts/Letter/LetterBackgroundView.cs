using UnityEngine;
using UnityEngine.UI;

/// <summary>위에서 아래로 배치한 우체국 배경 72장을 6초마다 반복한다.</summary>
[RequireComponent(typeof(RawImage))]
public class LetterBackgroundView : MonoBehaviour
{
    private const int COLUMNS = 8;
    private const int ROWS = 9;
    private const int FPS = 12;

    private RawImage _image;
    private double _startTime;
    private int _frame;

    public static Rect FrameRect(int frame) =>
        new((frame % COLUMNS) / (float)COLUMNS, (ROWS - 1 - frame / COLUMNS) / (float)ROWS,
            1f / COLUMNS, 1f / ROWS);

    private void OnEnable()
    {
        _image = GetComponent<RawImage>();
        _startTime = Time.timeAsDouble;
        _frame = 0;
        _image.uvRect = FrameRect(0);
    }

    private void Update()
    {
        int frame = (int)((Time.timeAsDouble - _startTime) * FPS) % (COLUMNS * ROWS);
        if (_frame == frame) return;

        _frame = frame;
        _image.uvRect = FrameRect(frame);
    }
}
