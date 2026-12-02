using UnityEngine;

public class UIManager : MonoBehaviour
{
    private static UIManager _instance;
    public static UIManager Instance => _instance;

    [SerializeField] private AugmentationManager _augmentationManager;
    [SerializeField] private UI_PlayerStatus _playerStatus;
    [SerializeField] private UI_ActionBar _actionBar;
    [SerializeField] private UI_RemainingMonster _remainingMonster;
    [SerializeField] private UI_StageAnnounce _stageAnnounce;
    [SerializeField] private UI_InteractPrompt _interactPrompt;
    [SerializeField] private UI_DeathEnhancementBoard _deathEnhancementBoard;
    [SerializeField] private UI_CrosshairManaGauge _manaGauge;
    [Tooltip("선조 기사 나레이션. 비워 두면 씬에서 찾는다(꺼져 있어도 찾는다).")]
    [SerializeField] private UI_AncestralNarration _ancestralNarration;

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        if (_ancestralNarration == null)
        {
            _ancestralNarration = FindAnyObjectByType<UI_AncestralNarration>(FindObjectsInactive.Include);
        }

        if (_augmentationManager == null)
        {
            Debug.LogError($"[{nameof(UIManager)}] {nameof(_augmentationManager)}가 할당되지 않았습니다.", this);
        }

