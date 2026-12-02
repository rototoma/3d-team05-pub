using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 씬 안의 플레이어에 접근하는 단일 진입점.
/// 몬스터·카메라·UI 등이 플레이어를 직접 찾지 않고 이 매니저를 통해 참조한다.
/// 이동·모드 전환·공격·스탯 등 플레이어 모듈은 만들어지는 대로 이곳에서 노출한다.
/// 씬에 하나만 두며, 씬이 바뀌면 함께 사라진다.
/// </summary>
public class PlayerManager : MonoBehaviour
{
    private const string PlayerTag = "Player";

    [SerializeField] private Transform _player;

    [Header("Death")]
    [SerializeField] private string _titleSceneName = "TitleScene";
    [SerializeField] private float _runEndDelay = 2f;
    [Tooltip("영구 강화를 고르고 선택 연출이 끝난 뒤 타이틀로 넘어가기까지 기다리는 시간(초). 효과음·연출 여운이 끊기지 않게 한다")]
    [SerializeField] private float _titleReturnDelay = 1f;
    [SerializeField] private UI_EnhancementPanel _enhancePanel;

    private Coroutine _runEndRoutine;
    private Coroutine _titleReturnRoutine;
    private bool _isRunEnded;

    private readonly Dictionary<PlayerSkillType, Coroutine> _cooldowns = new Dictionary<PlayerSkillType, Coroutine>();
    // 스킬별 남은 쿨타임(초). GetCooldownRemaining으로 읽는다. 씬을 넘어가면 이어 가지 않는다.
    private readonly Dictionary<PlayerSkillType, float> _cooldownRemaining = new Dictionary<PlayerSkillType, float>();
    private int _pendingAugmentations;
    private bool _isSelectingAugmentation;
    // 컷씬 등 외부에서 StopPlayerInput으로 입력을 막았으면 true. ResumePlayerInput으로 푼다.
    private bool _isInputStopped;
    // 게임 중 설정 창(ESC)이 열려 있으면 true. SetMenuOpen으로 바꾼다.
    private bool _isMenuOpen;
    // 낙하 리스폰 연출이 끝나는 시각(Time.time). 이 시각 전까지 입력을 막는다. 일시정지 중에는 시간이 흐르지 않는다.
    private float _respawnInputBlockEndTime;

    private static PlayerManager _instance;
    public static PlayerManager Instance => _instance;

    public Transform Player => _player;

    /// <summary>플레이어가 죽어 런이 끝났으면 true. 몬스터가 추적·공격을 멈출 때 읽는다.</summary>
    public bool IsPlayerDead => _isRunEnded;

    /// <summary>
    /// 플레이어 조작 입력(이동·공격·스킬·회피·모드 전환·시점)을 무시해야 하면 true.
    /// 증강을 고르는 동안, 사망으로 런이 끝난 뒤, StopPlayerInput으로 막은 동안(컷씬 등), 낙하 리스폰 연출 중,
    /// 게임 중 설정 창(ESC)이 열린 동안이 해당한다.
    /// </summary>
    public static bool IsInputBlocked =>
        _instance != null
        && (_instance._isSelectingAugmentation
            || _instance._isRunEnded
            || _instance._isInputStopped
            || Time.time < _instance._respawnInputBlockEndTime
            || _instance._isMenuOpen
            || SceneFader.IsTransitioning);

    /// <summary>게임 중 설정 창(ESC)이 열리고 닫힐 때 UI_GameSettingsPopup이 부른다. 열려 있는 동안 플레이어 입력을 막는다.</summary>
    public void SetMenuOpen(bool isOpen)
    {
        _isMenuOpen = isOpen;
    }

    public void StopPlayerInput()
    {
        _isInputStopped = true;
    }

    public void StopPlayerForCutscene()
    {
        StopPlayerInput();
        InterruptPlayerActions();
    }

    /// <summary>
    /// 낙하 리스폰 연출을 시작한다. 진행 중인 동작을 끊고 일어서는 애니메이션을 재생하며,
    /// inputBlockDuration초 동안 플레이어 입력을 막는다. 런이 끝났으면(사망) 아무것도 하지 않는다.
    /// </summary>
    public void StartRespawn(float inputBlockDuration)
    {
        if (_isRunEnded || _player == null) return;

        InterruptPlayerActions();
        _respawnInputBlockEndTime = Mathf.Max(_respawnInputBlockEndTime, Time.time + inputBlockDuration);

        if (_player.TryGetComponent(out PlayerController controller))
        {
            controller.PlayRespawn();
        }
    }

