using UnityEngine;

/// <summary>
/// MonoBehaviour 싱글톤의 공통 베이스.
/// 사용법: public class GameManager : MonoBehaviourSingleton<GameManager> { }
/// 씬에 직접 배치한 인스턴스를 사용하며, 없을 때 자동으로 생성하지 않는다.
/// 씬 전환 후에도 유지해야 하면 인스펙터에서 Is Persistent를 체크한다.
/// 항상 유지돼야 하는 클래스는 IsPersistent를 재정의해 true로 고정할 수 있다.
/// 하위 클래스에서 Awake·OnDestroy를 재정의할 때는 반드시 base를 호출한다.
/// </summary>
public abstract class MonoBehaviourSingleton<T> : MonoBehaviour where T : MonoBehaviourSingleton<T>
{
    private static T _instance;
    public static T Instance => _instance;

    /// <summary>인스턴스가 존재하는지 여부. 종료·씬 전환 중 Instance 접근 전에 확인할 때 쓴다.</summary>
    public static bool HasInstance => _instance != null;

    [Header("Common Singlton Settings")]
    [Tooltip("체크하면 DontDestroyOnLoad가 적용되어 씬이 바뀌어도 파괴되지 않는다.")]
    [SerializeField] private bool _isPersistent;

    protected virtual bool IsPersistent => _isPersistent;

    protected virtual void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning($"중복 {typeof(T).Name}이(가) 있어 제거합니다: {gameObject.name}");
            Destroy(gameObject);
            return;
        }

        _instance = (T)this;

        if (IsPersistent)
        {
            // DontDestroyOnLoad는 루트 오브젝트에만 동작한다.
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}