/// <summary>
/// 풀에서 재사용되는 오브젝트가 스폰·반환될 때 상태를 초기화하기 위한 콜백.
/// 풀링된 오브젝트는 Awake·Start가 처음 한 번만 불리므로, 스폰마다 다시 잡아야 하는 상태는 OnSpawned에서 초기화한다.
/// 붙이지 않아도 풀링은 된다(VFX 같은 일반 GameObject).
/// </summary>
public interface ISpawnable
{
    /// <summary>풀에서 꺼내 활성화한 직후. 위치·회전은 이미 지정되어 있다.</summary>
    void OnSpawned();

    /// <summary>풀로 돌아가 비활성화되기 직전.</summary>
    void OnDespawned();
}
