using UnityEngine;

// 돌진형 몬스터 전용 수치. 공통 스탯은 MonsterDataSO를 그대로 사용한다
// 돌진 수치는 모두 미확정 값
[CreateAssetMenu(fileName = "ChargeMonsterDataSO", menuName = "Data/Monster/ChargeMonsterDataSO")]
public class ChargeMonsterDataSO : MonsterDataSO
{
    [Header("돌진")]
    [SerializeField] private float _chargeDistance = 8f; // 최대 돌진 거리. 벽·NavMesh 끝에 막히면 그 앞까지만 돌진
    [SerializeField] private float _chargeSpeed = 15f;
    [SerializeField] private float _chargeWidth = 1.3f; // 범위 표시 폭
    [SerializeField] private float _hitRadius = 1.2f; // 몬스터 중심에서 플레이어까지 이 거리 안이면 피격 (돌진 1회당 1번)

    public float ChargeDistance => _chargeDistance;
    public float ChargeSpeed => _chargeSpeed;
    public float ChargeWidth => _chargeWidth;
    public float HitRadius => _hitRadius;
}
