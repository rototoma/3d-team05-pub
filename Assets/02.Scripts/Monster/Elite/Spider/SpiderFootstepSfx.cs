using DistantLands;
using UnityEngine;

// 거미 IK 다리가 땅을 디딜 때마다 발소리를 낸다.
// DistantLands Leg는 발이 닿는 순간을 알려 주지 않으므로, 발 IK 목표가 다음 디딜 지점에 도착하는 순간을 직접 감지한다.
// IK가 꺼진 동안(패턴·사망 애니메이션)은 Leg도 꺼져 있어 소리가 나지 않는다
[RequireComponent(typeof(MonsterSfxFeedback))]
public class SpiderFootstepSfx : MonoBehaviour
{
    // Leg는 MoveTowards로 목표에 정확히 도착하므로 아주 작은 값이면 충분하다
    private const float ArriveDistance = 0.01f;

    [Tooltip("발소리 사이 최소 간격(초). 다리 8개가 거의 동시에 디뎌도 소리가 쌓이지 않게 한다")]
    [SerializeField, Min(0f)] private float _minInterval = 0.08f;

    private MonsterSfxFeedback _sfxFeedback;
    private Leg[] _legs;
    private bool[] _isMoving; // 다리마다 지난 프레임에 발이 이동 중이었는지
    private float _lastStepTime = float.NegativeInfinity;

    private void Awake()
    {
        _sfxFeedback = GetComponent<MonsterSfxFeedback>();
        _legs = GetComponentsInChildren<Leg>(true);
        _isMoving = new bool[_legs.Length];
    }

    private void OnDisable()
    {
        System.Array.Clear(_isMoving, 0, _isMoving.Length);
    }

    // Leg가 Update에서 발 목표를 옮긴 뒤에 확인한다
    private void LateUpdate()
    {
        for (int i = 0; i < _legs.Length; i++)
        {
            Leg leg = _legs[i];

            if (leg == null || !leg.enabled || leg.IKSolver == null || leg.IKSolver.target == null || leg.currentTarget == null)
            {
                _isMoving[i] = false;
                continue;
            }

            bool isMoving = Vector3.Distance(leg.IKSolver.target.position, leg.currentTarget.position) > ArriveDistance;

            // 움직이던 발이 이번 프레임에 도착했으면 디딘 것
            if (_isMoving[i] && !isMoving)
            {
                TryPlayStep();
            }

            _isMoving[i] = isMoving;
        }
    }

    private void TryPlayStep()
    {
        if (Time.time - _lastStepTime < _minInterval) return;

        _lastStepTime = Time.time;
        _sfxFeedback.PlayFootstep();
    }
}
