using UnityEngine;
using UnityEngine.InputSystem;

// 스테이지 클리어 후 맵 중앙에 생기는 포탈. 플레이어가 반경 안에서 E를 누르면 다음 스테이지로 넘어간다.
// 실제 스테이지 전환은 StageManager.EnterPortal()에 맡긴다.
public class StagePortal : MonoBehaviour
{
    [Tooltip("상호작용 반경(수평 거리, m). 기획 [2.5m] (제안)")]
    [SerializeField, Min(0f)] private float _interactRadius = 2.5f;

    [Tooltip("테스트용. 체크하면 남은 스테이지를 건너뛰고 바로 보스 씬으로 이동한다.")]
    [SerializeField] private bool _goToBossDirectly;
    [Tooltip("_goToBossDirectly일 때 불러올 보스 씬 이름")]
    [SerializeField] private string _bossSceneName = "BossScene";

    [Header("안내 UI")]
    [SerializeField] private string _promptKey = "E";
    [SerializeField] private string _promptLabel = "다음 구역으로 이동";

    [Header("안내 이펙트")]
    [Tooltip("포탈이 열리면 플레이어 정면에서 포탈까지 날아가는 빛 꼬리 프리팹. 비우면 표시하지 않는다.")]
    [SerializeField] private PortalGuideTrail _guideTrailPrefab;

    private InputAction _interactAction;
    private bool _isEntered;
    private bool _isPromptVisible;
    private PortalGuideTrail _guideTrail;

    private void Awake()
    {
        _interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
    }

    private void OnEnable()
    {
        _interactAction.Enable();
    }

    private void OnDisable()
    {
        _interactAction.Disable();
        SetPromptVisible(false);
    }

    private void Start()
    {
        SpawnGuideTrail();
    }

    private void OnDestroy()
    {
        _interactAction.Dispose();
        StopGuideTrail();
    }

    private void Update()
    {
        bool canInteract = !_isEntered && !PlayerManager.IsInputBlocked && IsPlayerInRange();
        SetPromptVisible(canInteract);

        if (!canInteract) return;
        if (!_interactAction.WasPressedThisFrame()) return;
        if (!StageManager.HasInstance) return;

        _isEntered = true;
        SetPromptVisible(false);
        StopGuideTrail();

        if (_goToBossDirectly)
        {
            StageManager.Instance.LoadScene(_bossSceneName);
        }
        else
        {
            StageManager.Instance.EnterPortal();
        }
    }

    // 플레이어 정면에서 포탈까지 빛 꼬리를 날린다. 꼬리는 포탈의 자식이 아니라서 포탈 크기·회전에 영향받지 않는다.
    private void SpawnGuideTrail()
    {
        if (_guideTrailPrefab == null) return;

        _guideTrail = Instantiate(_guideTrailPrefab, transform.position, Quaternion.identity);
        _guideTrail.Play(transform);
    }

    private void StopGuideTrail()
    {
        if (_guideTrail == null) return;

        _guideTrail.StopAndRelease();
        _guideTrail = null;
    }

    // 상태가 바뀔 때만 UIManager에 알린다.
    private void SetPromptVisible(bool visible)
    {
        if (_isPromptVisible == visible) return;

        _isPromptVisible = visible;
        if (UIManager.Instance == null) return;

        if (visible)
        {
            UIManager.Instance.ShowInteractPrompt(_promptKey, _promptLabel);
        }
        else
        {
            UIManager.Instance.HideInteractPrompt();
        }
    }

    // 포탈과 플레이어의 피벗 높이가 달라도 판정되도록 수평 거리만 본다.
    private bool IsPlayerInRange()
    {
        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null) return false;

        Vector3 offset = PlayerManager.Instance.Player.position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= _interactRadius * _interactRadius;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, _interactRadius);
    }
}
