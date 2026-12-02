using UnityEngine;

/// <summary>
/// 보스 소환 패턴(BossSummonPattern)의 소환 알림을 받아 소환 연출을 재생한다.
/// SummonStarted: 마법진이 나타나고(Intro), 마법진과 회오리가 계속 회전한다(Loop).
/// MonsterSpawned: 몬스터가 소환된 위치에 등장 이펙트(1회)를 남긴다. Monster Spawn Effect Prefab이 비어 있으면 생략한다.
/// SummonEnded: 회오리는 방출만 멈춰 자연스럽게 사라지고, 마법진은 같은 각도에서 이어받아 디졸브로 사라지며 스모크가 터진다(Outro).
/// 그로기·사망으로 패턴이 취소돼도 패턴이 SummonEnded를 알리므로 따로 구독하지 않는다.
///
/// 마법진 프리팹은 Intro / Loop/Core / Loop/Ambient / Outro 계층이어야 하고(SummonVFX.prefab),
/// Loop/Core와 Outro/Core의 마법진은 이름이 같아야 회전 각도를 이어받는다.
/// 마법진은 Awake에서 앵커 아래에 한 번만 만들어 두고 재생·정지만 한다.
/// 등장 이펙트는 보스를 따라 움직이지 않도록 씬 루트에 만들고, 정한 시간이 지나면 파괴한다.
/// 등장 이펙트는 몬스터가 생성되는 순간에 재생되므로, 몬스터보다 먼저 열리는 연출(포탈 등)에는 맞지 않는다.
/// </summary>
public class BossSummonVFX : MonoBehaviour
{
    private const string IntroPath = "Intro";               // 프리팹 안의 그룹 경로
    private const string IntroCorePath = "Intro/Core";
    private const string LoopCorePath = "Loop/Core";
    private const string LoopAmbientPath = "Loop/Ambient";
    private const string OutroPath = "Outro";
    private const string OutroCorePath = "Outro/Core";

    [Header("Patterns")]
    [Tooltip("소환 알림을 구독할 패턴들이 있는 오브젝트. 비워 두면 보스(BossController) 아래 전체에서 찾는다")]
    [SerializeField] private Transform _patternRoot;

    [Header("Magic Circle")]
    [Tooltip("소환 마법진 이펙트 프리팹 (SummonVFX.prefab)")]
    [SerializeField] private GameObject _effectPrefab;
    [Tooltip("마법진을 붙일 위치. 비어 있으면 이 오브젝트에 붙인다")]
    [SerializeField] private Transform _effectAnchor;
    [Tooltip("마법진 전체 배율. 파티클 Scaling Mode가 Hierarchy라 루트 스케일이 전체에 적용된다")]
    [Min(0.01f)]
    [SerializeField] private float _effectScale = 1f;

    [Header("Monster Spawn Effect")]
    [Tooltip("몬스터가 소환된 위치에 한 번 남기는 이펙트 프리팹. 비워 두면 재생하지 않는다")]
    [SerializeField] private GameObject _monsterSpawnEffectPrefab;
    [Tooltip("생성한 등장 이펙트를 파괴하기까지의 시간(초). 이펙트 재생 시간보다 길게 잡는다")]
    [Min(0f)]
    [SerializeField] private float _monsterSpawnEffectLifetime = 3f;

    private static readonly ParticleSystem.Particle[] ParticleBuffer = new ParticleSystem.Particle[1];

    private BossSummonPattern[] _summonPatterns;

    private ParticleSystem[] _introParticles;
    private ParticleSystem[] _loopCoreParticles;
    private ParticleSystem[] _loopAmbientParticles;
    private ParticleSystem[] _outroParticles;
    private ParticleSystem[] _introCoreSystems;     // 회전 각도를 넘겨줄 마법진 (Intro 도중 끝날 때)
    private ParticleSystem[] _outroCoreSystems;     // 회전 각도를 이어받을 마법진

    private bool _isPlaying;    // 시작 연출을 재생한 뒤 종료 연출을 아직 재생하지 않았으면 true

    private void Awake()
    {
        BossController boss = GetComponentInParent<BossController>();
        if (boss == null || _effectPrefab == null)
        {
            Debug.LogError($"[{nameof(BossSummonVFX)}] BossController를 찾을 수 없거나 Effect Prefab이 비어 있습니다. 소환 연출이 재생되지 않습니다.", this);
            enabled = false;
            return;
        }

        Transform patternRoot = _patternRoot != null ? _patternRoot : boss.transform;
        _summonPatterns = patternRoot.GetComponentsInChildren<BossSummonPattern>(true);
        if (_summonPatterns.Length == 0)
        {
            Debug.LogWarning($"[{nameof(BossSummonVFX)}] {patternRoot.name} 아래에 BossSummonPattern이 없어 소환 연출을 재생하지 않습니다.", this);
        }

        CreateMagicCircle();
    }

    private void OnEnable()
    {
        if (_summonPatterns == null) return;

        foreach (BossSummonPattern pattern in _summonPatterns)
        {
            pattern.SummonStarted += HandleSummonStarted;
            pattern.MonsterSpawned += HandleMonsterSpawned;
            pattern.SummonEnded += HandleSummonEnded;
        }
    }

    private void OnDisable()
    {
        if (_summonPatterns != null)
        {
            foreach (BossSummonPattern pattern in _summonPatterns)
            {
                pattern.SummonStarted -= HandleSummonStarted;
                pattern.MonsterSpawned -= HandleMonsterSpawned;
                pattern.SummonEnded -= HandleSummonEnded;
            }
        }

        StopAll(ParticleSystemStopBehavior.StopEmittingAndClear);
        _isPlaying = false;
    }

