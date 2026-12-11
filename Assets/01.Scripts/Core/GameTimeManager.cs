using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Time.timeScale을 한 곳에서 관리한다.
/// 사유(TimePauseReason)별로 Pause/Resume 하므로, 대화 중 ESC 메뉴를 열고 닫아도 대화 일시정지는 유지된다.
/// </summary>
public class GameTimeManager : Singleton<GameTimeManager>
{
    private float _defaultFixedDeltaTime;
    private float _baseTimeScale = 1f;
    private TimePauseReason _pauseReasons;
    private Coroutine _hitStopRoutine;

    public TimePauseReason PauseReasons => _pauseReasons;
    public bool IsPaused => _pauseReasons != TimePauseReason.None;
    public float BaseTimeScale => _baseTimeScale;

    /// <summary>ESC 일시정지 중에는 0. 대화 타이핑처럼 timeScale과 무관하게 흐르되 메뉴에서는 멈춰야 하는 연출에 쓴다.</summary>
    public float GameplayUnscaledDeltaTime => HasReason(TimePauseReason.SystemPause) ? 0f : Time.unscaledDeltaTime;

    public event Action<TimePauseReason> PauseReasonsChanged;

    protected override void Init()
    {
        _defaultFixedDeltaTime = Time.fixedDeltaTime;
        ApplyTimeScale();
    }

    protected override void OnDestroy()
    {
        if (Instance == this)
        {
            _pauseReasons = TimePauseReason.None;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _defaultFixedDeltaTime;
        }

        base.OnDestroy();
    }

    public void Pause(TimePauseReason reason) => SetPauseReason(reason, true);
    public void Resume(TimePauseReason reason) => SetPauseReason(reason, false);
    public void Toggle(TimePauseReason reason) => SetPauseReason(reason, !HasReason(reason));
    public bool HasReason(TimePauseReason reason) => (_pauseReasons & reason) != 0;

    /// <summary>슬로우 모션 등 기본 배속. 일시정지가 풀리면 이 값으로 돌아간다.</summary>
    public void SetBaseTimeScale(float timeScale)
    {
        _baseTimeScale = Mathf.Max(0f, timeScale);
        ApplyTimeScale();
    }

    public void ClearAllPauses()
    {
        _pauseReasons = TimePauseReason.None;
        ApplyTimeScale();
        PauseReasonsChanged?.Invoke(_pauseReasons);
    }

    /// <summary>타격감용 짧은 정지. 실제 시간 기준으로 duration 동안 멈춘다.</summary>
    public void HitStop(float duration)
    {
        if (_hitStopRoutine != null) StopCoroutine(_hitStopRoutine);
        _hitStopRoutine = StartCoroutine(HitStopRoutine(duration));
    }

    /// <summary>ESC 일시정지 동안에는 흐르지 않는 실시간 대기.</summary>
    public IEnumerator WaitForGameplaySecondsRealtime(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += GameplayUnscaledDeltaTime;
            yield return null;
        }
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        Pause(TimePauseReason.HitStop);
        yield return new WaitForSecondsRealtime(duration);
        Resume(TimePauseReason.HitStop);
        _hitStopRoutine = null;
    }

    private void SetPauseReason(TimePauseReason reason, bool isPaused)
    {
        TimePauseReason previousReasons = _pauseReasons;
        _pauseReasons = isPaused ? _pauseReasons | reason : _pauseReasons & ~reason;

        if (previousReasons == _pauseReasons) return;

        ApplyTimeScale();
        PauseReasonsChanged?.Invoke(_pauseReasons);
    }

    private void ApplyTimeScale()
    {
        float timeScale = IsPaused ? 0f : _baseTimeScale;
        Time.timeScale = timeScale;
        Time.fixedDeltaTime = _defaultFixedDeltaTime * Mathf.Max(timeScale, 0.0001f);
    }
}
