using UnityEngine;

/// <summary>
/// 프리펩별로 인스턴스를 모아 두고 재사용하는 풀. 몬스터·경험치·투사체·VFX처럼 종류(SpawnCategory)마다 하나씩 둔다.
/// </summary>
public interface ISpawnPool
{
    /// <summary>이 풀의 종류.</summary>
    SpawnCategory Category { get; }

    /// <summary>이 풀에 등록된 프리펩인지 여부.</summary>
    bool Contains(GameObject prefab);

    /// <summary>프리펩을 등록하고, 인스턴스가 prewarmCount개가 될 때까지 미리 만든다. 이미 등록돼 있으면 부족한 수만 채운다.</summary>
    void Register(GameObject prefab, int prewarmCount);

    /// <summary>등록된 프리펩의 인스턴스를 꺼내 지정한 위치·회전으로 활성화한다.</summary>
    GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation);

    /// <summary>이 풀에서 꺼낸 인스턴스를 돌려받는다. 이미 돌아온 인스턴스면 무시한다.</summary>
    void Despawn(GameObject instance);

    /// <summary>현재 꺼내져 있는 인스턴스를 모두 돌려받는다.</summary>
    void DespawnAll();
}
