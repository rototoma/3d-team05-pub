using System.Collections;
using UnityEngine;

// 스테이지 파트의 창구. 다른 파트(몬스터·UI 등)는 이 클래스의 공개 메서드만 호출한다.
// 웨이브 진행은 WaveController에 맡기고, 그 결과(남은 적 수, 스테이지 클리어)를 UI·포탈로 연결한다.
// 스테이지 씬마다 하나씩 두며, 그 씬의 스테이지 하나만 진행한다. 포탈에 들어가면 _nextSceneName 씬으로 넘어가고,
// 다음 씬의 StageManager가 그 씬의 스테이지를 시작한다. 플레이어 상태는 PlayerRunSnapshot으로 이어진다.
public class StageManager : MonoBehaviourSingleton<StageManager>
{
    [Header("SO 데이터")]
    [SerializeField] private WaveRuleSO _ruleData;
    [Tooltip("이 씬에서 진행할 스테이지의 웨이브 구성")]
    [SerializeField] private StageWaveDataSO _stageWaveData;

    [Header("구성 요소")]
    [SerializeField] private WaveController _waveController;

    [Header("포탈")]
    [SerializeField] private GameObject _portalPrefab;
    [Tooltip("포탈에 들어가면 불러올 다음 씬 이름(다음 스테이지 또는 보스 씬). Build Profiles의 씬 목록에 있어야 한다.")]
    [SerializeField] private string _nextSceneName = "BossScene";
    [Tooltip("모든 웨이브를 클리어한 뒤 포탈이 열리기까지 기다리는 시간(초)")]
    [SerializeField, Min(0f)] private float _portalOpenDelay = 0.7f;

    [Header("남은 몬스터 표시")]
    [Tooltip("웨이브에 남은 몬스터가 적을 때 화면 밖 몬스터 방향을 화면 가장자리에 표시하는 프리팹. 비우면 표시하지 않는다. 보스 씬에서는 연결돼 있어도 만들지 않는다.")]
    [SerializeField] private RemainingMonsterIndicator _remainingMonsterIndicatorPrefab;

    // 이 씬이 열리면 재생할 배경음 키(SoundLibrarySO). 이전 씬의 배경음에서 크로스페이드된다.
    // 비우면 배경음을 바꾸지 않는다(보스 씬은 컷신이 배경음을 정하므로 비워 둔다).
    [Header("사운드")]
    [SerializeField] private string _bgmKey;
    [SerializeField] private float _bgmFadeTime = 1f;

    [Header("테스트")]
    [Tooltip("체크하면 씬 시작 시 바로 스테이지를 시작한다.")]
    [SerializeField] private bool _startOnSceneStart = true;

    private Coroutine _stageStartRoutine;
    private GameObject _portal;
    private Coroutine _portalOpenRoutine;
    private RemainingMonsterIndicator _remainingMonsterIndicator;

    // 이 씬에서 진행 중인 스테이지의 데이터. 씬마다 스테이지가 하나이므로 _stageWaveData와 같다.
    private StageWaveDataSO CurrentStageData => _stageWaveData;

    protected override void Awake()
    {
        base.Awake();

        if (_waveController == null)
        {
            _waveController = GetComponent<WaveController>();
        }
    }

    private void OnEnable()
    {
        _waveController.WaveStarted += HandleWaveStarted;
        _waveController.RemainingMonsterChanged += HandleRemainingMonsterChanged;
        _waveController.AllWavesCleared += HandleAllWavesCleared;
    }

    private void OnDisable()
    {
        _waveController.WaveStarted -= HandleWaveStarted;
        _waveController.RemainingMonsterChanged -= HandleRemainingMonsterChanged;
        _waveController.AllWavesCleared -= HandleAllWavesCleared;
    }

    private void Start()
    {
        // 중복으로 제거되는 StageManager는 Start가 불리지 않으므로 여기서 만든다.
        // 보스 씬(BossManager가 있는 씬)에서는 남은 몬스터 표시를 쓰지 않는다.
        if (_remainingMonsterIndicatorPrefab != null && !BossManager.HasInstance)
        {
            _remainingMonsterIndicator = Instantiate(_remainingMonsterIndicatorPrefab);
        }

        if (!string.IsNullOrEmpty(_bgmKey))
        {
            SoundManager.PlayBgm(_bgmKey, _bgmFadeTime);
        }

        if (_startOnSceneStart)
        {
            OnStageStarted();
        }
    }

    public void OnStageStarted()
    {
        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null)
        {
            Debug.LogWarning("PlayerManager 또는 플레이어가 없어 스테이지를 시작할 수 없습니다.");
            return;
        }

        if (_stageWaveData == null)
        {
            Debug.LogWarning("[Stage] 스테이지 웨이브 데이터가 연결되지 않아 스테이지를 시작할 수 없습니다.");
            return;
        }

        StopStageStartRoutine();

