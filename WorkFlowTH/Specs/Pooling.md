# 오브젝트 풀링

> 코드 기준, 미검증

## 목적

자주 생성·파괴되는 오브젝트와 이펙트를 재사용한다.

## 진입점

- `Assets/01.Scripts/Pooling/PoolSystem.cs`: 씬 컴포넌트. 싱글톤이 아니므로 참조로 전달한다.
  - `Get(prefab, 위치, 회전, 부모)` · `Release(instance)`
  - `EnsurePrewarmed(prefab, 개수)` · `EnsurePrewarmedOnce(prefab, 개수)`: 미리 생성
- `Assets/01.Scripts/Pooling/IPoolable.cs`: `OnSpawned(pool)` · `OnDespawned()`에서 상태를 초기화한다.
- `Assets/01.Scripts/Pooling/PooledParticleEffect.cs`: `Play` · `PlayManualBurst` · `PlayPersistent` · `StopAndRelease`

## 동작

- 프리팹의 컴포넌트 단위로 풀을 나눈다. 남은 것이 없으면 새로 만들며 최대 개수 제한은 없다.
- `Get`은 오브젝트를 켠 뒤 `OnSpawned`를 부르고, `Release`는 `OnDespawned`를 부른 뒤 끈다.
- 이미 꺼진 오브젝트의 `Release`는 무시한다. 풀에서 꺼낸 것이 아니면 경고를 남기고 파괴한다.
- 풀 밖에서 파괴된 인스턴스는 다음 `Get`에서 건너뛴다.
- 파티클은 재생이 끝나면 스스로 반납한다. `PlayPersistent`로 재생한 것은 `StopAndRelease`로 직접 반납한다.

## 규칙

- 반납할 오브젝트를 먼저 `SetActive(false)`로 끄지 않는다. 이미 반납된 것으로 보고 풀에 돌아가지 않는다.
- `IPoolable`은 `Get`에 넘긴 컴포넌트가 직접 구현해야 호출된다. 같은 오브젝트의 다른 컴포넌트에는 호출되지 않는다.

## 씬 배치·연결

- 쓰는 씬마다 `PoolSystem`을 둔다. 미리 만들 프리팹과 개수는 인스펙터에 적는다.
- 자동 반납하는 파티클은 Main 모듈의 Stop Action을 Callback으로 둔다.

## 의존

- 현재 쓰는 곳이 없다. 효과음 풀은 [오디오](Audio.md)가 따로 관리한다.
