using System;

/// <summary>일시정지 사유. 여러 사유가 겹칠 수 있고, 하나라도 남아 있으면 시간이 멈춘다.</summary>
[Flags]
public enum TimePauseReason
{
    None = 0,
    SystemPause = 1 << 0, // ESC 일시정지 메뉴
    Cutscene = 1 << 1,
    Dialogue = 1 << 2,
    HitStop = 1 << 3,
    Custom = 1 << 4,      // 게임별 용도
}