        StageWaveDataSO stageData = CurrentStageData;
        // UIManager가 없는 씬에서는 배너가 머무는 시간만 기다린다.
        float bannerDuration = _ruleData.StageBannerDuration;
        if (UIManager.Instance != null)
        {
            // 적 레벨 = 스테이지 번호 (StageWaveDataSO 참고)
            // 배너가 나타나고 사라지는 연출까지 포함해 다 사라지는 시간을 받아, 그 뒤에 웨이브를 시작한다.
            bannerDuration = UIManager.Instance.OnStageStarted(stageData.StageName, stageData.EnemyLevel,
                stageData.WaveCount, _ruleData.StageBannerDuration);
        }

        _stageStartRoutine = StartCoroutine(StartWavesAfterBanner(PlayerManager.Instance.Player, bannerDuration));
    }

    // 스테이지 배너가 사라진 뒤 웨이브 진행을 시작한다. 첫 웨이브는 그 뒤 FirstWaveDelay가 지나야 나온다.
    private IEnumerator StartWavesAfterBanner(Transform player, float bannerDuration)
    {
        yield return new WaitForSeconds(bannerDuration);

        _stageStartRoutine = null;
        _waveController.StartStage(_stageWaveData, _ruleData, player);
    }

    private void StopStageStartRoutine()
    {
        if (_stageStartRoutine == null) return;

        StopCoroutine(_stageStartRoutine);
        _stageStartRoutine = null;
    }

    // 몬스터 파트가 몬스터 사망 시 호출한다.
    public void OnMonsterDied()
    {
        _waveController.OnMonsterDied();
    }

    // 포탈(StagePortal)에서 E를 누르면 호출한다. 다음 스테이지 씬(마지막 스테이지면 보스 씬)으로 넘어간다.
    public void EnterPortal()
    {
        LoadScene(_nextSceneName);
    }

    /// <summary>
    /// 플레이어 상태(체력·레벨·증강·쿨타임 등)를 저장하고 sceneName 씬으로 넘어간다.
    /// 포탈과 테스트 포탈(StagePortal._goToBossDirectly)이 쓴다. 씬을 불러올 수 없으면 경고만 남기고 머문다.
    /// </summary>
    public void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[Stage] 씬 '{sceneName}'을(를) 불러올 수 없습니다. Build Profiles의 씬 목록을 확인하세요.");
            return;
        }

        if (SceneFader.IsTransitioning) return;

        OnStageEnded();

        // 화면이 다 어두워진 뒤, 다음 씬의 플레이어가 이어받도록 저장한다. 다음 씬의 PlayerManager가 Start에서 복원한다.
        SceneFader.LoadScene(sceneName, SaveRunState);
    }

    private static void SaveRunState()
    {
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.SaveRunState();
        }
    }

    public void OnStageEnded()
    {
        StopStageStartRoutine();
        _waveController.StopStage();
        if (_remainingMonsterIndicator != null) _remainingMonsterIndicator.SetRemainingCount(0);
    }

    // UIManager가 없는 씬(몬스터 테스트 씬 등)에서도 진행되도록 확인 후 호출
    private void HandleWaveStarted(int waveNumber, int waveCount)
    {
        // 웨이브가 시작되면 플레이어의 빛·어둠 마나를 가득 채운다(6-2 마나).
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.OnWaveStarted();
        }

        if (UIManager.Instance == null) return;

        UIManager.Instance.OnWaveStarted(waveNumber, waveCount, _ruleData.WaveNoticeDuration);
    }

    private void HandleRemainingMonsterChanged(int remaining, int max)
    {
        if (_remainingMonsterIndicator != null) _remainingMonsterIndicator.SetRemainingCount(remaining);

        if (UIManager.Instance == null) return;

        UIManager.Instance.OnRemainingMonsterChanged(remaining);
    }

    private void HandleAllWavesCleared()
    {
        Debug.Log("[Stage] 모든 웨이브 클리어");
        Exp.AttractAll(); // 3번째 웨이브를 끝낸 즉시 맵에 남은 경험치 구슬을 모두 흡수

        if (_portalOpenRoutine == null && _portal == null)
        {
            _portalOpenRoutine = StartCoroutine(OpenPortalAfterDelay());
        }

        if (UIManager.Instance != null) UIManager.Instance.OnAllWavesCleared();
    }

    // _portalOpenDelay만큼 기다린 뒤 포탈을 연다.
    private IEnumerator OpenPortalAfterDelay()
    {
        yield return new WaitForSeconds(_portalOpenDelay);

        _portalOpenRoutine = null;
        SpawnPortal();
    }

    // 맵 중앙에 포탈을 생성한다. 이미 생성됐다면 다시 만들지 않는다.
    private void SpawnPortal()
    {
        if (_portal != null) return;

        _portal = Instantiate(_portalPrefab, transform.position, transform.rotation);

        if (UIManager.Instance != null) UIManager.Instance.OnPortalSpawned(CurrentStageData.EnemyLevel);
    }
}