    // 진행 중인 스킬·이동을 모두 끊고 애니메이터를 모드별 Idle로 되돌린다.
    private void InterruptPlayerActions()
    {
        // 사망 모션(Die)을 Idle로 덮어쓰지 않는다.
        if (_isRunEnded || _player == null) return;

        // 몸을 직접 움직이거나 숨기는 스킬부터 끝내 이동 잠금·렌더러·카메라 대상을 원래대로 돌린 뒤, 마지막에 애니메이터를 Idle로 맞춘다.
        if (_player.TryGetComponent(out DarkUltimateAttack darkUltimate))
        {
            darkUltimate.Interrupt();
        }

        if (_player.TryGetComponent(out DarkStrongAttack darkStrong))
        {
            darkStrong.Interrupt();
        }

        if (_player.TryGetComponent(out PlayerDodge dodge))
        {
            dodge.Interrupt();
        }

        if (_player.TryGetComponent(out LightStrongAttack lightStrong))
        {
            lightStrong.Cancel();
        }

        if (_player.TryGetComponent(out LightOrbitalBeam orbitalBeam))
        {
            orbitalBeam.Interrupt();
        }

        if (_player.TryGetComponent(out DarkBasicAttack darkBasic))
        {
            darkBasic.Interrupt();
        }

        if (_player.TryGetComponent(out PlayerMovement movement))
        {
            movement.Interrupt();
        }

        if (_player.TryGetComponent(out PlayerController controller))
        {
            controller.ResetToIdle();
        }
    }

    public void ResumePlayerInput()
    {
        _isInputStopped = false;

        // 컷씬 동안 미뤄 둔 증강 선택이 있으면 이제 띄운다. (컷씬은 HUD를 되돌린 뒤 이 함수를 부른다)
        ShowNextAugmentation();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning("중복 PlayerManager가 있습니다.");
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    // 모든 컴포넌트의 Awake(기본값 초기화)가 끝난 뒤 이전 씬에서 넘겨받은 상태를 덮어쓴다.
    private void Start()
    {
        RestoreRunState();
    }

    /// <summary>쿨타임이 돌고 있으면 남은 시간(초), 아니면 0</summary>
    public float GetCooldownRemaining(PlayerSkillType skillType)
    {
        return _cooldownRemaining.TryGetValue(skillType, out float remaining) ? remaining : 0f;
    }

    public void SaveRunState()
    {
        var snapshot = new PlayerRunSnapshot();

        PlayerStatus status = _player.GetComponent<PlayerStatus>();
        if (status != null)
        {
            snapshot.Level = status.Level;
            snapshot.CurrentExp = status.CurrentExp;
            snapshot.CurrentHp = status.CurrentHp;
            // 마나는 담지 않는다. 다음 씬의 PlayerStatus가 Awake에서 가득 채운다(보스 스테이지 진입 = 웨이브 시작과 같이 취급).

            if (status.Augmentation != null)
            {
                snapshot.Augmentations.AddRange(status.Augmentation.Stacks);
            }
        }

        PlayerModeController mode = _player.GetComponent<PlayerModeController>();
        if (mode != null)
        {
            snapshot.Mode = mode.CurrentMode;
        }

        // 스킬 쿨타임과 회피 충전은 담지 않는다. 스테이지가 바뀌면 한 번도 쓰지 않은 상태(쿨타임 없음, 충전 가득)로 시작한다.

        PlayerRunSnapshot.Saved = snapshot;
    }

    // 저장된 상태가 있으면 한 번 복원하고 비운다. 순서가 중요하다.
    // 모드(전환 증강이 발동하지 않도록 증강보다 먼저) → 증강(최대 체력에 반영) → 체력·레벨
    private void RestoreRunState()
    {
        PlayerRunSnapshot snapshot = PlayerRunSnapshot.Saved;
        if (snapshot == null || _player == null) return;

        PlayerRunSnapshot.Saved = null;

        PlayerModeController mode = _player.GetComponent<PlayerModeController>();
        if (mode != null)
        {
            mode.RestoreMode(snapshot.Mode);
        }

        PlayerStatus status = _player.GetComponent<PlayerStatus>();
        if (status != null)
        {
            if (status.Augmentation != null)
            {
                status.Augmentation.Restore(snapshot.Augmentations);
            }

            status.RestoreProgress(snapshot.Level, snapshot.CurrentExp, snapshot.CurrentHp);
        }

        if (UIManager.Instance != null)
        {
            foreach (KeyValuePair<AugmentationDataSO, int> pair in snapshot.Augmentations)
            {
                UIManager.Instance.OnAugmentationRestored(pair.Key, pair.Value);
            }
        }

        Debug.Log(
            $"[{nameof(PlayerManager)}] 이전 씬의 런 상태를 복원했습니다. 레벨 {snapshot.Level}, 체력 {snapshot.CurrentHp}, 증강 {snapshot.Augmentations.Count}종");
    }

    /// <summary>PlayerStatus가 체력이 바뀐 직후 현재 체력과 최대 체력과 함께 호출한다.</summary>
    public void OnHpChanged(float currentHp, float maxHp)
    {
        // UIManager가 없는 씬에서도 동작하도록 확인 후 호출
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnHealthChanged(currentHp, maxHp);
        }
    }

