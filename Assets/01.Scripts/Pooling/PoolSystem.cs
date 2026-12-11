using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 프리팹(컴포넌트) 단위 오브젝트 풀.
///   Bullet b = pool.Get(bulletPrefab, pos, rot);
///   pool.Release(b);
/// 꺼낼 때·반납할 때 IPoolable 콜백이 호출된다.
/// </summary>
public class PoolSystem : MonoBehaviour
{
    [Serializable]
    public class PrewarmEntry
    {
        [SerializeField] private MonoBehaviour _prefab;
        [SerializeField, Min(0)] private int _count;

        public MonoBehaviour Prefab => _prefab;
        public int Count => _count;
    }

    [SerializeField] private Transform _inactiveRoot;
    [SerializeField] private bool _prewarmOnAwake = true;
    [SerializeField] private List<PrewarmEntry> _prewarmEntries = new List<PrewarmEntry>();

    private readonly Dictionary<MonoBehaviour, Stack<MonoBehaviour>> _pools = new Dictionary<MonoBehaviour, Stack<MonoBehaviour>>();
    private readonly Dictionary<MonoBehaviour, MonoBehaviour> _prefabByInstance = new Dictionary<MonoBehaviour, MonoBehaviour>();
    private readonly HashSet<MonoBehaviour> _dynamicallyPrewarmedPrefabs = new HashSet<MonoBehaviour>();
    private bool _isInitialized;

    private void Awake()
    {
        if (_inactiveRoot == null)
        {
            _inactiveRoot = new GameObject("InactivePool").transform;
            _inactiveRoot.SetParent(transform, false);
        }

        if (_prewarmOnAwake) Initialize();
    }

    public void Initialize()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        for (int i = 0; i < _prewarmEntries.Count; i++)
        {
            if (_prewarmEntries[i].Prefab != null)
                EnsurePrewarmed(_prewarmEntries[i].Prefab, _prewarmEntries[i].Count);
        }
    }

    public T Get<T>(T prefab) where T : MonoBehaviour => Get(prefab, Vector3.zero, Quaternion.identity, null);

    public T Get<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : MonoBehaviour
    {
        Stack<MonoBehaviour> pool = GetPool(prefab);
        T instance = null;

        // 풀에 있던 인스턴스가 외부에서 Destroy된 경우 건너뛴다.
        while (pool.Count > 0 && instance == null)
            instance = (T)pool.Pop();

        if (instance == null) instance = Create(prefab);

        Transform instanceTransform = instance.transform;
        instanceTransform.SetParent(parent);
        instanceTransform.SetPositionAndRotation(position, rotation);
        instance.gameObject.SetActive(true);

        if (instance is IPoolable poolable)
            poolable.OnSpawned(this);

        return instance;
    }

    public void Release(MonoBehaviour instance)
    {
        if (instance == null) return;

        if (!_prefabByInstance.TryGetValue(instance, out MonoBehaviour prefab))
        {
            Debug.LogWarning($"[PoolSystem] 풀에서 꺼낸 오브젝트가 아니라서 파괴합니다: {instance.name}", instance);
            Destroy(instance.gameObject);
            return;
        }

        if (!instance.gameObject.activeSelf) return; // 이미 반납됨

        if (instance is IPoolable poolable)
            poolable.OnDespawned();

        instance.transform.SetParent(_inactiveRoot);
        instance.gameObject.SetActive(false);
        GetPool(prefab).Push(instance);
    }

    /// <summary>같은 프리팹에 대해 처음 한 번만 미리 생성한다. 스폰하는 쪽에서 Start 등에 호출.</summary>
    public void EnsurePrewarmedOnce(MonoBehaviour prefab, int count)
    {
        if (!_dynamicallyPrewarmedPrefabs.Add(prefab)) return;
        EnsurePrewarmed(prefab, count);
    }

    public void EnsurePrewarmed(MonoBehaviour prefab, int count)
    {
        Stack<MonoBehaviour> pool = GetPool(prefab);
        int missingCount = Mathf.Max(0, count - pool.Count);

        for (int i = 0; i < missingCount; i++)
            pool.Push(Create(prefab));
    }

    private T Create<T>(T prefab) where T : MonoBehaviour
    {
        T instance = Instantiate(prefab, _inactiveRoot);
        instance.gameObject.SetActive(false);
        _prefabByInstance.Add(instance, prefab);
        return instance;
    }

    private Stack<MonoBehaviour> GetPool(MonoBehaviour prefab)
    {
        if (!_pools.TryGetValue(prefab, out Stack<MonoBehaviour> pool))
        {
            pool = new Stack<MonoBehaviour>();
            _pools.Add(prefab, pool);
        }

        return pool;
    }
}
