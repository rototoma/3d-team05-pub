using UnityEngine;

// 몬스터가 걸어 다니는 동안(추적·배회) 가끔 소리를 낸다 (거미의 쉭쉭 등).
// 클립·볼륨은 MonsterSfxSO의 Ambient 항목을 쓴다.
// 한 번에 여럿 나오는 일반 몬스터에 붙이면 시끄러우므로 엘리트·보스에만 붙인다
[RequireComponent(typeof(MonsterSfxFeedback))]
public class MonsterAmbientSfx : MonoBehaviour
{
    [Tooltip("다음 소리까지 기다리는 시간(초) 범위. 이 사이에서 매번 무작위로 정한다")]
    [SerializeField, Min(0.5f)] private float _minInterval = 4f;
    [SerializeField, Min(0.5f)] private float _maxInterval = 8f;

    private MonsterSfxFeedback _sfxFeedback;
    private Monster _monster;
    private float _timer;

    private void Awake()
    {
        _sfxFeedback = GetComponent<MonsterSfxFeedback>();
        _monster = GetComponent<Monster>();
    }

    private void OnEnable()
    {
        ResetTimer();
    }

    private void Update()
    {
        if (_monster == null) return;

        // 공격·피격·사망 중에는 그 상태의 소리가 나므로 기다리는 시간도 멈춘다
        // 추적 중이라도 사거리 안에서 멈춰 기다리는 동안은 걷지 않는다
        bool isWalking = (_monster.State is TrackingState tracking && !tracking.IsWaiting)
            || _monster.State is RoamingState;
        if (!isWalking) return;

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;

        _sfxFeedback.PlayAmbient();
        ResetTimer();
    }

    private void ResetTimer()
    {
        _timer = Random.Range(_minInterval, Mathf.Max(_minInterval, _maxInterval));
    }
}