    /// <summary>PlayerStatus가 빛 또는 어둠 마나가 바뀐 직후 그 모드와 현재·최대 마나와 함께 호출한다.</summary>
    public void OnManaChanged(PlayerMode mode, float currentMana, float maxMana)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnManaChanged(mode, currentMana, maxMana);
        }
    }

    /// <summary>마나 부족으로 공격·스킬이 실행되지 않은 순간 해당 속성의 HUD에 알린다.</summary>
    public void OnAttackFailedNoMana(PlayerMode mode)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnAttackFailedNoMana(mode);
        }
    }

    /// <summary>웨이브가 시작될 때 StageManager가 호출한다. 빛·어둠 마나를 가득 채운다.</summary>
    public void OnWaveStarted()
    {
        PlayerStatus status = _player != null ? _player.GetComponent<PlayerStatus>() : null;
        if (status != null)
        {
            status.RefillMana();
        }
    }

    /// <summary>PlayerStatus가 경험치가 바뀐 직후 현재 경험치와 최대 경험치와 함께 호출한다.</summary>
    public void OnExpChanged(float currentExp, float maxExp)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnExpChanged(currentExp, maxExp);
        }
    }

    public void OnLevelChanged(int level)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnLevelChanged(level);
        }
    }

    public void OnLevelUp(int level)
    {
        OnLevelChanged(level);
        _pendingAugmentations++;
        ShowNextAugmentation();
    }

    /// <summary>증강 선택이 끝났을 때 AugmentationManager가 호출한다. 밀린 선택이 있으면 이어서 띄운다.</summary>
    public void OnAugmentationSelected()
    {
        _isSelectingAugmentation = false;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnAugmentationChosen();
        }

        ShowNextAugmentation();
    }

    /// <summary>선택한 증강을 플레이어에게 적용한다. 적용하지 못하면(플레이어가 없거나 최대 중첩) false.</summary>
    public bool ApplyAugmentation(AugmentationDataSO augmentation)
    {
        PlayerStatus status = _player != null ? _player.GetComponent<PlayerStatus>() : null;
        if (status == null || status.Augmentation == null)
        {
            Debug.LogError($"[{nameof(PlayerManager)}] 플레이어의 {nameof(PlayerStatus)}를 찾지 못해 증강을 적용할 수 없습니다.", this);
            return false;
        }

        return status.Augmentation.Acquire(augmentation);
    }

    private void ShowNextAugmentation()
    {
        // 컷씬(StopPlayerInput) 중에는 보드를 열지 않고 쌓아 둔다. 컷씬이 증강 보드가 든 HUD를 숨기므로
        // 여기서 열면 보이지 않는 보드가 게임 시간을 멈춰 컷씬이 멈춘 것처럼 보인다. ResumePlayerInput에서 이어서 띄운다.
        if (_isInputStopped) return;

        while (!_isSelectingAugmentation && _pendingAugmentations > 0)
        {
            _pendingAugmentations--;

            // 보드를 열 수 없으면(남은 증강이 없거나 UI가 없으면) 그 선택은 건너뛴다.
            if (UIManager.Instance != null && UIManager.Instance.OnPlayerLevelUp())
            {
                _isSelectingAugmentation = true;
            }
        }
    }

    public void StartCooldown(SkillCooldownInfo info, Action onFinished = null, Func<int> getCharges = null)
    {
        if (_cooldowns.TryGetValue(info.SkillType, out Coroutine running) && running != null)
        {
            StopCoroutine(running);
        }

        _cooldowns[info.SkillType] = StartCoroutine(CooldownRoutine(info, onFinished, getCharges));
    }

    public bool ReduceCooldown(PlayerSkillType skillType, float seconds)
    {
        if (seconds <= 0f || !_cooldownRemaining.TryGetValue(skillType, out float remaining))
        {
            return false;
        }

        _cooldownRemaining[skillType] = Mathf.Max(0f, remaining - seconds);
        return true;
    }

    private IEnumerator CooldownRoutine(SkillCooldownInfo info, Action onFinished, Func<int> getCharges)
    {
        float remaining = info.Remaining;
        while (remaining > 0f)
        {
            _cooldownRemaining[info.SkillType] = remaining;
            yield return null;

            // ReduceCooldown이 남은 시간을 줄였을 수 있으므로 저장된 값에서 뺀다.
            remaining = _cooldownRemaining.TryGetValue(info.SkillType, out float stored) ? stored : remaining;
            remaining -= Time.deltaTime;
        }

        _cooldowns.Remove(info.SkillType);
        _cooldownRemaining.Remove(info.SkillType);
        onFinished?.Invoke();
    }

    public void OnUltimateUsed(PlayerMode mode, float cooldown)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnUltimateUsed(mode, cooldown);
        }
    }

    /// <summary>
    /// 돌고 있는 궁극기(Q) 쿨타임이 seconds만큼 줄어든 순간 호출한다(증강 "폭풍 난무").
    /// 액션바가 세는 남은 시간도 같이 줄인다.
    /// </summary>
    public void OnUltimateCooldownReduced(PlayerMode mode, float seconds)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnUltimateCooldownReduced(mode, seconds);
        }
    }

    /// <summary>
    /// 회피를 써서 충전 횟수가 줄어든 순간 PlayerDodge가 호출한다.
    /// charges는 남은 충전 횟수, rechargeTime은 한 칸 충전 시간(초). 액션바가 충전 진행을 직접 센다.
    /// </summary>
    public void OnDodgeUsed(int charges, int maxCharges, float rechargeTime)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnDodgeUsed(charges, maxCharges, rechargeTime);
        }
    }

    /// <summary>PlayerModeController가 빛·어둠 모드를 바꾼 직후 새 모드와 함께 호출한다.</summary>
    public void OnModeChanged(PlayerMode mode)
    {
        // UIManager가 없는 씬에서도 동작하도록 확인 후 호출
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnPlayerModeChanged(mode);
        }
    }

    /// <summary>PlayerStatus가 체력이 0이 된 순간 한 번 호출한다.</summary>
    public void OnDied()
    {
        Debug.Log("플레이어 사망");
        _isRunEnded = true;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnPlayerDeathStarted();
        }

        if (_runEndRoutine == null)
        {
            _runEndRoutine = StartCoroutine(RunEndRoutine());
        }
    }

    // 사망 후 잠시 기다렸다가 영구 강화 화면을 띄우고, 고르면 타이틀 씬으로 돌아간다.
    // 화면을 띄울 수 없으면(패널이 없거나 모든 선택지가 최대 단계) 바로 돌아간다.
    // 게임 시간이 멈춰 있어도 흐르도록 실제 시간으로 센다.
    private IEnumerator RunEndRoutine()
    {
        yield return new WaitForSecondsRealtime(_runEndDelay);

        // 카드를 마우스로 누를 수 있게 커서를 풀고, 고르는 동안 게임을 멈춘다.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        TimeScaleManager.Pause(this, "런 종료 영구 강화 선택");

        // 화면을 띄웠으면 고를 때까지 기다린다. 고르면 UIManager가 OnEnhancementSelected를 부른다
        if (UIManager.Instance != null && UIManager.Instance.OnPlayerDied()) yield break;

        // UIManager가 없는 씬이거나 화면을 띄울 수 없으면 바로 타이틀로 돌아간다
        ReturnToTitle();
    }

    public void OnEnhancementSelected(MetaUpgradeType type)
    {
        Debug.Log($"영구 강화 선택: {type}");

        // 선택 효과음과 연출의 여운이 끝나도록 조금 기다렸다가 타이틀로 넘어간다. 두 번 불려도 한 번만 넘어간다.
        if (_titleReturnRoutine == null)
        {
            _titleReturnRoutine = StartCoroutine(ReturnToTitleAfterDelay());
        }
    }

    // 게임 시간이 멈춰 있으므로 실제 시간으로 기다린다.
    private IEnumerator ReturnToTitleAfterDelay()
    {
        if (_titleReturnDelay > 0f) yield return new WaitForSecondsRealtime(_titleReturnDelay);

        ReturnToTitle();
    }

    /// <summary>
    /// 게임 중 설정 창(ESC)의 "타이틀로"에서 확인했을 때. 이번 런을 포기하고 바로 타이틀로 돌아간다.
    /// 사망 후 돌아갈 때와 같이 이번 런의 상태(레벨·증강 등)는 다음 런에 넘어가지 않는다. 영구 강화는 그대로 남는다.
    /// </summary>
    public void AbandonRunToTitle()
    {
        ReturnToTitle();
    }

    private void ReturnToTitle()
    {
        // 런이 끝났으므로 다음 런에 이번 런의 상태가 넘어가지 않게 한다.
        PlayerRunSnapshot.Saved = null;
        // 화면이 다 어두워질 때까지는 멈춘 상태를 유지하고, 씬을 불러오기 직전에
        // 다음 씬이 멈추거나 느려진 채 시작하지 않도록 모든 시간 배율 요청을 해제한다.
        SceneFader.LoadScene(_titleSceneName, TimeScaleManager.ReleaseAll);
    }
}
