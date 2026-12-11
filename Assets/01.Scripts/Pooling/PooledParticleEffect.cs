using UnityEngine;

/// <summary>
/// 파티클 이펙트를 풀링한다. 재생이 끝나면(OnParticleSystemStopped) 자동으로 풀에 반납된다.
/// Main 모듈의 Stop Action은 Callback으로 두는 것을 권장한다.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class PooledParticleEffect : MonoBehaviour, IPoolable
{
    [SerializeField] private ParticleSystem _particleSystem;

    private PoolSystem _poolSystem;
    private bool _isSpawned;
    private float _defaultDuration;
    private bool _defaultLoop;
    private ParticleSystemStopAction _defaultStopAction;
    private bool _defaultEmissionEnabled;

    public bool IsSpawned => _isSpawned;

    private void Awake()
    {
        if (_particleSystem == null) _particleSystem = GetComponent<ParticleSystem>();

        ParticleSystem.MainModule main = _particleSystem.main;
        _defaultDuration = main.duration;
        _defaultLoop = main.loop;
        _defaultStopAction = main.stopAction;
        _defaultEmissionEnabled = _particleSystem.emission.enabled;
    }

    public void Play(float scale = 1f)
    {
        transform.localScale = Vector3.one * scale;
        _particleSystem.Play(true);
    }

    /// <summary>방출 모듈을 끄고 정해진 개수만 한 번에 뿜는다.</summary>
    public void PlayManualBurst(float scale, int particleCount)
    {
        transform.localScale = Vector3.one * scale;
        _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.EmissionModule emission = _particleSystem.emission;
        emission.enabled = false;

        _particleSystem.Play(true);
        _particleSystem.Emit(particleCount);
    }

    /// <summary>지정한 시간 동안 유지되는 이펙트. 끝나면 StopAndRelease로 직접 반납한다.</summary>
    public void PlayPersistent(float scale, float duration)
    {
        transform.localScale = Vector3.one * scale;
        _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _particleSystem.main;
        main.duration = Mathf.Max(0.01f, duration);
        main.loop = false;
        main.stopAction = ParticleSystemStopAction.None;

        _particleSystem.Play(true);
    }

    public void StopAndRelease()
    {
        if (!_isSpawned) return;

        _isSpawned = false;
        if (_poolSystem != null) _poolSystem.Release(this);
        else gameObject.SetActive(false);
    }

    public void OnSpawned(PoolSystem poolSystem)
    {
        _poolSystem = poolSystem;
        _isSpawned = true;
        _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _particleSystem.main;
        main.duration = _defaultDuration;
        main.loop = _defaultLoop;
        main.stopAction = _defaultStopAction;

        ParticleSystem.EmissionModule emission = _particleSystem.emission;
        emission.enabled = _defaultEmissionEnabled;
    }

    public void OnDespawned()
    {
        _isSpawned = false;
        _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnParticleSystemStopped()
    {
        StopAndRelease();
    }
}
