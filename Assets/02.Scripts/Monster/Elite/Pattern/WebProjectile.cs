using UnityEngine;

// 거미줄 뭉치 투사체. 속도·피해는 발사하는 쪽이 Launch로 넘겨준다
// 트리거 충돌을 쓰므로 프리팹에 Is Trigger 콜라이더와 Rigidbody(Is Kinematic)가 필요하다
public class WebProjectile : MonoBehaviour
{
    [Tooltip("아무것에도 닿지 않을 때 사라지기까지의 시간(초)")]
    [SerializeField, Min(0.1f)] private float _lifeTime = 5f;
    [Tooltip("무언가에 닿아 사라질 때 생성할 착탄 VFX. 재생이 끝나면 스스로 파괴되어야 한다 (Stop Action = Destroy)")]
    [SerializeField] private GameObject _impactPrefab;

    private float _speed;
    private int _damage;
    private GameObject _attacker;
    private float _lifeTimer;

    public void Launch(Vector3 direction, float speed, int damage, GameObject attacker)
    {
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        _speed = speed;
        _damage = damage;
        _attacker = attacker;
        _lifeTimer = 0f;
    }

    private void Update()
    {
        transform.Translate(Vector3.forward * _speed * Time.deltaTime);

        _lifeTimer += Time.deltaTime;
        if (_lifeTimer >= _lifeTime)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 발사한 몬스터 자신에게는 닿지 않는다
        if (_attacker != null && other.transform.IsChildOf(_attacker.transform)) return;

        if (other.CompareTag("Player"))
        {
            other.GetComponentInParent<IDamageable>()?.TakeDamage(new DamageInfo(_damage, attacker: _attacker));
            // TODO : 거미줄 효과(둔화 등). 플레이어 파트에 둔화 API가 생기면 연결
        }

        if (_impactPrefab != null)
        {
            // TODO : 오브젝트 풀링 적용
            Instantiate(_impactPrefab, transform.position, Quaternion.LookRotation(-transform.forward));
        }

        Destroy(gameObject);
    }
}