    // 마법진이 나타난 뒤 마법진과 회오리가 계속 회전한다. SummonEnded가 올 때까지 유지된다
    private void HandleSummonStarted()
    {
        // 이전 소환의 종료 연출이 남아 있으면 지우고 처음부터 다시 재생한다
        StopAll(ParticleSystemStopBehavior.StopEmittingAndClear);
        Play(_introParticles);
        Play(_loopCoreParticles);
        Play(_loopAmbientParticles);
        _isPlaying = true;
    }

    private void HandleMonsterSpawned(Vector3 position)
    {
        if (_monsterSpawnEffectPrefab == null) return;

        ObjectSpawnManager.SpawnVfx(_monsterSpawnEffectPrefab, position, _monsterSpawnEffectPrefab.transform.rotation, _monsterSpawnEffectLifetime);
    }

    // 회오리는 방출만 멈추고, 마법진은 지금 각도 그대로 디졸브로 사라지며 스모크가 터진다
    private void HandleSummonEnded()
    {
        if (!_isPlaying) return;

        // 마법진을 지우기 전에 지금 회전 각도를 종료 마법진에 넘겨, 바뀌는 순간 각도가 튀지 않게 한다
        foreach (ParticleSystem outroCore in _outroCoreSystems)
        {
            if (outroCore != null && TryGetCurrentRotation(outroCore.name, out float rotation))
            {
                ParticleSystem.MainModule main = outroCore.main;
                main.startRotation = rotation * Mathf.Deg2Rad;
            }
        }

        Stop(_loopAmbientParticles, ParticleSystemStopBehavior.StopEmitting);
        Stop(_introParticles, ParticleSystemStopBehavior.StopEmittingAndClear);
        Stop(_loopCoreParticles, ParticleSystemStopBehavior.StopEmittingAndClear);
        Play(_outroParticles);
        _isPlaying = false;
    }

    // 마법진 프리팹을 앵커 아래 원점에 만들고 그룹별 파티클을 모은 뒤 바로 멈춘다 (프리팹의 Play On Awake로 미리 재생되지 않도록)
    private void CreateMagicCircle()
    {
        Transform anchor = _effectAnchor != null ? _effectAnchor : transform;
        GameObject instance = Instantiate(_effectPrefab, anchor);
        instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        instance.transform.localScale = Vector3.one * _effectScale;
        Transform root = instance.transform;

        _introParticles = GetParticles(root, IntroPath);
        _loopCoreParticles = GetParticles(root, LoopCorePath);
        _loopAmbientParticles = GetParticles(root, LoopAmbientPath);
        _outroParticles = GetParticles(root, OutroPath);
        _introCoreSystems = GetChildSystems(root, IntroCorePath);
        _outroCoreSystems = GetChildSystems(root, OutroCorePath);

        StopAll(ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // 지금 보이는 마법진의 회전 각도(도). 유지 중이면 Loop, 나타나는 도중이면 Intro 마법진에서 읽는다
    private bool TryGetCurrentRotation(string coreName, out float rotation)
    {
        return TryGetRotation(_loopCoreParticles, coreName, out rotation)
            || TryGetRotation(_introCoreSystems, coreName, out rotation);
    }

    private static bool TryGetRotation(ParticleSystem[] systems, string coreName, out float rotation)
    {
        rotation = 0f;
        foreach (ParticleSystem system in systems)
        {
            if (system == null || system.name != coreName || system.GetParticles(ParticleBuffer) == 0) continue;

            rotation = ParticleBuffer[0].rotation;
            return true;
        }

        return false;
    }

    private void StopAll(ParticleSystemStopBehavior stopBehavior)
    {
        Stop(_introParticles, stopBehavior);
        Stop(_loopCoreParticles, stopBehavior);
        Stop(_loopAmbientParticles, stopBehavior);
        Stop(_outroParticles, stopBehavior);
    }

    // 그룹 아래의 파티클 전체 (그룹 자신 포함)
    private ParticleSystem[] GetParticles(Transform root, string path)
    {
        Transform group = root.Find(path);
        if (group != null) return group.GetComponentsInChildren<ParticleSystem>(true);

        Debug.LogError($"[{nameof(BossSummonVFX)}] 이펙트 프리팹에 {path} 그룹이 없습니다.", this);
        return new ParticleSystem[0];
    }

    // 그룹 바로 아래의 파티클 (마법진 한 장씩)
    private ParticleSystem[] GetChildSystems(Transform root, string path)
    {
        Transform group = root.Find(path);
        if (group == null)
        {
            Debug.LogError($"[{nameof(BossSummonVFX)}] 이펙트 프리팹에 {path} 그룹이 없습니다.", this);
            return new ParticleSystem[0];
        }

        var systems = new ParticleSystem[group.childCount];
        for (int i = 0; i < group.childCount; i++)
        {
            systems[i] = group.GetChild(i).GetComponent<ParticleSystem>();
        }

        return systems;
    }

    // 계층 구조와 상관없이 모든 파티클을 직접 재생한다
    private static void Play(ParticleSystem[] particles)
    {
        if (particles == null) return;

        foreach (ParticleSystem particle in particles)
        {
            if (particle != null)
            {
                particle.Play(false);
            }
        }
    }

    private static void Stop(ParticleSystem[] particles, ParticleSystemStopBehavior stopBehavior)
    {
        if (particles == null) return;

        foreach (ParticleSystem particle in particles)
        {
            if (particle != null)
            {
                particle.Stop(false, stopBehavior);
            }
        }
    }
}
