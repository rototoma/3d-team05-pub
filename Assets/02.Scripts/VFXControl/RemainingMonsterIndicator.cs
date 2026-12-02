using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 웨이브에 남은 몬스터가 _showThreshold마리 이하가 되면, 화면 밖에 있는 남은 몬스터마다 그 방향의 화면 가장자리를 빛나게 한다.
/// Screen Space - Overlay 캔버스 루트에 붙이고, 자식 OffscreenEdgeGlow를 몬스터 1마리당 하나씩 쓴다.
/// StageManager가 생성해 남은 몬스터 수가 바뀔 때마다 SetRemainingCount를 부른다.
/// </summary>
public class RemainingMonsterIndicator : MonoBehaviour
{
    [Tooltip("남은 몬스터가 이 수 이하일 때 표시한다")]
    [SerializeField, Min(1)] private int _showThreshold = 2;
    [Tooltip("몬스터 1마리당 하나씩 쓰는 가장자리 표시. _showThreshold개 이상 둔다")]
    [SerializeField] private OffscreenEdgeGlow[] _glows;
    [Tooltip("남은 몬스터를 다시 찾는 간격(초)")]
    [SerializeField, Min(0.05f)] private float _refreshInterval = 0.25f;

    private readonly List<Transform> _aliveMonsters = new List<Transform>();
    private int _remainingCount;
    private float _refreshTimer;

    /// <summary>웨이브에 남은 몬스터 수(아직 나오지 않은 수호자 포함)를 알린다.</summary>
    public void SetRemainingCount(int remaining)
    {
        _remainingCount = remaining;
        _refreshTimer = 0f;
    }

    private void Update()
    {
        _refreshTimer -= Time.deltaTime;
        if (_refreshTimer > 0f) return;

        _refreshTimer = _refreshInterval;
        RefreshTargets();
    }

    private void RefreshTargets()
    {
        _aliveMonsters.Clear();
        if (_remainingCount > 0 && _remainingCount <= _showThreshold)
        {
            CollectAliveMonsters();
        }

        // 이미 가리키던 몬스터는 같은 표시를 유지해 표시가 몬스터끼리 뒤바뀌지 않게 한다.
        foreach (OffscreenEdgeGlow glow in _glows)
        {
            if (glow == null) continue;

            if (!_aliveMonsters.Remove(glow.Target))
            {
                glow.SetTarget(null);
            }
        }

        foreach (OffscreenEdgeGlow glow in _glows)
        {
            if (glow == null || glow.Target != null) continue;
            if (_aliveMonsters.Count == 0) break;

            glow.SetTarget(_aliveMonsters[0]);
            _aliveMonsters.RemoveAt(0);
        }
    }

    // 활성화된(풀에 반환되지 않은) 몬스터 중 아직 살아 있는 일반 몬스터를 모은다. 수호자는 표시하지 않는다.
    private void CollectAliveMonsters()
    {
        Monster[] monsters = FindObjectsByType<Monster>(FindObjectsSortMode.None);
        foreach (Monster monster in monsters)
        {
            if (monster.CurrentHealth <= 0f) continue;
            if (IsElite(monster)) continue;

            _aliveMonsters.Add(monster.transform);
        }
    }

    // 수호자는 공통 부모가 없어 종류별로 확인한다(ManaGainTarget과 같은 방식).
    // 새 수호자(스테이지 3 거대 뱀 등)가 생기면 여기에 더한다.
    private static bool IsElite(Monster monster)
    {
        return monster is SpiderEliteMonster || monster is SandWormEliteMonster;
    }
}
