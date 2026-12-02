using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 튜토리얼 씬의 진행을 맡는다. 단계(TutorialStep)를 순서대로 시작하고, 완료 조건을 채우면 다음 단계로 넘긴다.
/// 조건은 기존 이벤트를 듣고 센다: 모드 전환(PlayerModeController.ModeChanged), 증강 선택(PlayerAugmentation.Acquired),
/// 구역 진입(TutorialTriggerZone).
/// 플레이어·몬스터 코드를 고치지 않도록, 스킬 사용과 기본 공격 마나 충전은 TutorialPlayerWatcher가,
/// 몬스터 처치는 이 클래스가 공개 상태(Monster.State가 DeadState인지)를 매 프레임 읽어 판정한다.
/// 튜토리얼에서는 죽지 않게 체력을 최소치 아래로 떨어뜨리지 않는다. 끝나면 런 상태를 버리고 다음 씬으로 넘어가므로
/// 튜토리얼에서 오른 레벨·증강은 본 게임에 이어지지 않는다.
/// 씬에는 StageManager를 두지 않는다(웨이브 대신 단계마다 배치한 몬스터를 켠다).
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    [SerializeField] private TutorialStep[] _steps = Array.Empty<TutorialStep>();
    [SerializeField] private TutorialPromptUI _prompt;

    [Header("안전장치")]
    [Tooltip("켜면 피해를 받아도 체력이 Min Hp 아래로 내려가지 않는다(죽지 않는다)")]
    [SerializeField] private bool _preventDeath = true;
    [SerializeField, Min(1f)] private float _minHp = 1f;

    [Header("종료")]
    [Tooltip("튜토리얼을 마치거나 건너뛰면 불러올 씬. Build Profiles의 씬 목록에 있어야 한다")]
    [SerializeField] private string _nextSceneName = "TitleScene";
    [TextArea(1, 2)]
    [SerializeField] private string _completeMessage = "튜토리얼 완료";
    [Tooltip("마지막 단계를 마친 뒤 다음 씬으로 넘어가기까지 기다리는 시간(초, 실제 시간)")]
    [SerializeField, Min(0f)] private float _endDelay = 2f;

    [Header("사운드")]
    [Tooltip("단계를 마칠 때 재생할 효과음 키(SoundLibrarySO). 비우면 재생하지 않는다")]
    [SerializeField] private string _stepCompleteSfxKey;

    private PlayerStatus _status;
    private PlayerModeController _modeController;
    private TutorialPlayerWatcher _watcher;
    private readonly List<TutorialTriggerZone> _zones = new List<TutorialTriggerZone>();
    private readonly HashSet<Monster> _targets = new HashSet<Monster>();

    private int _stepIndex = -1;
    private int _count;
    private int _required;
    private int _levelAtStart;
    // GainMana 단계에서 지금까지 채운 마나. 한 번에 소수로 찰 수 있어 따로 모은다.
    private float _manaGained;
    private float _waitTimer;
    private bool _isCompleting;
    private bool _isFinished;
    private TimeScaleHandle _timeScaleHandle;

    /// <summary>단계가 시작된 직후 (단계 번호 0부터, 단계) 와 함께 호출된다.</summary>
    public event Action<int, TutorialStep> StepStarted;

    /// <summary>단계의 조건을 채운 직후 (단계 번호 0부터, 단계) 와 함께 호출된다.</summary>
    public event Action<int, TutorialStep> StepCompleted;

    public int CurrentStepIndex => _stepIndex;
    public int StepCount => _steps.Length;

    private TutorialStep CurrentStep =>
        _stepIndex >= 0 && _stepIndex < _steps.Length ? _steps[_stepIndex] : null;

    private void Start()
    {
        // 튜토리얼에는 배경음을 쓰지 않는다. SoundManager는 씬을 넘어 살아 있어서
        // 타이틀 배경음이 그대로 이어지므로 여기서 끈다. 다음 스테이지는 StageManager가 자기 배경음을 튼다.
        SoundManager.StopBgm();

        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null)
        {
            Debug.LogError($"[{nameof(TutorialDirector)}] PlayerManager 또는 플레이어가 없어 튜토리얼을 시작할 수 없습니다.", this);
            enabled = false;
            return;
        }

        Transform player = PlayerManager.Instance.Player;
        _status = player.GetComponent<PlayerStatus>();
        _modeController = player.GetComponent<PlayerModeController>();

        _watcher = new TutorialPlayerWatcher(player);
        _watcher.SkillUsed += HandleSkillUsed;
        _watcher.BasicManaGained += HandleManaGained;

        if (_modeController != null)
        {
            _modeController.ModeChanged += HandleModeChanged;
        }

        if (_status != null)
        {
            _status.Damaged += HandleDamaged;
            if (_status.Augmentation != null)
            {
                _status.Augmentation.Acquired += HandleAugmentAcquired;
            }
        }

        // 단계별 몬스터·안내물은 씬에서 보이게 배치해 두고, 시작할 때 첫 단계 것만 남기고 끈다.
        for (int i = 1; i < _steps.Length; i++)
        {
            SetActiveAll(_steps[i].ActivateOnStart, false);
        }

        foreach (TutorialStep step in _steps)
        {
            if (step.Zone != null && !_zones.Contains(step.Zone))
            {
                _zones.Add(step.Zone);
                step.Zone.Entered += HandleZoneEntered;
            }
        }

        BeginStep(0);
    }

    private void OnDestroy()
    {
        if (_watcher != null)
        {
            _watcher.SkillUsed -= HandleSkillUsed;
            _watcher.BasicManaGained -= HandleManaGained;
            _watcher.Dispose();
        }

        if (_modeController != null)
        {
            _modeController.ModeChanged -= HandleModeChanged;
        }

        if (_status != null)
        {
            _status.Damaged -= HandleDamaged;
            if (_status.Augmentation != null)
            {
                _status.Augmentation.Acquired -= HandleAugmentAcquired;
            }
        }

        foreach (TutorialTriggerZone zone in _zones)
        {
            if (zone != null)
            {
                zone.Entered -= HandleZoneEntered;
            }
        }

        ReleaseTimeScale();
    }

    private void Update()
    {
        // 증강 선택 보드·설정 창·컷신처럼 조작할 수 없는 동안에는 안내를 숨겨 다른 화면과 겹치지 않게 한다.
        if (_prompt != null)
        {
            _prompt.SetSuppressed(PlayerManager.IsInputBlocked);
        }

        // 단계가 넘어가는 중에도 매 프레임 읽어 두어야 이전 상태와 비교할 수 있다.
        _watcher?.Tick();

        TutorialStep step = CurrentStep;
        if (step == null || _isCompleting) return;

        switch (step.Goal)
        {
            case TutorialGoalType.Wait:
                _waitTimer -= Time.deltaTime;
                if (_waitTimer <= 0f)
                {
                    CompleteCurrentStep();
                }

                break;

            case TutorialGoalType.KillMonsters:
                CheckTargetDeaths();
                break;

            case TutorialGoalType.LevelUp:
                if (_status != null && _status.Level > _levelAtStart)
                {
                    CompleteCurrentStep();
                }

                break;
        }
    }

    private void BeginStep(int index)
    {
        _stepIndex = index;
        if (_stepIndex >= _steps.Length)
        {
            Finish();
            return;
        }

        TutorialStep step = _steps[_stepIndex];
        _count = 0;
        _manaGained = 0f;
        _isCompleting = false;
        _waitTimer = step.WaitDuration;
        _levelAtStart = _status != null ? _status.Level : 1;

        SetActiveAll(step.ActivateOnStart, true);
        _required = GetRequiredCount(step);

        EmptyMana(step.EmptyManaOnStart);
        // 마나를 비운 변화를 기본 공격 충전으로 착각하지 않도록 기준값을 다시 잡는다.
        _watcher?.ResetManaSample();

        if (step.GrantLevelUpOnStart)
        {
            GrantLevelUp();
        }

        if (step.TimeScale < 1f)
        {
            _timeScaleHandle = TimeScaleManager.Hold(step.TimeScale, this, $"튜토리얼 단계: {step.Name}");
        }

        if (_prompt != null)
        {
            _prompt.Show(step.Prompt, step.KeyHint);
            _prompt.SetProgress(0, _required);
        }

        step.OnStarted.Invoke();
        StepStarted?.Invoke(_stepIndex, step);

        // 시작하자마자 끝나는 경우: 대상을 앞 단계에서 이미 다 처치했거나, 이미 그 모드이거나, 이미 구역 안에 서 있는 경우
        if (step.Goal == TutorialGoalType.KillMonsters && _required == 0)
        {
            CompleteCurrentStep();
        }
        else if (step.Goal == TutorialGoalType.SwitchMode && IsAlreadyInRequiredMode(step.RequiredMode))
        {
            CompleteCurrentStep();
        }
        else if (step.Goal == TutorialGoalType.ReachZone)
        {
            if (step.Zone == null)
            {
                Debug.LogWarning($"[{nameof(TutorialDirector)}] '{step.Name}' 단계에 구역이 연결되지 않아 바로 넘어갑니다.", this);
                CompleteCurrentStep();
            }
            else if (step.Zone.IsPlayerInside)
            {
                AddProgress();
            }
        }
    }

    // KillMonsters는 대상 몬스터를 모아 그 수(또는 지정한 수)를, 나머지는 1 이상의 지정한 수를 돌려준다.
    private int GetRequiredCount(TutorialStep step)
    {
        _targets.Clear();
        if (step.Goal != TutorialGoalType.KillMonsters)
        {
            return step.Goal == TutorialGoalType.ReachZone ? 1 : Mathf.Max(1, step.RequiredCount);
        }

        foreach (Monster monster in step.TargetMonsters)
        {
            if (monster != null)
            {
                _targets.Add(monster);
            }
        }

        if (_targets.Count == 0)
        {
            foreach (GameObject root in step.ActivateOnStart)
            {
                if (root == null) continue;

                foreach (Monster monster in root.GetComponentsInChildren<Monster>(true))
                {
                    _targets.Add(monster);
                }
            }

            if (_targets.Count == 0)
            {
                Debug.LogWarning($"[{nameof(TutorialDirector)}] '{step.Name}' 단계에 처치할 몬스터가 연결되지 않았습니다.", this);
            }
        }

        // 앞 단계에서 이미 처치했거나 파괴된 몬스터는 셀 수 없으므로 뺀다.
        _targets.RemoveWhere(IsDead);

        return step.RequiredCount > 0 ? Mathf.Min(step.RequiredCount, _targets.Count) : _targets.Count;
    }

    private void EmptyMana(TutorialManaTarget target)
    {
        if (_status == null || target == TutorialManaTarget.None) return;

        if (target == TutorialManaTarget.Light || target == TutorialManaTarget.Both)
        {
            _status.ConsumeMana(PlayerMode.Light, _status.GetMaxMana(PlayerMode.Light));
        }

        if (target == TutorialManaTarget.Dark || target == TutorialManaTarget.Both)
        {
            _status.ConsumeMana(PlayerMode.Dark, _status.GetMaxMana(PlayerMode.Dark));
        }
    }

    private void GrantLevelUp()
    {
        if (_status == null || _status.BasicStatus == null) return;

        float needed = _status.BasicStatus.GetNeedExp(_status.Level) - _status.CurrentExp;
        _status.AddExp(Mathf.Max(needed, 0.01f));
    }

    private void AddProgress()
    {
        if (_isCompleting || CurrentStep == null) return;

        _count++;
        if (_prompt != null)
        {
            _prompt.SetProgress(_count, _required);
        }

        if (_count >= _required)
        {
            CompleteCurrentStep();
        }
    }

    /// <summary>
    /// 지금 단계를 끝내고 다음 단계로 넘긴다. Manual 단계를 다른 스크립트가 끝낼 때와, 테스트로 단계를 건너뛸 때 쓴다.
    /// </summary>
    [ContextMenu("지금 단계 끝내기")]
    public void CompleteCurrentStep()
    {
        TutorialStep step = CurrentStep;
        if (step == null || _isCompleting || _isFinished) return;

        _isCompleting = true;
        ReleaseTimeScale();

        if (_prompt != null)
        {
            _prompt.MarkCompleted();
        }

        if (!string.IsNullOrEmpty(_stepCompleteSfxKey))
        {
            SoundManager.PlaySfx(_stepCompleteSfxKey);
        }

        SetActiveAll(step.DeactivateOnComplete, false);
        SetActiveAll(step.ActivateOnComplete, true);
        step.OnCompleted.Invoke();
        StepCompleted?.Invoke(_stepIndex, step);

        StartCoroutine(BeginNextStepAfter(step.CompleteDelay));
    }

    // 증강 선택으로 게임 시간이 멈춰 있어도 넘어가도록 실제 시간으로 기다린다.
    private IEnumerator BeginNextStepAfter(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        BeginStep(_stepIndex + 1);
    }

    /// <summary>튜토리얼을 건너뛴다. 마친 것으로 기록하고 바로 다음 씬으로 넘어간다. 건너뛰기 버튼이 부른다.</summary>
    public void Skip()
    {
        if (_isFinished) return;

        StopAllCoroutines();
        _isFinished = true;
        TutorialProgress.MarkCompleted();
        LoadNextScene();
    }

    private void Finish()
    {
        if (_isFinished) return;

        _isFinished = true;
        TutorialProgress.MarkCompleted();

        if (_prompt != null)
        {
            _prompt.Show(_completeMessage, null);
        }

        StartCoroutine(LoadNextSceneAfter(_endDelay));
    }

    private IEnumerator LoadNextSceneAfter(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        LoadNextScene();
    }

    private void LoadNextScene()
    {
        // 튜토리얼에서 얻은 레벨·증강이 본 게임에 넘어가지 않게 하고, 느려진 시간이 다음 씬에 남지 않게 한다.
        PlayerRunSnapshot.Saved = null;
        TimeScaleManager.ReleaseAll();
        SceneManager.LoadScene(_nextSceneName);
    }

    private void ReleaseTimeScale()
    {
        if (_timeScaleHandle == null) return;

        TimeScaleManager.Release(_timeScaleHandle);
        _timeScaleHandle = null;
    }

    private void HandleZoneEntered(TutorialTriggerZone zone)
    {
        TutorialStep step = CurrentStep;
        if (step != null && step.Goal == TutorialGoalType.ReachZone && step.Zone == zone)
        {
            AddProgress();
        }
    }

    // Any는 "바꿔 보기"를 가르치는 단계이므로 이미 어느 모드든 끝내지 않는다.
    private bool IsAlreadyInRequiredMode(TutorialModeRequirement requirement)
    {
        if (_modeController == null || requirement == TutorialModeRequirement.Any) return false;

        PlayerMode required = requirement == TutorialModeRequirement.Light ? PlayerMode.Light : PlayerMode.Dark;
        return _modeController.CurrentMode == required;
    }

    // 몬스터 코드를 고치지 않도록 공개된 상태만 본다. 체력이 0이 되면 DeadState로 바뀌고(사라진 뒤에도 그대로),
    // 풀로 돌아가거나 파괴되면 참조가 사라진다.
    private static bool IsDead(Monster monster)
    {
        return monster == null || monster.State is DeadState;
    }

    // 처치 단계 동안 매 프레임 대상 몬스터가 죽었는지 확인해 센다.
    private void CheckTargetDeaths()
    {
        int killed = _targets.RemoveWhere(IsDead);
        for (int i = 0; i < killed; i++)
        {
            AddProgress();
        }
    }

    private void HandleModeChanged(PlayerMode mode)
    {
        TutorialStep step = CurrentStep;
        if (step == null || step.Goal != TutorialGoalType.SwitchMode) return;

        bool matches = step.RequiredMode == TutorialModeRequirement.Any
                       || (step.RequiredMode == TutorialModeRequirement.Light && mode == PlayerMode.Light)
                       || (step.RequiredMode == TutorialModeRequirement.Dark && mode == PlayerMode.Dark);
        if (matches)
        {
            AddProgress();
        }
    }

    private void HandleSkillUsed(PlayerSkillType skillType)
    {
        TutorialStep step = CurrentStep;
        if (step == null || step.Goal != TutorialGoalType.UseSkill) return;

        if (Array.IndexOf(step.Skills, skillType) >= 0)
        {
            AddProgress();
        }
    }

    private void HandleManaGained(PlayerSkillType skillType, PlayerMode mode, float amount)
    {
        TutorialStep step = CurrentStep;
        if (step == null || step.Goal != TutorialGoalType.GainMana || _isCompleting) return;
        if (Array.IndexOf(step.Skills, skillType) < 0) return;

        _manaGained += amount;
        _count = Mathf.FloorToInt(_manaGained);
        if (_prompt != null)
        {
            _prompt.SetProgress(_count, _required);
        }

        if (_count >= _required)
        {
            CompleteCurrentStep();
        }
    }

    private void HandleAugmentAcquired(AugmentationDataSO augmentation, int stacks)
    {
        TutorialStep step = CurrentStep;
        if (step != null && step.Goal == TutorialGoalType.AcquireAugment)
        {
            AddProgress();
        }
    }

    // PlayerStatus는 Damaged를 알린 뒤에 체력이 0인지 보고 사망을 처리한다.
    // 그래서 여기서 체력을 최소치로 되돌리면 사망으로 이어지지 않는다.
    private void HandleDamaged(DamageInfo damageInfo)
    {
        if (!_preventDeath || _status == null) return;

        if (_status.CurrentHp < _minHp)
        {
            _status.Heal(_minHp - _status.CurrentHp);
        }
    }

    private static void SetActiveAll(GameObject[] objects, bool isActive)
    {
        if (objects == null) return;

        foreach (GameObject target in objects)
        {
            if (target != null)
            {
                target.SetActive(isActive);
            }
        }
    }
}
