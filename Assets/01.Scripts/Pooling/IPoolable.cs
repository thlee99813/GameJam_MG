/// <summary>PoolSystem에서 꺼내고 반납할 때 상태를 초기화해야 하는 컴포넌트가 구현한다.</summary>
public interface IPoolable
{
    void OnSpawned(PoolSystem poolSystem);
    void OnDespawned();
}
