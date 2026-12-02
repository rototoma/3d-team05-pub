using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 보스 사망 컷신의 시작과 끝을 맡는다. 연출 타이밍(카메라, 사망 모션, 디졸브, 별 비행)은 Timeline이 정한다.
/// - 시작: BossManager.OnDied()에서 Play()를 부른다. 게임 보스 본체와 HUD를 숨기고 입력을 막는다.
///   실제 플레이어를 PlayerPivot으로 옮긴 뒤 Timeline을 재생한다.
///   한 프레임 뒤 ObjectSpawnManager로 스폰된 몬스터·투사체·VFX·경험치를 모두 디스폰해 전장을 정리한다.
/// - 진행: Timeline의 Signal에서 PlayGroggyFeedback() / HideOutline() / ActivatePortal()을 부른다.
///   디졸브는 컷신 보스의 BossDeathCutsceneVisual.PlayDissolve(초)를 Signal에서 바로 부른다.
/// - 끝: Timeline 끝의 Signal(BossDeathEnd) 또는 재생 종료 시 컷신 전용 오브젝트를 끄고, HUD와 입력을 되돌린 뒤 클리어 배너를 띄운다.
///   포탈은 씬에 꺼 둔 채 미리 배치해 두고 켜기만 한다. 컷신이 끝나도 남아 플레이어가 상호작용한다.
/// - 건너뛰기: 컷신 중에만 UI_HoldToSkip을 켜 두고, 그 Completed(인스펙터)에서 Skip()을 부른다.
/// </summary>
public class BossDeathCutsceneController : MonoBehaviour
{
    [SerializeField] private PlayableDirector _director;

    [Header("Skip")]
    [Tooltip("컷신 동안만 켜 두는 건너뛰기 UI. Completed에 이 컴포넌트의 Skip()을 연결한다")]
    [SerializeField] private UI_HoldToSkip _holdToSkip;

    [Header("Gameplay")]
    [Tooltip("컷신 동안 숨길 인게임 HUD(Canvas (1))의 CanvasGroup")]
    [SerializeField] private CanvasGroup _gameplayHud;
    [Tooltip("죽은 게임 보스. 컷신이 시작되면 시체를 끈다")]
    [SerializeField] private GameObject _gameplayBoss;
    [Tooltip("컷신 시작 시 실제 플레이어를 옮길 위치와 방향. 프리팹 안의 PlayerPivot에서 조정한다")]
    [SerializeField] private Transform _playerPivot;

    [Header("Cutscene Only")]
    [Tooltip("사망 모션과 디졸브를 보여줄 연출용 보스. 컷신 전에는 꺼 두고, 컷신이 끝나면 끈다")]
    [SerializeField] private GameObject _cutsceneBoss;
    [Tooltip("CinemachineBrain이 달린 컷신 전용 카메라. 컷신이 끝나면 끈다")]
    [SerializeField] private GameObject _cutsceneCamera;
    [Tooltip("디졸브 속에서 솟아올라 포탈 위치로 날아가는 별. 컷신이 끝나면 끈다")]
    [SerializeField] private GameObject _star;

    [Header("Portal")]
    [Tooltip("별이 도착한 자리에 꺼 둔 채 미리 배치한 포탈(Portal_Polished). 플레이어가 상호작용하는 실제 오브젝트다. 비어 있으면 Portal Spawn Point 하위에서 찾는다")]
    [SerializeField] private GameObject _portal;
    [Tooltip("포탈을 배치해 둔 부모. 별 비행 애니메이션의 도착 지점과 맞춘다")]
    [SerializeField] private Transform _portalSpawnPoint;

    [Header("Groggy Feedback")]
    [Tooltip("컷신 보스의 아웃라인. 비어 있으면 컷신 보스 하위에서 찾는다")]
    [SerializeField] private MeshOutlineVFX _outline;
    [Tooltip("사망 모션 시작 시 한 번 생성하는 그로기 시작 이펙트 프리팹")]
    [SerializeField] private GameObject _groggyStartEffectPrefab;
    [Tooltip("시작 이펙트를 생성할 위치. 비어 있으면 컷신 보스 위치에 생성한다")]
    [SerializeField] private Transform _effectAnchor;
    [Tooltip("생성한 시작 이펙트를 파괴하기까지의 시간(초). 이펙트 재생 시간보다 길게 잡는다")]
    [Min(0f)]
    [SerializeField] private float _startEffectLifetime = 3f;
    [Tooltip("아웃라인을 켠 뒤 끄기까지 켜 두는 시간(초). MeshOutlineVFX 페이드 인(0.2초)보다 길게 잡는다")]
    [Min(0f)]
    [SerializeField] private float _outlineBlinkOnDuration = 0.8f;

    [Header("Stage Clear")]
    [Tooltip("컷신이 끝나고 HUD가 돌아온 뒤 스테이지 클리어 배너를 띄운다")]
    [SerializeField] private bool _showClearBannerOnFinish = true;

    private PlayerMovement _pausedPlayerMovement;
    private Coroutine _outlineBlinkRoutine;
    private bool _hasStarted;
    private bool _hasFinished;
    private bool _hasMovedPlayer;