        if (_deathEnhancementBoard != null) _deathEnhancementBoard.SelectionFinished += HandleDeathEnhancementFinished;
    }

    private void OnDestroy()
    {
        if (_deathEnhancementBoard != null) _deathEnhancementBoard.SelectionFinished -= HandleDeathEnhancementFinished;
    }

    /// 레벨업 증강 보드를 연다. 열지 못하면 false.
    public bool OnPlayerLevelUp()
    {
        if (_augmentationManager == null)
        {
            Debug.LogError($"[{nameof(UIManager)}] {nameof(_augmentationManager)}가 없어 증강 보드를 열 수 없습니다.", this);
            return false;
        }

        return _augmentationManager.ShowAugmentationBoard();
    }

    /// 플레이어가 사망해 런이 끝난 순간. 영구 강화 카드(체력·공격력·이동속도)를 띄운다.
    /// 카드를 고르면 보드가 단계를 올려 저장하고, 선택 연출(약 0.5초)이 끝난 뒤 고른 강화 종류를 PlayerManager.OnEnhancementSelected로 넘긴다.
    /// 띄우지 못하면(참조 없음, 모두 최대 단계) false를 돌려주므로 부르는 쪽이 바로 타이틀로 넘어가면 된다.
    /// 카드를 마우스로 고를 수 있게 커서를 푸는 일과 시간 정지는 부르는 쪽이 정한다. 화면은 시간이 멈춰도 움직인다.
    public bool OnPlayerDied()
    {
        if (_deathEnhancementBoard == null)
        {
            Debug.LogError($"[{nameof(UIManager)}] {nameof(_deathEnhancementBoard)}가 없어 영구 강화 화면을 열 수 없습니다.", this);
            return false;
        }

        return _deathEnhancementBoard.Show();
    }

    // 영구 강화를 고르고 연출이 끝난 순간. 화면은 검게 덮인 채로 두고, 고른 강화 종류를 PlayerManager에 넘긴다.
    // PlayerManager가 없는 씬(UI 테스트 씬)에서는 화면만 닫는다.
    private void HandleDeathEnhancementFinished(MetaUpgradeType type)
    {
        if (PlayerManager.Instance == null)
        {
            Debug.LogWarning($"[{nameof(UIManager)}] {nameof(PlayerManager)}가 없어 영구 강화({type})를 넘기지 않고 화면을 닫습니다.",
                this);
            _deathEnhancementBoard.Hide();
            return;
        }

        PlayerManager.Instance.OnEnhancementSelected(type);
    }

    /// 씬을 넘어온 뒤(보스 스테이지 진입) 이미 가진 증강을 HUD 보유 목록에 되돌린다.
    public void OnAugmentationRestored(AugmentationDataSO augmentation, int count)
    {
        if (_augmentationManager != null) _augmentationManager.RestoreOwned(augmentation, count);
    }

    public void OnHealthChanged(float currentHp, float maxHp)
    {
        _playerStatus.SetHpBar(currentHp, maxHp);
        if (_ancestralNarration != null) _ancestralNarration.OnHealthChanged(currentHp, maxHp);
    }

    /// 포탈이 생긴 순간. stage는 포탈이 생긴 스테이지 번호(1부터). 선조 기사 나레이션은 스테이지 1에서만 재생한다.
    public void OnPortalSpawned(int stage)
    {
        if (_ancestralNarration != null) _ancestralNarration.OnPortalOpened(stage);
    }

    /// 플레이어가 죽은 순간(체력 0). 영구 강화 화면(OnPlayerDied)보다 먼저, 죽자마자 부른다. 선조 기사 나레이션을 재생한다.
    public void OnPlayerDeathStarted()
    {
        if (_ancestralNarration != null) _ancestralNarration.OnPlayerDied();
    }

    /// 증강을 고르고 선택이 끝난 순간. 런의 첫 증강이면 선조 기사 나레이션을 재생한다.
    public void OnAugmentationChosen()
    {
        if (_ancestralNarration != null) _ancestralNarration.OnAugmentationChosen();
    }

    /// 몬스터에게 빛 스택이 쌓인 순간. 런에서 처음이면 선조 기사 나레이션을 재생한다.
    public void OnMonsterLightStacked()
    {
        if (_ancestralNarration != null) _ancestralNarration.OnLightStackApplied();
    }

    public void OnExpChanged(float currentExp, float maxExp)
    {
        _playerStatus.SetExpBar(currentExp, maxExp);
    }

    public void OnLevelChanged(int level)
    {
        _playerStatus.SetLevel(level);
    }

    /// 돌고 있는 궁극기(Q) 쿨타임이 seconds만큼 줄어든 순간(증강 "폭풍 난무").
    public void OnUltimateCooldownReduced(PlayerMode mode, float seconds)
    {
        if (_actionBar != null) _actionBar.ReduceUltimateCooldown(mode, seconds);
    }


    // 플레이어가 스킬을 쓰거나 모드를 바꾼 순간 한 번 호출한다. 남은 시간과 충전 진행은 액션바가 직접 센다.

    /// 모드를 바꾼 순간. (PlayerModeController.SwitchMode)
    public void OnPlayerModeChanged(PlayerMode mode)
    {
        if (_playerStatus != null) _playerStatus.SetMode(mode);
        if (_actionBar != null) _actionBar.SetMode(mode);
        if (_manaGauge != null) _manaGauge.SetMode(mode);
    }

    /// 빛 또는 어둠 마나가 바뀐 순간. 조준점 좌우 마나 게이지에 반영한다. 줄어든 만큼은 게이지가 흰 잔상으로 잠깐 보여 준다.
    /// (PlayerManager.OnManaChanged)
    public void OnManaChanged(PlayerMode mode, float currentMana, float maxMana)
    {
        if (_manaGauge != null) _manaGauge.SetMana(mode, currentMana, maxMana);
    }

    /// 마나가 모자라 공격이 나가지 않은 순간. 그 모드 게이지가 빨갛게 깜빡이고 조준점이 흔들린다.
    /// 광선(빛), 관통 돌진(어둠), 삼격봉인 적용 중 어둠 기본공격이 대상이며, 버튼을 누른 순간 한 번만 부른다.
    /// (PlayerController.Attack: TryPayCost 실패 / DarkStrongAttack: 돌진 마나 부족 / LightStrongAttack: 광선 시작 마나 부족)
    public void OnAttackFailedNoMana(PlayerMode mode)
    {
        if (_manaGauge != null) _manaGauge.PlayAttackFailed(mode);
    }

    /// 증강 "삼격봉인" 보유 여부가 바뀐 순간(획득·씬 이동 후 복원). 어둠 게이지에 기본공격 최소 비용 보조 눈금이 생긴다.
    public void OnTripleSealChanged(bool hasTripleSeal)
    {
        if (_manaGauge != null) _manaGauge.SetTripleSeal(hasTripleSeal);
    }

    /// 마나 게이지 눈금·경고 기준 비용이 바뀐 순간. lightBeamCost는 광선 시작 비용, darkDashCost는 돌진 1회 비용,
    /// sealBasicCost는 삼격봉인 적용 중 어둠 기본공격 1회 비용.
    public void OnManaCostsChanged(float lightBeamCost, float darkDashCost, float sealBasicCost)
    {
        if (_manaGauge != null) _manaGauge.SetCosts(lightBeamCost, darkDashCost, sealBasicCost);
    }

    /// 일시정지 화면 등이 조준점과 마나 게이지를 숨기거나 다시 보이게 할 때. 증강 선택·결과 화면·시간 정지 중에는 게이지가 알아서 숨는다.
    public void SetCrosshairHidden(bool hidden)
    {
        if (_manaGauge != null) _manaGauge.SetHidden(hidden);
    }

    /// 궁극기(Q)를 쓴 순간. mode는 쓴 궁극기의 모드, cooldown은 이번 쿨타임(초).
    /// (LightOrbitalBeam: CooldownDuration / DarkUltimateAttack: _cooldown)
    public void OnUltimateUsed(PlayerMode mode, float cooldown)
    {
        if (_actionBar != null) _actionBar.OnUltimateUsed(mode, cooldown);
    }

    /// 빛 광선(M2)을 쓴 순간. cooldown은 이번 쿨타임(초).
    /// 지금은 빛 광선에 쿨타임이 없어 부르는 곳이 없다. 쿨타임이 생기면 LightStrongAttack에서 부른다.
    public void OnLightBeamUsed(float cooldown)
    {
        if (_actionBar != null) _actionBar.OnLightBeamUsed(cooldown);
    }

    /// 회피(Space)를 쓴 순간. remainingCharges는 쓰고 남은 충전 횟수, rechargeTime은 한 칸 충전 시간(초).
    /// (PlayerDodge: _charges, _maxCharges, _rechargeTime)
    public void OnDodgeUsed(int remainingCharges, int maxCharges, float rechargeTime)
    {
        if (_actionBar != null) _actionBar.OnDodgeUsed(remainingCharges, maxCharges, rechargeTime);
    }

    public void OnRemainingMonsterChanged(int count)
    {
        if (_remainingMonster != null) _remainingMonster.UpdateCount(count);
    }

    /// 플레이어가 상호작용 대상(포탈 등)의 범위에 들어온 순간. 예: ("E", "다음 구역으로 이동")
    public void ShowInteractPrompt(string key, string label)
    {
        if (_interactPrompt != null) _interactPrompt.Show(key, label);
    }

    /// 범위를 벗어나거나 상호작용을 마친 순간.
    public void HideInteractPrompt()
    {
        if (_interactPrompt != null) _interactPrompt.Hide();
    }

    /// 스테이지에 들어선 순간. 배너에 표시할 구역 이름과 스테이지 번호(1부터)를 정한다. 예: ("제 1 구역 · 잠든 숲", 1)
    /// waveCount는 스테이지의 전체 웨이브 수. 스테이지 배너와 "웨이브 1 / waveCount" 배너를 함께 보여준다.
    /// displayDuration은 배너가 다 드러난 채 머무는 시간. 나타나고 사라지는 연출 시간은 배너가 정한다.
    /// 연출을 포함해 배너가 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float OnStageStarted(string stageName, int stage, int waveCount, float displayDuration)
    {
        // 스테이지 1은 새 런의 시작이다. 선조 기사 나레이션이 런 상태를 새로 시작한다.
        if (_ancestralNarration != null) _ancestralNarration.OnStageEntered(stage);

        if (_stageAnnounce == null) return displayDuration;

        _stageAnnounce.UpdateStageBannerText(stageName, stage);
        _stageAnnounce.UpdateWaveBannerText(1, waveCount);
        return _stageAnnounce.ShowBanner(displayDuration);
    }

    /// 웨이브가 시작된 순간. wave는 1부터. "웨이브 wave / waveCount" 배너가 다 드러난 뒤 displayDuration초 동안 머문다.
    /// 첫 웨이브는 스테이지 입장 때 스테이지 배너와 함께 이미 보여 줬으므로 두 번째 웨이브부터 알린다.
    public void OnWaveStarted(int wave, int waveCount, float displayDuration)
    {
        if (_stageAnnounce == null || wave <= 1) return;

        _stageAnnounce.ShowWaveNotice(wave, waveCount, displayDuration);
    }

    /// 마지막 웨이브까지 모두 클리어한 순간. 클리어 배너와 포탈 안내 문구를 보여 준다.
    /// 연출을 포함해 배너가 다 사라질 때까지 걸리는 시간(초)을 돌려준다.
    public float OnAllWavesCleared()
    {
        if (_stageAnnounce == null) return 0f;

        return _stageAnnounce.ShowClearBanner();
    }

    // 레벨업 기능이 생기기 전까지 쓰는 테스트용 호출. Play 중 Inspector의 컴포넌트 메뉴(⋮)에서 실행한다.
    [ContextMenu("Test/Player Level Up")]
    private void TestPlayerLevelUp()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning($"[{nameof(UIManager)}] Play 모드에서만 테스트할 수 있습니다.", this);
            return;
        }

        OnPlayerLevelUp();
    }

    // 사망 영구 강화 화면 테스트. 고르면 실제로 단계가 올라 저장되므로 PlayerMetaUpgradeSO.ResetAll(타이틀의 기록 초기화)로 되돌린다.
    // 연출이 끝나면 PlayerManager가 있으면 고른 강화 종류를 넘기고, 없으면(UI 테스트 씬) 화면을 닫는다.
    [ContextMenu("Test/Player Died")]
    private void TestPlayerDied()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning($"[{nameof(UIManager)}] Play 모드에서만 테스트할 수 있습니다.", this);
            return;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (!OnPlayerDied()) Debug.Log($"[{nameof(UIManager)}] 영구 강화 화면을 띄우지 않았습니다(참조 없음 또는 모두 최대 단계).", this);
    }

    [ContextMenu("Test/Player Damaged")]
    private void TestPlayerDamaged()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning($"[{nameof(UIManager)}] Play 모드에서만 테스트할 수 있습니다.", this);
            return;
        }

        _playerStatus.SetHpBar(20f, 100f);
    }

    [ContextMenu("Test/Player Exp Get")]
    private void TestPlayerExpGet()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning($"[{nameof(UIManager)}] Play 모드에서만 테스트할 수 있습니다.", this);
            return;
        }

        _playerStatus.SetExpBar(90f, 100f);
    }
}