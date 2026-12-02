using UnityEngine;

// 모든 일반 스테이지가 공유하는 웨이브 진행·소환 규칙 (읽기 전용)
// 기획: 노션 "5. 스테이지 & 게임 흐름" 4항 웨이브, 진행 막힘 방지(2026-11-09 확정)
// 기본값은 기획 문서의 제안 수치
[CreateAssetMenu(fileName = "WaveRuleSO", menuName = "Data/Stage/WaveRuleSO")]
public class WaveRuleSO : ScriptableObject
{
    [Header("진행 타이밍 (초)")]
    // 배너가 다 드러난 채 머무는 시간. 나타나고 사라지는 연출 시간은 배너(UI_BannerSweep)가 정하고 여기에 더해진다.
    [SerializeField, Min(0f)] private float _stageBannerDuration = 2f; // 입장 시 스테이지 배너 표시 시간 (첫 웨이브는 배너가 다 사라진 뒤 시작)
    [SerializeField] private float _firstWaveDelay = 1.5f; // 스테이지 배너가 사라진 뒤 첫 웨이브 시작까지
    [SerializeField] private float _nextWaveDelay = 10f; // 마지막 몬스터 처치 후 다음 웨이브까지
    [SerializeField, Min(0f)] private float _guardianSpawnDelay = 3f; // 수호자 웨이브의 일반 몬스터를 모두 처치한 뒤 수호자 소환까지
    [SerializeField, Min(0f)] private float _waveNoticeDuration = 2f; // "웨이브 2 / 3" 알림 표시 시간

    [Header("소환 위치")]
    [SerializeField] private float _spawnMinDistance = 16f; // 플레이어로부터 최소 거리
    [SerializeField] private float _spawnMaxDistance = 32f; // 플레이어로부터 최대 거리
    [SerializeField] private float _maxHeightDifference = 9f; // 플레이어와의 높이 차 허용치

    [Header("무리 등장")]
    [SerializeField] private float _spawnInterval = 0.1f; // 무리 안에서 한 마리씩 등장하는 간격

    // [Header("제한")]
    // [SerializeField, Min(1)] private int _maxMonstersPerWave = 20; // 오브젝트 풀 기준, 수호자 제외

    [Header("진행 막힘 방지 - 스폰 위치 검사")]
    [SerializeField, Min(1)] private int _spawnPathRetryCount = 10; // NavMesh 경로 검사 재시도 횟수
    [SerializeField] private float _fallbackSpawnRadius = 16f; // 모두 실패하면 플레이어 주변 이 반경 안에 소환

    [Header("진행 막힘 방지 - 미교전 몬스터 재스폰 (수호자 제외)")]
    [SerializeField] private float _idleRespawnTime = 10f; // 피해를 주지도 받지도 않은 채 이 시간이 지나면 재스폰
    [SerializeField] private float _respawnMinDistance = 16f;
    [SerializeField] private float _respawnMaxDistance = 24f;

    public float StageBannerDuration => _stageBannerDuration;
    public float FirstWaveDelay => _firstWaveDelay;
    public float NextWaveDelay => _nextWaveDelay;
    public float GuardianSpawnDelay => _guardianSpawnDelay;
    public float WaveNoticeDuration => _waveNoticeDuration;
    public float SpawnMinDistance => _spawnMinDistance;
    public float SpawnMaxDistance => _spawnMaxDistance;
    public float MaxHeightDifference => _maxHeightDifference;
    public float SpawnInterval => _spawnInterval;
    // public int MaxMonstersPerWave => _maxMonstersPerWave;
    public int SpawnPathRetryCount => _spawnPathRetryCount;
    public float FallbackSpawnRadius => _fallbackSpawnRadius;
    public float IdleRespawnTime => _idleRespawnTime;
    public float RespawnMinDistance => _respawnMinDistance;
    public float RespawnMaxDistance => _respawnMaxDistance;

    private void OnValidate()
    {
        _spawnMaxDistance = Mathf.Max(_spawnMinDistance, _spawnMaxDistance);
        _respawnMaxDistance = Mathf.Max(_respawnMinDistance, _respawnMaxDistance);
    }
}