    public bool IsPlaying => _hasStarted && !_hasFinished;

    private void Awake()
    {
        SetSkipVisible(false);

        if (_director == null)
        {
            _director = GetComponent<PlayableDirector>();
        }

        if (_director == null)
        {
            Debug.LogError($"[{nameof(BossDeathCutsceneController)}] PlayableDirector가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        if (_outline == null && _cutsceneBoss != null)
        {
            _outline = _cutsceneBoss.GetComponentInChildren<MeshOutlineVFX>(true);
        }

        if (_portal == null && _portalSpawnPoint != null)
        {
            StagePortal portal = _portalSpawnPoint.GetComponentInChildren<StagePortal>(true);
            if (portal != null)
            {
                _portal = portal.gameObject;
            }
        }

        _director.playOnAwake = false;
        _director.stopped += HandleDirectorStopped;
    }

    private void OnDestroy()
    {
        if (_director != null)
        {
            _director.stopped -= HandleDirectorStopped;
        }

        RestorePlayerMovement();
    }

    /// <summary>
    /// 컷신을 재생한다. 보스가 죽은 순간 BossManager가 그때의 보스 속성과 함께 부른다. 한 번만 재생되며, 이후 호출은 무시한다.
    /// 어둠 속성으로 죽었으면 컷신 보스 메시가 어둠 속성 색에서 빛 속성 색으로 돌아온다.
    /// </summary>
    public void Play(DamageType deathAttribute)
    {
        if (!enabled || _hasStarted) return;

        _hasStarted = true;

        // 속성 색 연출은 컷신 보스가 켜져 있어야 시작할 수 있으므로 Timeline보다 먼저 켠다 (Activation 트랙도 0초부터 켠다)
        SetActive(_cutsceneBoss, true);
        if (_cutsceneBoss != null && _cutsceneBoss.TryGetComponent(out BossDeathCutsceneVisual deathVFX))
        {
            deathVFX.PlayDeathAttribute(deathAttribute);
        }

        // 보스 피격 처리(TakeDamage) 도중에 불리므로 시체 숨기기와 전장 정리는 한 프레임 뒤에 한다. 그 사이 화면은 컷신 카메라가 덮는다.
        StartCoroutine(HideGameplayBossNextFrame());
        SetGameplayHudVisible(false);

        PlayerManager playerManager = PlayerManager.Instance;
        if (playerManager != null)
        {
            playerManager.StopPlayerForCutscene();
            Transform player = playerManager.Player;
            if (player != null && player.TryGetComponent(out PlayerMovement movement) && movement.enabled)
            {
                // 이동 스크립트가 카메라 방향으로 회전을 덮어쓰지 않게 한다.
                _pausedPlayerMovement = movement;
                movement.enabled = false;
            }
        }

        MovePlayerToPivot();

        SetSkipVisible(true);
        _director.Play();
    }

    /// <summary>
    /// 컷신을 건너뛰고 바로 플레이어에게 조작을 돌려준다. UI_HoldToSkip의 Completed(인스펙터)에서 부른다.
    /// 포탈 켜기·컷신 오브젝트 정리·클리어 배너는 FinishCutscene이 맡는다. 재생 중이 아니면 무시한다.
    /// </summary>
    public void Skip()
    {
        if (!IsPlaying) return;

        _director.Stop();
        FinishCutscene();
    }

    [ContextMenu("Play (Light)")]
    private void PlayLightForDebug()
    {
        Play(DamageType.Light);
    }

    [ContextMenu("Play (Dark)")]
    private void PlayDarkForDebug()
    {
        Play(DamageType.Dark);
    }

    /// <summary>Timeline Signal용. 그로기 시작 이펙트를 생성하고 아웃라인을 한 번 켰다가 끈다.</summary>
    public void PlayGroggyFeedback()
    {
        SpawnGroggyStartEffect();

        if (_outline == null) return;

        StopOutlineBlink();
        _outlineBlinkRoutine = StartCoroutine(BlinkOutline());
    }

    /// <summary>
    /// Timeline Signal용. 아웃라인을 끈다. 아웃라인은 디졸브되지 않는 복제 메시이므로
    /// 페이드 아웃(0.5초)이 끝나도록 디졸브 시작보다 먼저 부른다.
    /// </summary>
    public void HideOutline()
    {
        StopOutlineBlink();

        if (_outline == null) return;

        _outline.Hide();
    }

    /// <summary>Timeline Signal용. 별이 도착한 자리에 미리 배치해 둔 포탈을 켠다. 이미 켜져 있으면 무시한다.</summary>
    public void ActivatePortal()
    {
        if (_portal == null)
        {
            Debug.LogWarning($"[{nameof(BossDeathCutsceneController)}] 포탈이 할당되지 않아 포탈을 켜지 않습니다.", this);
            return;
        }

        if (_portal.activeSelf) return;

        _portal.SetActive(true);

        // TODO : 보스 클리어 후 포탈이 데려갈 곳(런 클리어 처리)이 정해지면 StagePortal 동작을 맞춘다.
    }

    /// <summary>
    /// 실제 플레이어를 PlayerPivot으로 옮긴다. 시작 시 옮기지 못했다면 컷신 종료 시 다시 시도한다.
    /// 이전 Timeline Signal Receiver에서도 호출할 수 있으며, 이동에 성공한 뒤에는 다시 옮기지 않는다.
    /// </summary>
    public void MovePlayerToPivot()
    {
        if (!IsPlaying || _hasMovedPlayer) return;

        _hasMovedPlayer = TeleportPlayerToPivot();
    }

    /// <summary>
    /// 컷신을 마치고 플레이어에게 조작을 돌려준다. Timeline의 BossDeathEnd Signal에서 부르며,
    /// Signal을 놓치거나 재생이 중간에 멈춰도 끝나도록 재생 종료 때도 부른다. 두 번째 호출부터는 무시한다.
    /// </summary>
    public void FinishCutscene()
    {
        if (!_hasStarted || _hasFinished) return;

        MovePlayerToPivot();
        _hasFinished = true;
        SetSkipVisible(false);

        // 포탈 Signal을 놓쳤어도 다음으로 넘어갈 수 있게 한다
        ActivatePortal();
        HideOutline();

        SetActive(_cutsceneBoss, false);
        SetActive(_cutsceneCamera, false);
        SetActive(_star, false);

        RestorePlayerMovement();

        SetGameplayHudVisible(true);
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.ResumePlayerInput();
        }

        // 일반 스테이지의 마지막 웨이브 클리어와 같은 배너를 HUD가 돌아온 뒤에 띄운다
        if (_showClearBannerOnFinish && UIManager.Instance != null)
        {
            UIManager.Instance.OnAllWavesCleared();
        }
    }

    private void HandleDirectorStopped(PlayableDirector director)
    {
        FinishCutscene();
    }

    private IEnumerator HideGameplayBossNextFrame()
    {
        yield return null;

        SetActive(_gameplayBoss, false);
        DespawnBattlefieldObjects();
    }

    // 풀에서 스폰된 몬스터·투사체·VFX·경험치를 모두 풀로 돌려보낸다. 지연 반환을 기다리던 오브젝트도 포함한다.
    // 피격 처리 중인 투사체가 도중에 반환되지 않도록 HideGameplayBossNextFrame에서 한 프레임 뒤에 부른다.
    private static void DespawnBattlefieldObjects()
    {
        if (!ObjectSpawnManager.HasInstance) return;

        ObjectSpawnManager.Instance.DespawnAll();
    }

    private void SpawnGroggyStartEffect()
    {
        if (_groggyStartEffectPrefab == null) return;

        Transform anchor = _effectAnchor;
        if (anchor == null)
        {
            anchor = _cutsceneBoss != null ? _cutsceneBoss.transform : transform;
        }

        GameObject effect = Instantiate(_groggyStartEffectPrefab, anchor.position, anchor.rotation);
        Destroy(effect, _startEffectLifetime);
    }

    private IEnumerator BlinkOutline()
    {
        _outline.Show();
        yield return new WaitForSeconds(_outlineBlinkOnDuration);

        _outline.Hide();
        _outlineBlinkRoutine = null;
    }

    private void StopOutlineBlink()
    {
        if (_outlineBlinkRoutine == null) return;

        StopCoroutine(_outlineBlinkRoutine);
        _outlineBlinkRoutine = null;
    }

    // 실제 플레이어를 _playerPivot의 위치·회전으로 옮긴다.
    // CharacterController가 켜져 있으면 다음 이동 때 예전 위치로 되돌리므로, 잠깐 끄고 옮긴 뒤 다시 켠다.
    private bool TeleportPlayerToPivot()
    {
        if (_playerPivot == null)
        {
            Debug.LogWarning($"[{nameof(BossDeathCutsceneController)}] Player Pivot이 할당되지 않아 플레이어를 옮기지 않습니다.", this);
            return false;
        }

        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null) return false;

        Transform player = PlayerManager.Instance.Player;
        CharacterController controller = player.GetComponent<CharacterController>();
        bool wasControllerEnabled = controller != null && controller.enabled;

        if (wasControllerEnabled)
        {
            controller.enabled = false;
        }

        player.SetPositionAndRotation(_playerPivot.position, _playerPivot.rotation);

        if (wasControllerEnabled)
        {
            controller.enabled = true;
        }

        return true;
    }

    private void RestorePlayerMovement()
    {
        if (_pausedPlayerMovement == null) return;

        _pausedPlayerMovement.enabled = true;
        _pausedPlayerMovement = null;
    }

    private void SetSkipVisible(bool isVisible)
    {
        if (_holdToSkip != null)
        {
            _holdToSkip.gameObject.SetActive(isVisible);
        }
    }

    private void SetGameplayHudVisible(bool isVisible)
    {
        if (_gameplayHud == null) return;

        _gameplayHud.alpha = isVisible ? 1f : 0f;
        _gameplayHud.interactable = isVisible;
        _gameplayHud.blocksRaycasts = isVisible;
    }

    private static void SetActive(GameObject target, bool isActive)
    {
        if (target != null)
        {
            target.SetActive(isActive);
        }
    }
}
