using UnityEngine;
using UnityEngine.UI;

/// <summary>위에서 아래로 배치한 우체국 배경 72장을 6초마다 반복한다. 씬이 바뀌어도 장면이 이어진다.</summary>
[RequireComponent(typeof(RawImage))]
public class LetterBackgroundView : MonoBehaviour
{
    private const int COLUMNS = 8;
    private const int ROWS = 9;
    private const int FPS = 12;

    private RawImage _image;
    private int _frame;

    // 켜진 때가 아니라 게임 시간으로 정해서 로비와 플레이가 같은 장면을 보여 준다.
    private static int CurrentFrame => (int)(Time.timeAsDouble * FPS % (COLUMNS * ROWS));

    public static Rect FrameRect(int frame) =>
        new((frame % COLUMNS) / (float)COLUMNS, (ROWS - 1 - frame / COLUMNS) / (float)ROWS,
            1f / COLUMNS, 1f / ROWS);

    private void OnEnable()
    {
        _image = GetComponent<RawImage>();
        _frame = CurrentFrame;
        _image.uvRect = FrameRect(_frame);
    }

    private void Update()
    {
        int frame = CurrentFrame;
        if (_frame == frame) return;

        _frame = frame;
        _image.uvRect = FrameRect(frame);
    }
}
