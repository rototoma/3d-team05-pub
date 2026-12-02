using System;
using System.Collections;
using UnityEngine;

// 한 스테이지의 웨이브 진행을 관리한다. StageManager에만 이벤트로 알리고, 다른 파트는 알지 못한다.
// 웨이브 시작 때 남은 몬스터 수를 한 번에 정하고, 몬스터가 죽을 때마다 줄인다.
// 0이 되면 다음 웨이브로 넘어가고, 마지막 웨이브까지 끝나면 AllWavesCleared를 알린다.
// 수호자가 있는 웨이브는 일반 몬스터를 모두 처치한 뒤 GuardianSpawnDelay가 지나면 수호자를 소환한다.
// 남은 몬스터 수에는 웨이브 시작 때부터 수호자 1마리가 포함된다.
public class WaveController : MonoBehaviour
{
    [SerializeField] private WaveSpawner _spawner;

    private StageWaveDataSO _stageData;
    private WaveRuleSO _rule;
    private Transform _player;

    private int _currentWaveIndex;
    private int _maxMonster;
    private int _remainingMonster;
    private bool _isGuardianPending; // 이번 웨이브의 수호자를 아직 소환 예약하지 않았는지
    private Coroutine _waveRoutine;

    /// <summary>웨이브가 시작될 때. (웨이브 번호 1부터, 전체 웨이브 수)</summary>
    public event Action<int, int> WaveStarted;

    /// <summary>남은 몬스터 수가 바뀔 때. (남은 수, 최대 수)</summary>
    public event Action<int, int> RemainingMonsterChanged;

    /// <summary>마지막 웨이브까지 모두 처치했을 때.</summary>
    public event Action AllWavesCleared;

    public int CurrentWaveNumber => _currentWaveIndex + 1;
    public int RemainingMonster => _remainingMonster;
    public int MaxMonster => _maxMonster;

    private void Awake()
    {
        if (_spawner == null)
        {
            _spawner = GetComponent<WaveSpawner>();
        }
    }

    public void StartStage(StageWaveDataSO stageData, WaveRuleSO rule, Transform player)
    {
        StopStage();

        _stageData = stageData;
        _rule = rule;
        _player = player;
        _currentWaveIndex = 0;

        _waveRoutine = StartCoroutine(StartWaveAfter(_rule.FirstWaveDelay));
    }

    public void StopStage()
    {
        if (_waveRoutine != null)
        {
            StopCoroutine(_waveRoutine);
            _waveRoutine = null;
        }

        _spawner.StopSpawning();
        _maxMonster = 0;
        _remainingMonster = 0;
        _isGuardianPending = false;
    }

    public void OnMonsterDied()
    {
        if (_remainingMonster <= 0) return;

        _remainingMonster--;
        RemainingMonsterChanged?.Invoke(_remainingMonster, _maxMonster);

        if (_remainingMonster == 0)
        {
            OnWaveCleared();
            return;
        }

        // 수호자는 아직 소환 전이므로, 남은 1마리가 수호자뿐이면 일반 몬스터를 모두 처치한 것이다.
        if (_isGuardianPending && _remainingMonster == 1)
        {
            ScheduleGuardian();
        }
    }

    private IEnumerator StartWaveAfter(float delay)
    {
        yield return new WaitForSeconds(delay);

        _waveRoutine = null;
        StartWave();
    }

    private void StartWave()
    {
        WaveData wave = _stageData.GetWave(_currentWaveIndex);

        _maxMonster = wave.MonsterCount + (wave.HasGuardian ? 1 : 0);
        _remainingMonster = _maxMonster;
        _isGuardianPending = wave.HasGuardian;

        WaveStarted?.Invoke(CurrentWaveNumber, _stageData.WaveCount);
        RemainingMonsterChanged?.Invoke(_remainingMonster, _maxMonster);

        // 소환할 몬스터가 없는 웨이브는 바로 끝낸다.
        if (_maxMonster == 0)
        {
            OnWaveCleared();
            return;
        }

        // 일반 몬스터 없이 수호자만 있는 웨이브는 대기 시간 뒤 바로 수호자를 소환한다.
        if (wave.MonsterCount == 0)
        {
            ScheduleGuardian();
            return;
        }

        _spawner.SpawnWave(wave, _rule, _player);
    }

    private void ScheduleGuardian()
    {
        _isGuardianPending = false;
        _waveRoutine = StartCoroutine(SpawnGuardianAfter(_rule.GuardianSpawnDelay));
    }

    private IEnumerator SpawnGuardianAfter(float delay)
    {
        yield return new WaitForSeconds(delay);

        _waveRoutine = null;
        WaveData wave = _stageData.GetWave(_currentWaveIndex);
        _spawner.SpawnGuardian(wave.GuardianPrefab, _rule, _player);
    }

    private void OnWaveCleared()
    {
        _currentWaveIndex++;

        if (_currentWaveIndex < _stageData.WaveCount)
        {
            _waveRoutine = StartCoroutine(StartWaveAfter(_rule.NextWaveDelay));
            return;
        }

        AllWavesCleared?.Invoke();
    }
}
