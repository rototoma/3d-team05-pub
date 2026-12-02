using UnityEngine;
using UnityEngine.UI;

// 빛 모드 기본공격(유도 광탄)이 쫓는 몬스터 위에 띄우는 록온 표식. 회전하는 네 조각 고리와 가운데 마름모로 그린다.
// 타겟은 새로 고르지 않고, LightBasicAttack이 클릭마다 고른 결과(TargetSelected)를 그대로 받는다.
// 클릭으로 타겟이 정해지면 나타나고, 마지막 클릭 뒤 _holdDuration이 지나거나, 어둠 모드로 바꾸거나,
// 타겟이 없거나 죽으면 사라진다. 연출은 Time.timeScale과 무관하게 unscaled time으로 움직인다.
// 표식 그래픽은 Awake에서 이 오브젝트 아래에 만든다(UI_ArcGraphic). 이 오브젝트는 캔버스를 꽉 채우는 RectTransform이어야 한다.
public class UI_LockOnMarker : MonoBehaviour
{
    private const float MaxUnscaledDeltaTime = 0.1f;

    [Header("참조")]
    [Tooltip("이 오브젝트 중 하나라도 켜져 있으면 표식을 숨긴다(증강 선택·결과 화면 등)")]
    [SerializeField] private GameObject[] _hideWhileActive;
    [Tooltip("Time.timeScale이 0이면(증강 선택·일시정지·사망 후 결과 화면) 표식을 숨긴다. 십자선과 같은 규칙")]
    [SerializeField] private bool _hideWhenTimeStopped = true;

    [Header("표시")]
    [Tooltip("마지막 기본공격 뒤 표식을 유지하는 시간(초). 콤보 간격(0.26~0.42초)보다 길어야 연타 중 깜빡이지 않는다 [0.9]")]
    [SerializeField] private float _holdDuration = 0.9f;
    [Tooltip("타겟 콜라이더 중심에서 표식을 띄울 위치(월드 m)")]
    [SerializeField] private Vector3 _worldOffset = Vector3.zero;

    [Header("모양 (1920×1080 기준 px, 제안)")]
    [Tooltip("고리 반지름 [30]")]
    [SerializeField] private float _ringRadius = 30f;
    [Tooltip("고리 두께 [2.5]")]
    [SerializeField] private float _ringThickness = 2.5f;
    [Tooltip("고리 조각 수 [4]")]
    [SerializeField, Range(2, 8)] private int _bracketCount = 4;
    [Tooltip("고리 조각 사이 빈틈(°) [38]")]
    [SerializeField, Range(0f, 80f)] private float _bracketGap = 38f;
    [Tooltip("고리 조각 밑에 깔리는 옅은 발광 고리 두께. 0이면 그리지 않는다 [7]")]
    [SerializeField] private float _glowThickness = 7f;
    [Tooltip("가운데 마름모 한 변 [7]")]
    [SerializeField] private float _diamondSize = 7f;
    [Tooltip("가장자리를 부드럽게 흐리는 폭")]
    [SerializeField] private float _feather = 1f;

    [Header("색")]
    [SerializeField] private Color _ringColor = new Color(0.98f, 0.82f, 0.42f, 0.95f);
    [SerializeField] private Color _glowColor = new Color(1f, 0.86f, 0.5f, 0.18f);
    [SerializeField] private Color _diamondColor = new Color(1f, 0.95f, 0.78f, 1f);

    [Header("연출 (unscaled 초, 제안)")]
    [Tooltip("나타나는 시간 [0.18]")]
    [SerializeField] private float _appearDuration = 0.18f;
    [Tooltip("사라지는 시간 [0.15]")]
    [SerializeField] private float _disappearDuration = 0.15f;
    [Tooltip("나타날 때 시작 크기 배율. 이 크기에서 1로 조여 든다 [1.7]")]
    [SerializeField] private float _appearScale = 1.7f;
    [Tooltip("다른 몬스터로 타겟이 바뀔 때 표식이 미끄러져 옮겨 가는 시간 [0.1]")]
    [SerializeField] private float _retargetDuration = 0.1f;
    [Tooltip("클릭마다 고리가 살짝 커졌다 돌아오는 배율. 0이면 끈다 [0.12]")]
    [SerializeField] private float _clickPopScale = 0.12f;
    [Tooltip("클릭 반동이 줄어드는 시간 [0.15]")]
    [SerializeField] private float _clickPopDuration = 0.15f;
    [Tooltip("고리 회전 속도(°/초) [70]")]
    [SerializeField] private float _rotateSpeed = 70f;
    [Tooltip("마름모 펄스 속도(회/초) [2]")]
    [SerializeField] private float _pulseRate = 2f;
    [Tooltip("마름모 펄스 크기 배율 [0.25]")]
    [SerializeField] private float _pulseScale = 0.25f;

