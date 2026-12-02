using System;
using UnityEngine;

// 일반 스테이지 1개의 웨이브 구성 (읽기 전용)
// 기획: 노션 "5. 스테이지 & 게임 흐름" 4항 웨이브 - 스테이지마다 웨이브 3번, 마지막 웨이브에 수호자 등장
// 진행·소환 규칙(대기 시간, 소환 거리 등)은 모든 스테이지가 공유하므로 WaveRuleSO에 둠
[CreateAssetMenu(fileName = "StageWaveDataSO", menuName = "Data/Stage/StageWaveDataSO")]
public class StageWaveDataSO : ScriptableObject
{
    [Header("스테이지")]
    [SerializeField] private string _stageName = "제 1 구역 · 잠든 숲";
    [SerializeField, Min(1)] private int _enemyLevel = 1; // 적 레벨 = 스테이지 번호 (3번 문서)

    [Header("웨이브 (순서대로 진행)")]
    [SerializeField] private WaveData[] _waves = Array.Empty<WaveData>();

    public string StageName => _stageName;
    public int EnemyLevel => _enemyLevel;
    public int WaveCount => _waves.Length;

    public WaveData GetWave(int index) => _waves[index];
}

// 웨이브 1개 = 시간순 소환 묶음 여러 개 + (선택) 수호자
[Serializable]
public class WaveData
{
    [SerializeField] private SpawnBatch[] _batches = Array.Empty<SpawnBatch>();

    [Tooltip("이 웨이브에 함께 등장하는 수호자. 없으면 비워 둠 (마지막 웨이브에만 지정)")]
    [SerializeField] private GameObject _guardianPrefab;

    public SpawnBatch[] Batches => _batches;
    public GameObject GuardianPrefab => _guardianPrefab;
    public bool HasGuardian => _guardianPrefab != null;

    // 수호자를 제외한 일반 몬스터 수. WaveRuleSO.MaxMonstersPerWave를 넘으면 안 됨
    public int MonsterCount
    {
        get
        {
            int total = 0;
            foreach (SpawnBatch batch in _batches)
            {
                total += batch.MonsterCount;
            }

            return total;
        }
    }
}

[Serializable]
public class SpawnBatch
{
    [Tooltip("웨이브 시작 후 이 묶음을 소환할 시각(초)")]
    [SerializeField, Min(0f)] private float _startTime;
    [SerializeField] private SpawnGroup[] _groups = Array.Empty<SpawnGroup>();

    public float StartTime => _startTime;
    public SpawnGroup[] Groups => _groups;

    public int MonsterCount
    {
        get
        {
            int total = 0;
            foreach (SpawnGroup group in _groups)
            {
                total += group.Count;
            }

            return total;
        }
    }
}

[Serializable]
public class SpawnGroup
{
    [SerializeField] private Monster _monsterPrefab;
    [SerializeField, Min(0)] private int _count = 1;

    public Monster MonsterPrefab => _monsterPrefab;
    public int Count => _count;
}