    private RectTransform _rect;
    private Canvas _canvas;
    private CanvasGroup _group;
    private RectTransform _marker;
    private RectTransform _ringLayer;
    private RectTransform _diamond;

    private LightBasicAttack _attack;
    private PlayerModeController _modeController;

    private Collider _target;
    private Monster _targetMonster;
    private BossStatus _targetBoss;
    private float _lastSelectTime = float.NegativeInfinity;

    private float _visibility;              // 0(숨김) ~ 1(완전히 보임)
    private float _clickPop;                // 1에서 0으로 줄어드는 클릭 반동
    private float _retargetElapsed;
    private Vector2 _retargetFrom;
    private Vector2 _markerPosition;
    private float _spinAngle;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        _canvas = GetComponentInParent<Canvas>();
        _group = GetComponent<CanvasGroup>();
        if (_group == null)
        {
            _group = gameObject.AddComponent<CanvasGroup>();
        }

        _group.blocksRaycasts = false;
        _group.interactable = false;
        _group.alpha = 0f;

        BuildMarker();
        _marker.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_attack != null)
        {
            _attack.TargetSelected -= HandleTargetSelected;
        }
    }

    private void LateUpdate()
    {
        TryBindPlayer();

        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, MaxUnscaledDeltaTime);

        if (!IsTargetValid())
        {
            ClearTarget();
        }

        bool hasScreenPosition = TryGetMarkerPosition(out Vector2 targetPosition);
        bool show = _target != null && hasScreenPosition && !IsSuppressed()
            && Time.unscaledTime - _lastSelectTime <= _holdDuration;

        UpdateVisibility(show, deltaTime);
        if (_visibility <= 0f)
        {
            if (_marker.gameObject.activeSelf)
            {
                _marker.gameObject.SetActive(false);
            }

            return;
        }

        if (!_marker.gameObject.activeSelf)
        {
            _marker.gameObject.SetActive(true);
        }

        if (hasScreenPosition)
        {
            UpdatePosition(targetPosition, deltaTime);
        }

        Animate(deltaTime);
    }

    // PlayerManager의 플레이어가 준비되면 한 번 연결한다. 씬 시작 순서와 무관하도록 매 프레임 확인한다.
    private void TryBindPlayer()
    {
        if (_attack != null) return;
        if (PlayerManager.Instance == null || PlayerManager.Instance.Player == null) return;

        Transform player = PlayerManager.Instance.Player;
        _attack = player.GetComponent<LightBasicAttack>();
        _modeController = player.GetComponent<PlayerModeController>();
        if (_attack != null)
        {
            _attack.TargetSelected += HandleTargetSelected;
        }
    }

    private void HandleTargetSelected(Collider target)
    {
        if (target == null)
        {
            ClearTarget();
            return;
        }

        // 보이는 중에 다른 몬스터로 바뀌면 이전 자리에서 새 자리로 미끄러져 간다.
        if (target != _target && _visibility > 0f)
        {
            _retargetFrom = _markerPosition;
            _retargetElapsed = 0f;
        }
        else if (_visibility <= 0f)
        {
            _retargetElapsed = _retargetDuration;
        }

        if (target != _target)
        {
            _target = target;
            _targetMonster = target.GetComponentInParent<Monster>();
            _targetBoss = target.GetComponentInParent<BossStatus>();
        }

        _lastSelectTime = Time.unscaledTime;
        _clickPop = 1f;
    }

    private void ClearTarget()
    {
        _target = null;
        _targetMonster = null;
        _targetBoss = null;
    }

    // 빛 모드이고, 타겟이 살아 있고 켜져 있어야 한다. 사망 시 몬스터는 콜라이더를 끄거나 풀로 돌아가 비활성이 된다.
    private bool IsTargetValid()
    {
        if (_target == null) return false;
        if (_modeController != null && _modeController.CurrentMode != PlayerMode.Light) return false;
        if (!_target.enabled || !_target.gameObject.activeInHierarchy) return false;
        if (_targetMonster != null && _targetMonster.CurrentHealth <= 0f) return false;
        if (_targetBoss != null && _targetBoss.IsDead) return false;

        return true;
    }

    private bool IsSuppressed()
    {
        if (_hideWhenTimeStopped && Time.timeScale <= 0f) return true;
        if (PlayerManager.Instance != null && PlayerManager.Instance.IsPlayerDead) return true;

        if (_hideWhileActive != null)
        {
            foreach (GameObject blocker in _hideWhileActive)
            {
                if (blocker != null && blocker.activeInHierarchy) return true;
            }
        }

        return false;
    }

    // 타겟 위치를 이 RectTransform의 로컬 좌표로 바꾼다. 카메라 뒤에 있으면 false.
    private bool TryGetMarkerPosition(out Vector2 localPosition)
    {
        localPosition = Vector2.zero;
        if (_target == null) return false;

        Camera worldCamera = Camera.main;
        if (worldCamera == null) return false;

        Vector3 screen = worldCamera.WorldToScreenPoint(_target.bounds.center + _worldOffset);
        if (screen.z <= 0f) return false;

        Camera uiCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, uiCamera, out localPosition);
    }

    private void UpdateVisibility(bool show, float deltaTime)
    {
        if (show)
        {
            _visibility = _appearDuration > 0f ? Mathf.MoveTowards(_visibility, 1f, deltaTime / _appearDuration) : 1f;
        }
        else
        {
            _visibility = _disappearDuration > 0f ? Mathf.MoveTowards(_visibility, 0f, deltaTime / _disappearDuration) : 0f;
        }

        _group.alpha = _visibility;
    }

    private void UpdatePosition(Vector2 targetPosition, float deltaTime)
    {
        if (_retargetElapsed < _retargetDuration)
        {
            _retargetElapsed += deltaTime;
            float t = EaseOutCubic(Mathf.Clamp01(_retargetElapsed / _retargetDuration));
            _markerPosition = Vector2.LerpUnclamped(_retargetFrom, targetPosition, t);
        }
        else
        {
            _markerPosition = targetPosition;
        }

        _marker.anchoredPosition = _markerPosition;
    }

    private void Animate(float deltaTime)
    {
        // 나타날 때 크게 시작해 조여 든다. 사라질 때는 크기를 그대로 두고 흐려지기만 한다.
        float appear = Mathf.LerpUnclamped(_appearScale, 1f, EaseOutCubic(_visibility));

        if (_clickPopDuration > 0f)
        {
            _clickPop = Mathf.MoveTowards(_clickPop, 0f, deltaTime / _clickPopDuration);
        }
        else
        {
            _clickPop = 0f;
        }

        float pop = 1f + _clickPopScale * _clickPop * _clickPop;
        _ringLayer.localScale = Vector3.one * (appear * pop);

        _spinAngle = Mathf.Repeat(_spinAngle - _rotateSpeed * deltaTime, 360f);
        _ringLayer.localEulerAngles = new Vector3(0f, 0f, _spinAngle);

        float pulse = 1f + _pulseScale * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _pulseRate * Mathf.PI * 2f));
        _diamond.localScale = Vector3.one * (pulse * appear);
    }

    private void BuildMarker()
    {
        _marker = CreateCenteredRect("LockOn_Marker", transform);
        _ringLayer = CreateCenteredRect("Ring", _marker);

        if (_glowThickness > 0f)
        {
            UI_ArcGraphic glow = CreateArc("Glow", _ringLayer, _glowColor, _glowThickness);
            glow.SetAngles(0f, 360f);
            glow.RoundCaps = false;
        }

        float step = 360f / _bracketCount;
        float sweep = Mathf.Max(step - _bracketGap, 1f);
        for (int i = 0; i < _bracketCount; i++)
        {
            // 첫 조각이 위쪽 가운데에 오도록 90°를 중심으로 놓는다.
            float center = 90f + step * i;
            UI_ArcGraphic bracket = CreateArc($"Bracket_{i}", _ringLayer, _ringColor, _ringThickness);
            bracket.SetAngles(center - sweep * 0.5f, center + sweep * 0.5f);
        }

        Image diamond = UI_FXUtil.CreateImage("Diamond", _marker, null, _diamondColor, null, Vector2.one * _diamondSize);
        _diamond = diamond.rectTransform;
        _diamond.localEulerAngles = new Vector3(0f, 0f, 45f);
    }

    private UI_ArcGraphic CreateArc(string name, Transform parent, Color color, float thickness)
    {
        RectTransform rect = CreateCenteredRect(name, parent);
        rect.gameObject.AddComponent<CanvasRenderer>();
        UI_ArcGraphic arc = rect.gameObject.AddComponent<UI_ArcGraphic>();
        arc.raycastTarget = false;
        arc.color = color;
        arc.Radius = _ringRadius;
        arc.Thickness = thickness;
        arc.Feather = _feather;
        return arc;
    }

    private static RectTransform CreateCenteredRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    private static float EaseOutCubic(float t)
    {
        float inverse = 1f - t;
        return 1f - inverse * inverse * inverse;
    }
}
