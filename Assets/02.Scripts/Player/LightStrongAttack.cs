using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 빛 모드 우클릭 강공격: 광선 채널링. 우클릭을 누르는 동안 오브의 중심에서 조준점 방향(3D)으로 직선 광선을 쏜다.
/// 쿨타임과 최대 지속 시간은 없고, 우클릭을 떼거나 모드를 전환하거나 Stop()이 불리면 끝난다(그림자 난무 시작 시 Stop() 호출).
/// 궤도 광선(빛 Q)을 시전하면 우클릭을 누르고 있어도 끝나고(Cancel), 시전 애니메이션 동안은 시작하지 않는다.
/// 쏘는 동안 빛 마나를 초당 일정량 쓰고, 시작하려면 빛 마나가 일정량 이상 있어야 한다. 마나가 0이 되면 바로 끝난다(6-2 마나).
/// 채널링 중에는 이동속도가 줄고, 일반 몬스터는 광선 방향으로 밀려난다(수호자·보스 제외).
/// 수치는 기획 문서(플레이어 조작 & 전투) 기준이며 모두 미확정 값이다.
/// </summary>
[RequireComponent(typeof(PlayerAim), typeof(PlayerModeController), typeof(PlayerStatus))]
[RequireComponent(typeof(PlayerMovement), typeof(PlayerDodge))]
// 오브가 LateUpdate에서 자리를 잡은 뒤에 이펙트를 맞추려고 기본(0)보다 늦게 실행한다.
[DefaultExecutionOrder(50)]
public class LightStrongAttack : MonoBehaviour
{
    // 같은 적에게 피해가 이만큼 들어갈 때마다 빛 스택 +1, 피해 숫자 한 번 표시
    private const int HitsPerStack = 3;
    private const string UpperBodyLayerName = "UpperBody";

    private static readonly int BeamHash = Animator.StringToHash("Beam");

    [Header("Camera")]
    [SerializeField] private float _cameraShakeAmplitude = 0.06f;
    [SerializeField] private float _cameraShakeDuration = 0.12f;
    [SerializeField] private float _cameraSustainedShake = 0.03f;
    [SerializeField] private float _cameraSustainedZoom = -6f;

    [Header("Beam")]
    [SerializeField] private float _length = 16.2f;
    [SerializeField] private float _width = 1.1f;
    [SerializeField] private LayerMask _hitMask = ~0;
    [Header("Effect")]
    // 광선 이펙트(LightBeam_VFX). 씬에 있는 오브젝트나 프리팹 중 하나를 넣는다. 프리팹이면 시작할 때 하나 만든다.
    // 루트의 ParticleSystem을 넣으면 자식 파티클까지 함께 켜고 끈다.
    // 비워 두면 아래 LineRenderer(없으면 자동 생성)로 단순한 선을 그린다.
    [SerializeField] private ParticleSystem _beamVfx;
    // 이펙트 프리팹이 만들어진 기준 길이(m)·굵기 배율 1. 실제 길이·굵기는 루트 스케일로 맞춘다(파티클 Scaling Mode = Hierarchy).
    [SerializeField] private float _beamVfxBaseLength = 16.2f;
    // 광선은 오브 표면 중 조준 방향 쪽 점(접점)에서 출발한다. 피해 판정도 같은 접점에서 시작한다.
    // 오브의 눈에 보이는 반지름(m). LightOrb_Gold는 0.5m 쿼드에서 테두리가 폭의 약 39%라 0.2m이다.
    [SerializeField] private float _orbRadius = 0.2f;
    [SerializeField] private LineRenderer _beamLine;
    [SerializeField] private Material _beamMaterial;
    [SerializeField] private Color _beamColor = new Color(1f, 0.85f, 0.3f, 1f);

    [Header("Impact")]
    // 광선이 바닥·벽·몬스터에 닿은 곳에 띄우는 파직거리는 이펙트(LaserImpact_VFX). 광선이 파묻혀 잘린 단면을 가린다.
    // 광선 이펙트처럼 프리팹 에셋을 넣으면 시작할 때 _maxImpacts개를 복제해 두고 돌려 쓴다. 비워 두면 띄우지 않는다.
    // 루트의 +Z가 닿은 면의 바깥쪽을 보도록 돌린다. 루트의 ParticleSystem을 넣으면 자식 파티클까지 함께 켜고 끈다.
    [SerializeField] private ParticleSystem _impactVfx;
    // 한 번에 띄울 최대 이펙트 수(지형 단면을 따라 깔리는 것 + 몬스터마다 1개) = 시작할 때 복제해 두는 개수
    [SerializeField] private int _maxImpacts = 8;
    // 광선이 지형에 비스듬히 박혀 단면이 길어질 때, 단면을 따라 이펙트를 놓는 간격(m)
    [SerializeField] private float _impactSpacing = 0.6f;
    // 접점을 찾을 대상 레이어. 기본값은 TransparentFX·Ignore Raycast·UI·Particle·Player를 뺀 나머지다.
    [SerializeField] private LayerMask _impactMask = ~0x166;
    // 접점을 찾을 때 쓰는 구의 반지름 = 광선 폭의 절반 × 이 비율. 눈에 보이는 광선 몸통 굵기에 맞춘다.
    [SerializeField] private float _impactRadiusRate = 0.6f;
    // 접점에서 면 바깥쪽으로 띄우는 거리(m). 이펙트가 면에 파묻히지 않게 한다.
    [SerializeField] private float _impactSurfaceOffset = 0.03f;

    [Header("Wind Up")]
    // 우클릭을 누르고 마나가 충분하면 광선 자세 애니메이션과 오브 번쩍임을 먼저 보여 주고,
    // 이 시간(초)이 지난 뒤에 실제로 광선을 쏘고 마나를 쓰기 시작한다. 그 사이 우클릭을 떼면 취소된다.
    [SerializeField] private float _windUpTime = 0.25f;
    // 준비 동작을 시작할 때 오브 중심에서 크게 번쩍이는 이펙트(LightBeamFlash_VFX). 비워 두면 띄우지 않는다.
    [SerializeField] private ParticleSystem _windUpFlashVfx;

    [Header("Damage")]
    [SerializeField] private float _tickInterval = 0.06f;
    [SerializeField] private float _damageRate = 0.0453f;

    [Header("Channeling")]
    [SerializeField] private float _moveSpeedRate = 0.7f;
    [SerializeField] private float _knockbackSpeed = 2f;

    [Header("Sound")]
    private string _beamLoopSfxKey = "PlayerLightStrongLoop";
    // 광선을 쏘는 동안 위 반복음과 겹쳐 함께 반복 재생한다.
    private string _beamLoopLayerSfxKey = "PlayerLightStrongLoopDoubling";
    // 광선을 쏘기 시작하는 순간 한 번 재생한다. 반복음(_beamLoopSfxKey)과 함께 나간다.
    private string _beamCastSfxKey = "PlayerLightStrongCast";

    private readonly HashSet<IDamageable> _targets = new HashSet<IDamageable>();
    private readonly List<DamageableHit> _beamHits = new List<DamageableHit>();
    // 적마다 광선이 닿은 위치와 광선 방향. 피격 이펙트 위치로 DamageInfo에 실어 보낸다.
    private readonly Dictionary<IDamageable, (Vector3 point, Vector3 direction)> _hitInfos =
        new Dictionary<IDamageable, (Vector3 point, Vector3 direction)>();
    private readonly List<Monster> _knockbackTargets = new List<Monster>();
    private readonly Dictionary<IDamageable, TripleHit> _hitProgress = new Dictionary<IDamageable, TripleHit>();
    // 이번에 쏘는 동안 어둠 마나를 채워 준 적과 지금까지 채운 양
    private readonly HashSet<IDamageable> _manaGainedTargets = new HashSet<IDamageable>();
    private float _darkManaGained;
    // 시작할 때 복제해 둔 접점 이펙트들과 접점을 찾을 때 쓰는 버퍼
    private readonly List<ParticleSystem> _impactVfxs = new List<ParticleSystem>();
    private readonly RaycastHit[] _impactHits = new RaycastHit[16];

    private PlayerAim _aim;
    private PlayerModeController _mode;
    private PlayerStatus _status;
    private PlayerMovement _movement;
    private PlayerDodge _dodge;
    private LightOrbitalBeam _orbitalBeam;
    private Transform _rightHand;
    private OrbFollower _orb;
    private Camera _camera;
    private Animator _animator;
    private int _upperBodyLayer = -1;
    private float _defaultUpperBodyWeight;
    private InputAction _channelAction;

    private bool _isInputArmed;
    private float _tickTimer;
    private bool _ownsBeamVfx;
    private bool _ownsWindUpFlashVfx;
    private float _windUpTimer;

    private struct TripleHit
    {
        public int count;
        public float damage;
    }

    public bool IsChanneling { get; private set; }
    /// <summary>우클릭을 눌러 광선을 쏘기 전 준비 동작(애니메이션·번쩍임) 중인지</summary>
    public bool IsWindingUp { get; private set; }
    /// <summary>준비 동작 중이거나 광선을 쏘는 중이면 true. 다른 공격을 막을 때 쓴다.</summary>
    public bool IsActive => IsChanneling || IsWindingUp;

    private PlayerAugmentation Augmentation => _status.Augmentation;

    /// <summary>광선 길이(m)</summary>
    public float Length => _length;
    /// <summary>증강 "방사 형태 변형"이 반영된 광선 폭(m)</summary>
    public float Width => _width * WidthScale;

    private float WidthScale => 1f + Augmentation.GetValue(AugmentationStatType.BeamWidthRate);

    // 증강 "강화 광선": 유지 중 초당 마나 소모 배수. 증강이 없으면 1. 시작할 때 드는 마나에는 적용하지 않는다.
    private float ManaDrainMultiplier
    {
        get
        {
            float multiplier = Augmentation.GetValue(AugmentationStatType.BeamManaDrainMultiplier);
            return multiplier > 0f ? multiplier : 1f;
        }
    }

    // 피해를 주는 간격(초). 증강 "강화 광선"이 있으면 배수만큼 잦아진다.
    // 기획 문구는 "타격 간격 [1.8배]"지만 1.8배 빠르게 때리는 뜻으로 확인했다(2026-11-25).
    private float TickInterval
    {
        get
        {
            float multiplier = Augmentation.GetValue(AugmentationStatType.BeamHitIntervalMultiplier);
            return multiplier > 0f ? _tickInterval / multiplier : _tickInterval;
        }
    }

    // 오브의 중심. 오브가 없을 때만 오른손으로 대신한다. 광선은 여기서 조준 방향으로 오브 반지름만큼 나간 접점에서 출발한다.
    private Vector3 Origin
    {
        get
        {
            if (_orb == null)
            {
                _orb = GetComponentInChildren<OrbFollower>();
            }

            return _orb != null ? _orb.transform.position : _rightHand.position;
        }
    }

    /// <summary>
    /// 같은 적에게 피해가 3번 들어갈 때마다 발생한다. 빛 스택 +1과 3번 합친 피해 숫자 표시는 이 이벤트로 처리한다.
    /// </summary>
    // 빛 스택 +1은 3번째 틱의 DamageInfo.LightStackAmount로 전달한다.
    // TODO: 피해 숫자 UI를 이 이벤트로 연결한다.
    public event Action<IDamageable, float> TripleHitLanded;

    private void Awake()
    {
        _aim = GetComponent<PlayerAim>();
        _mode = GetComponent<PlayerModeController>();
        _status = GetComponent<PlayerStatus>();
        _movement = GetComponent<PlayerMovement>();
        _dodge = GetComponent<PlayerDodge>();
        _orbitalBeam = GetComponent<LightOrbitalBeam>();

        _animator = GetComponent<Animator>();
        _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
        _orb = GetComponentInChildren<OrbFollower>();
        _upperBodyLayer = _animator.GetLayerIndex(UpperBodyLayerName);
        if (_upperBodyLayer >= 0)
        {
            _defaultUpperBodyWeight = _animator.GetLayerWeight(_upperBodyLayer);
        }

        _channelAction = new InputAction("StrongAttack", InputActionType.Button, "<Mouse>/rightButton");

        if (_windUpFlashVfx != null)
        {
            // 프리팹 에셋이면 씬에 하나 만든다. 오브 위치를 매 프레임 따라가므로 자식으로 두지 않는다.
            if (!_windUpFlashVfx.gameObject.scene.IsValid())
            {
                _windUpFlashVfx = Instantiate(_windUpFlashVfx);
                _ownsWindUpFlashVfx = true;
            }

            _windUpFlashVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (_impactVfx != null)
        {
            // 프리팹 에셋을 접점 수만큼 씬에 만들어 둔다. 닿은 곳을 매 프레임 따라가므로 자식으로 두지 않는다.
            for (int i = 0; i < _maxImpacts; i++)
            {
                ParticleSystem impact = Instantiate(_impactVfx);
                impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _impactVfxs.Add(impact);
            }
        }

        if (_beamVfx != null)
        {
            // 프리팹 에셋이 들어 있으면 씬에 하나 만들어 쓴다. 플레이어와 따로 움직이도록 자식으로 두지 않는다.
            if (!_beamVfx.gameObject.scene.IsValid())
            {
                _beamVfx = Instantiate(_beamVfx);
                _ownsBeamVfx = true;
            }

            _beamVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return;
        }

        // 이펙트가 없으면 광선이 보이도록 LineRenderer를 쓰고, 연결돼 있지 않으면 만든다.
        if (_beamLine == null)
        {
            _beamLine = CreateBeamLine();
        }

        _beamLine.useWorldSpace = true;
        _beamLine.positionCount = 2;
        _beamLine.enabled = false;
    }

    private LineRenderer CreateBeamLine()
    {
        GameObject beamObject = new GameObject("LightBeam");
        beamObject.transform.SetParent(transform, false);

        LineRenderer line = beamObject.AddComponent<LineRenderer>();
        line.startWidth = _width;
        line.endWidth = _width;
        line.startColor = _beamColor;
        line.endColor = _beamColor;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        Material material = _beamMaterial;
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            material = new Material(shader) { color = _beamColor };
        }

        line.sharedMaterial = material;
        return line;
    }

    private void OnEnable()
    {
        _channelAction.Enable();
        _mode.ModeChanged += OnModeChanged;
    }

    private void OnDisable()
    {
        _mode.ModeChanged -= OnModeChanged;
        _channelAction.Disable();
        Stop();
    }

    private void OnDestroy()
    {
        _channelAction.Dispose();

        if (_ownsBeamVfx && _beamVfx != null)
        {
            Destroy(_beamVfx.gameObject);
        }

        if (_ownsWindUpFlashVfx && _windUpFlashVfx != null)
        {
            Destroy(_windUpFlashVfx.gameObject);
        }

        foreach (ParticleSystem impact in _impactVfxs)
        {
            if (impact != null)
            {
                Destroy(impact.gameObject);
            }
        }

        _impactVfxs.Clear();
    }

    // 오브가 자리를 잡은 뒤 번쩍임을 오브 중심에 붙이고, 광선 이펙트를 접점에 붙여 조준 방향으로 돌린다.
    private void LateUpdate()
    {
        if (!IsActive)
        {
            return;
        }

        if (_windUpFlashVfx != null)
        {
            _windUpFlashVfx.transform.position = Origin;
        }

        if (IsChanneling)
        {
            AlignEffects();
        }
    }

    // 오브 중심에서 본 조준 방향과, 오브 표면 중 그 방향 쪽 점(광선이 출발하는 곳)
    private bool TryGetBeamStart(out Vector3 start, out Vector3 aim)
    {
        Vector3 orbCenter = Origin;
        aim = _aim.GetAimDirection(orbCenter);
        start = orbCenter + aim * _orbRadius;
        return aim.sqrMagnitude >= 0.0001f;
    }

    private void AlignEffects()
    {
        if (!TryGetBeamStart(out Vector3 start, out Vector3 aim))
        {
            return;
        }

        if (_beamVfx != null)
        {
            _beamVfx.transform.SetPositionAndRotation(start, GetBeamRotation(start, aim));
        }

        UpdateImpacts(start, aim);
    }

    // 광선 몸통 굵기의 구를 광선 방향으로 밀어 닿는 곳마다 파직거리는 이펙트를 띄운다.
    // 몬스터는 광선이 뚫고 지나가므로 계속 찾고, 지형(몬스터가 아닌 것)에 닿으면 그 너머는 파묻혀 보이지 않으므로 거기서 멈춘다.
    // 지형에 막히지 않으면 광선의 가장 먼 끝에도 띄운다.
    private void UpdateImpacts(Vector3 start, Vector3 aim)
    {
        if (_impactVfxs.Count == 0)
        {
            return;
        }

        float radius = Width * 0.5f * _impactRadiusRate;
        int count = Physics.SphereCastNonAlloc(start, radius, aim, _impactHits, Length, _impactMask,
            QueryTriggerInteraction.Ignore);
        SortHitsByDistance(_impactHits, count);

        int used = 0;
        bool isBlocked = false;
        for (int i = 0; i < count && used < _impactVfxs.Count; i++)
        {
            RaycastHit hit = _impactHits[i];
            // 시작부터 겹쳐 있던 콜라이더는 접점을 알 수 없고, 플레이어 자신은 건너뛴다.
            if (hit.distance <= 0f || hit.collider.transform.IsChildOf(transform)) continue;

            // 잘린 단면의 가운데는 광선 중심축이 면을 뚫는 곳이다. 축이 비껴가며 몸통만 스치면 구가 닿은 곳을 쓴다.
            Vector3 point = hit.point;
            Vector3 normal = hit.normal;
            if (hit.collider.Raycast(new Ray(start, aim), out RaycastHit axisHit, Length))
            {
                point = axisHit.point;
                normal = axisHit.normal;
            }

            // 몬스터는 광선이 뚫고 지나가므로 한 곳에 띄우고 다음 접점을 계속 찾는다.
            // 광선 끝에 띄울 몫으로 마지막 한 개는 남겨 둔다.
            if (hit.collider.GetComponentInParent<IDamageable>() != null)
            {
                if (used < _impactVfxs.Count - 1)
                {
                    PlaceImpact(used, point, normal);
                    used++;
                }

                continue;
            }

            // 지형에 비스듬히 박히면 단면이 길쭉한 타원이 되므로 그 길이를 따라 여러 개 깐다. 그 너머는 파묻혀 보이지 않는다.
            used = PlaceSurfaceImpacts(used, hit.collider, start, aim, radius, point, normal);
            isBlocked = true;
            break;
        }

        // 지형에 막히지 않았으면 광선의 가장 먼 끝에도 하나 띄운다. +Z가 광선을 쏜 쪽을 보게 해 카메라 쪽으로 퍼지게 한다.
        if (!isBlocked && used < _impactVfxs.Count)
        {
            PlaceImpact(used, start + aim * Length, -aim);
            used++;
        }

        StopImpacts(used);
    }

    // 광선 몸통에서 면 쪽 가장자리(먼저 박히는 쪽)와 반대쪽 가장자리(나중에 박히는 쪽)가 면을 뚫는 두 점을 찾고,
    // 그 사이에 _impactSpacing 간격으로 이펙트를 놓는다. 다음에 쓸 이펙트 번호를 돌려준다.
    private int PlaceSurfaceImpacts(int used, Collider surface, Vector3 start, Vector3 aim, float radius,
        Vector3 center, Vector3 normal)
    {
        // 광선 축에서 면 쪽을 향하는 방향. 면을 정면으로 뚫으면 단면이 원이라 가운데 한 곳으로 충분하다.
        Vector3 towardSurface = Vector3.ProjectOnPlane(-normal, aim);
        if (towardSurface.sqrMagnitude < 0.0001f)
        {
            PlaceImpact(used, center, normal);
            return used + 1;
        }

        towardSurface = towardSurface.normalized * radius;
        Vector3 near = RaycastSurface(surface, start + towardSurface, aim, center);
        Vector3 far = RaycastSurface(surface, start - towardSurface, aim, center);

        int remaining = _impactVfxs.Count - used;
        int count = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(near, far) / _impactSpacing) + 1, 1, remaining);
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : i / (float)(count - 1);
            PlaceImpact(used, Vector3.Lerp(near, far, t), normal);
            used++;
        }

        return used;
    }

    // 광선과 나란한 선이 면을 뚫는 점. 광선 길이 안에서 닿지 않으면 fallback을 쓴다.
    private Vector3 RaycastSurface(Collider surface, Vector3 origin, Vector3 direction, Vector3 fallback)
    {
        return surface.Raycast(new Ray(origin, direction), out RaycastHit hit, Length) ? hit.point : fallback;
    }

    // 버퍼가 작아서 단순 삽입 정렬로 가까운 순서로 둔다(정렬용 할당을 피한다).
    private static void SortHitsByDistance(RaycastHit[] hits, int count)
    {
        for (int i = 1; i < count; i++)
        {
            RaycastHit current = hits[i];
            int j = i - 1;
            while (j >= 0 && hits[j].distance > current.distance)
            {
                hits[j + 1] = hits[j];
                j--;
            }

            hits[j + 1] = current;
        }
    }

    private void PlaceImpact(int index, Vector3 point, Vector3 normal)
    {
        ParticleSystem impact = _impactVfxs[index];
        if (impact == null) return;

        impact.transform.SetPositionAndRotation(point + normal * _impactSurfaceOffset, Quaternion.LookRotation(normal));
        if (!impact.isEmitting)
        {
            impact.Play(true);
        }
    }

    // from번째부터의 접점 이펙트는 새로 내보내기만 멈춰, 남은 불똥이 자연스럽게 사라지게 한다.
    private void StopImpacts(int from)
    {
        for (int i = from; i < _impactVfxs.Count; i++)
        {
            if (_impactVfxs[i] != null && _impactVfxs[i].isEmitting)
            {
                _impactVfxs[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    // 광선 이펙트의 +Z를 광선 방향으로 두고, 광선 축을 중심으로 돌려 몸통 면(이펙트의 X축 쪽 면)이 카메라를 보게 한다.
    // 납작한 면 하나를 축 기준으로 카메라에 맞춰 돌리면 어느 각도에서 봐도 원통처럼 보인다.
    private Quaternion GetBeamRotation(Vector3 start, Vector3 direction)
    {
        if (_camera == null)
        {
            _camera = Camera.main;
        }

        if (_camera != null)
        {
            Vector3 toCamera = _camera.transform.position - start;
            Vector3 side = Vector3.ProjectOnPlane(toCamera, direction);
            // 카메라가 광선 축 위에 거의 그대로 놓이면 돌릴 기준이 없으므로 기본 자세를 쓴다.
            if (side.sqrMagnitude > 0.0001f)
            {
                return Quaternion.LookRotation(direction, Vector3.Cross(direction, side));
            }
        }

        return Quaternion.LookRotation(direction);
    }

    private void Update()
    {
        // 커서가 풀린 상태의 클릭은 카메라가 커서를 다시 잠그는 데 쓰이므로 스킬 입력으로 보지 않는다.
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            Stop();
            return;
        }

        // 증강을 고르는 동안에는 광선을 끄고, 끝난 뒤 버튼을 한 번 뗀 다음부터 다시 받는다.
        if (PlayerManager.IsInputBlocked)
        {
            Stop();
            _isInputArmed = false;
            return;
        }

        // 시작할 때 이미 눌려 있던 버튼은 무시한다. 한 번 떼어진 다음 프레임부터 입력을 받는다.
        if (!_isInputArmed)
        {
            _isInputArmed = !_channelAction.IsPressed();
            return;
        }

        bool isOrbitalCasting = _orbitalBeam != null && _orbitalBeam.IsCasting;
        bool canChannel = _mode.CurrentMode == PlayerMode.Light && !_dodge.IsDodging && !isOrbitalCasting;
        bool wantsChannel = _channelAction.IsPressed() && canChannel;

        PlayerBasicStatusSO stats = _status.BasicStatus;
        if (!wantsChannel)
        {
            // 준비 동작 중에 떼거나 쓸 수 없게 되면 광선을 쏘지 않고 취소한다.
            Stop();
            return;
        }

        if (!IsActive)
        {
            // 시작하려면 빛 마나가 일정량 이상 있어야 한다. 확인되면 준비 동작부터 시작하고, 마나는 아직 쓰지 않는다.
            if (!_status.HasMana(PlayerMode.Light, stats.LightBeamMinManaToStart))
            {
                if (_channelAction.WasPressedThisFrame() && PlayerManager.Instance != null)
                {
                    PlayerManager.Instance.OnAttackFailedNoMana(PlayerMode.Light);
                }

                return;
            }

            StartWindUp();
        }

        if (IsWindingUp)
        {
            _windUpTimer += Time.deltaTime;
            if (_windUpTimer < _windUpTime) return;

            // 준비가 끝나면 다시 확인하고, 시작하는 순간 정해진 양을 한 번 쓴다(0이면 쓰지 않는다).
            IsWindingUp = false;
            if (!_status.HasMana(PlayerMode.Light, stats.LightBeamMinManaToStart)
                || !_status.TryConsumeMana(PlayerMode.Light, stats.LightBeamStartManaCost))
            {
                if (PlayerManager.Instance != null)
                {
                    PlayerManager.Instance.OnAttackFailedNoMana(PlayerMode.Light);
                }

                SetBeamAnimation(false);
                _isInputArmed = false;
                return;
            }

            StartChanneling();
        }

        if (!IsChanneling) return;

        // 빛 마나가 다 떨어지면 바로 끝낸다. 누른 채로 마나가 다시 차서 저절로 켜지지 않도록 버튼을 한 번 떼야 다시 쏠 수 있다.
        // 초당 소모량이 0이면 마나와 관계없이 계속 쏜다.
        float costPerSecond = stats.LightBeamManaCostPerSecond * ManaDrainMultiplier;
        if (costPerSecond > 0f && _status.ConsumeMana(PlayerMode.Light, costPerSecond * Time.deltaTime) <= 0f)
        {
            Stop();
            _isInputArmed = false;
            return;
        }

        UpdateChanneling();
    }

    /// <summary>
    /// 다른 스킬(궤도 광선 등)이 광선을 끊을 때 부른다. 채널링을 끝내고, 우클릭을 누른 채로 다시 켜지지 않도록
    /// 버튼을 한 번 뗀 뒤부터 다시 받는다.
    /// </summary>
    public void Cancel()
    {
        Stop();
        _isInputArmed = false;
    }

    /// <summary>채널링(또는 준비 동작)을 끝낸다. 그림자 난무 같은 다른 스킬이 시작될 때도 호출한다.</summary>
    public void Stop()
    {
        // 준비 동작 중이면 자세만 되돌린다. 번쩍임은 짧아서 그대로 끝까지 재생된다.
        if (IsWindingUp)
        {
            IsWindingUp = false;
            SetBeamAnimation(false);
            return;
        }

        if (!IsChanneling)
        {
            return;
        }

        IsChanneling = false;
        _movement.ReleaseSkillSlow(this);
        _hitProgress.Clear();
        SetBeamAnimation(false);
        SoundManager.StopLoopSfx(_beamLoopSfxKey);
        SoundManager.StopLoopSfx(_beamLoopLayerSfxKey);

        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.SetSustainedShake(0f);
            cameraController.SetSustainedZoom(0f);
        }

        // 새로 내보내기만 멈춘다. 남은 몸통·불꽃은 수명이 다하면 자연스럽게 사라진다.
        if (_beamVfx != null)
        {
            _beamVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        StopImpacts(0);

        if (_beamLine != null)
        {
            _beamLine.enabled = false;
        }
    }

    // 광선 자세 애니메이션을 시작하고 오브 중심에서 번쩍임을 터뜨린다. 광선과 마나 소모는 _windUpTime 뒤에 시작한다.
    private void StartWindUp()
    {
        IsWindingUp = true;
        _windUpTimer = 0f;
        SetBeamAnimation(true);

        if (_windUpFlashVfx != null)
        {
            _windUpFlashVfx.transform.position = Origin;
            _windUpFlashVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _windUpFlashVfx.Play(true);
        }
    }

    private void StartChanneling()
    {
        IsChanneling = true;
        _tickTimer = 0f;
        _hitProgress.Clear();
        _manaGainedTargets.Clear();
        _darkManaGained = 0f;

        _movement.ApplySkillSlow(this, _moveSpeedRate);
        SetBeamAnimation(true);
        if (!string.IsNullOrEmpty(_beamCastSfxKey))
        {
            SoundManager.PlaySfx(_beamCastSfxKey);
        }

        if (!string.IsNullOrEmpty(_beamLoopSfxKey))
        {
            SoundManager.PlayLoopSfx(_beamLoopSfxKey);
        }

        if (!string.IsNullOrEmpty(_beamLoopLayerSfxKey))
        {
            SoundManager.PlayLoopSfx(_beamLoopLayerSfxKey);
        }

        // 쏘는 동안 아주 잔잔하게 떨리고 시야가 조금 좁아진다.
        CameraController cameraController = CameraController.Instance;
        if (cameraController != null)
        {
            cameraController.Shake(_cameraShakeAmplitude, _cameraShakeDuration);
            cameraController.SetSustainedShake(_cameraSustainedShake);
            cameraController.SetSustainedZoom(_cameraSustainedZoom);
        }

        ApplyBeamVfxSize(_beamVfx);

        // 켜기 전에 자리부터 잡아 첫 프레임에 엉뚱한 곳에서 번쩍이지 않게 한다.
        AlignEffects();
        if (_beamVfx != null)
        {
            _beamVfx.Play(true);
        }

        if (_beamLine != null)
        {
            ApplyBeamLineWidth(_beamLine);
            _beamLine.enabled = true;
        }
    }

    // 증강으로 바뀐 길이·폭을 이펙트에 맞춘다.
    // 길이는 프리팹의 기준 길이에 대한 비율을 루트 z 스케일로 준다. 루트의 시작점 링은 광선 방향을 보는 납작한 면이라 z 스케일의 영향을 받지 않는다.
    // 굵기는 시작점 링은 그대로 두고 광선 몸통(루트의 자식 파티클: 빔 줄기·광채·전류 등)에만 준다.
    // 자식마다 축 방향이 달라서(빔 줄기는 X축, 광채는 Z축이 광선 방향), 광선 방향을 향한 로컬 축은 1로 두고
    // 나머지 두 축(굵기 방향)에 굵기 배율을 준다. 자식 파티클의 Scaling Mode가 Hierarchy여야 반영된다.
    private void ApplyBeamVfxSize(ParticleSystem vfx)
    {
        if (vfx == null)
        {
            return;
        }

        float lengthScale = Length / Mathf.Max(0.01f, _beamVfxBaseLength);
        float widthScale = Mathf.Max(0.01f, WidthScale);
        vfx.transform.localScale = new Vector3(1f, 1f, lengthScale);

        foreach (Transform body in vfx.transform)
        {
            if (body.GetComponent<ParticleSystem>() == null) continue;

            body.localScale = GetBodyScale(body.localRotation, widthScale);
        }
    }

    // 자식의 로컬 축 중 루트의 광선 방향(+Z)과 가장 나란한 축만 1로 두고, 나머지 축을 굵기 배율로 키운 스케일
    private static Vector3 GetBodyScale(Quaternion localRotation, float widthScale)
    {
        float alongX = Mathf.Abs(Vector3.Dot(localRotation * Vector3.right, Vector3.forward));
        float alongY = Mathf.Abs(Vector3.Dot(localRotation * Vector3.up, Vector3.forward));
        float alongZ = Mathf.Abs(Vector3.Dot(localRotation * Vector3.forward, Vector3.forward));

        if (alongX >= alongY && alongX >= alongZ)
        {
            return new Vector3(1f, widthScale, widthScale);
        }

        if (alongY >= alongZ)
        {
            return new Vector3(widthScale, 1f, widthScale);
        }

        return new Vector3(widthScale, widthScale, 1f);
    }

    private void ApplyBeamLineWidth(LineRenderer line)
    {
        if (line == null)
        {
            return;
        }

        line.startWidth = Width;
        line.endWidth = Width;
    }

    // 광선 자세 애니메이션을 켜고 끈다. 상체 레이어는 자세가 온전히 보이도록 채널링 동안 가중치를 1로 올린다.
    private void SetBeamAnimation(bool active)
    {
        _animator.SetBool(BeamHash, active);
        if (_upperBodyLayer >= 0)
        {
            _animator.SetLayerWeight(_upperBodyLayer, active ? 1f : _defaultUpperBodyWeight);
        }
    }

    private void UpdateChanneling()
    {
        // 광선은 오브 표면의 접점에서 출발한다.
        TryGetBeamStart(out Vector3 origin, out Vector3 aim);
        float length = Length;

        _targets.Clear();
        _knockbackTargets.Clear();
        _hitInfos.Clear();

        if (_beamLine != null)
        {
            _beamLine.SetPosition(0, origin);
            _beamLine.SetPosition(1, origin + aim * length);
        }

        CollectTargets(origin, aim, length);
        Knockback(aim);

        _tickTimer += Time.deltaTime;
        float tickInterval = TickInterval;
        while (_tickTimer >= tickInterval)
        {
            _tickTimer -= tickInterval;
            DealTickDamage();
        }

        // 범위에서 벗어난 적의 누적은 이어 가지 않는다.
        if (_hitProgress.Count > _targets.Count)
        {
            List<IDamageable> outOfBeam = null;
            foreach (IDamageable damageable in _hitProgress.Keys)
            {
                if (!_targets.Contains(damageable))
                {
                    outOfBeam ??= new List<IDamageable>();
                    outOfBeam.Add(damageable);
                }
            }

            if (outOfBeam != null)
            {
                foreach (IDamageable damageable in outOfBeam)
                {
                    _hitProgress.Remove(damageable);
                }
            }
        }
    }

    // 광선(길이 × 폭 상자) 안의 적을 모은다. 상자는 두께도 폭과 같게 둔다.
    private void CollectTargets(Vector3 origin, Vector3 direction, float length)
    {
        float width = Width;
        Vector3 center = origin + direction * (length * 0.5f);
        Vector3 halfExtents = new Vector3(width * 0.5f, width * 0.5f, length * 0.5f);
        // 한 적의 콜라이더가 여럿이어도 이 광선에서는 한 번만 센다.
        DamageableFinder.OverlapBox(center, halfExtents, Quaternion.LookRotation(direction), _hitMask, transform,
            _beamHits);

        foreach (DamageableHit hit in _beamHits)
        {
            IDamageable damageable = hit.Target;
            Collider collider = hit.Collider;
            if (!_targets.Add(damageable))
            {
                continue;
            }

            // 광선 축에서 적 콜라이더 중심에 가장 가까운 점을 잡고, 그 점에서 가장 가까운 콜라이더 표면을 피격 위치로 쓴다.
            Bounds bounds = collider.bounds;
            float along = Mathf.Clamp(Vector3.Dot(bounds.center - origin, direction), 0f, length);
            Vector3 axisPoint = origin + direction * along;
            _hitInfos[damageable] = (bounds.ClosestPoint(axisPoint), direction);

            // 일반 몬스터만 민다. 보스는 Monster가 아니므로 제외된다.
            // TODO: 수호자(중간 보스)도 Monster를 상속하면 여기서 제외해야 한다.
            if (damageable is Monster monster && monster.State != monster.DeadState)
            {
                _knockbackTargets.Add(monster);
            }
        }

        // TODO: 빛 수정(광선이 닿으면 발동하는 오브젝트)이 생기면 여기서 닿은 수정을 발동시킨다.
    }

    private void Knockback(Vector3 direction)
    {
        Vector3 push = direction;
        push.y = 0f;
        if (push.sqrMagnitude < 0.0001f)
        {
            return;
        }

        push.Normalize();
        foreach (Monster monster in _knockbackTargets)
        {
            if (monster.Agent != null && monster.Agent.enabled && monster.Agent.isOnNavMesh)
            {
                monster.Agent.Move(push * (_knockbackSpeed * Time.deltaTime));
            }
        }
    }

    private void DealTickDamage()
    {
        float damage = _status.AttackPower * _damageRate;

        // 피해 중 몬스터가 죽어 파괴될 수 있으므로 복사본을 돈다.
        foreach (IDamageable target in new List<IDamageable>(_targets))
        {
            if (target is UnityEngine.Object unityObject && unityObject == null)
            {
                continue;
            }

            // 이번 틱이 HitsPerStack번째면 빛 스택 +1을 피해 정보에 실어 보낸다.
            _hitProgress.TryGetValue(target, out TripleHit progress);
            bool isStackTick = progress.count + 1 >= HitsPerStack;

            _hitInfos.TryGetValue(target, out (Vector3 point, Vector3 direction) hit);
            DamageResult result = target.TakeDamage(new DamageInfo(damage, DamageType.Light,
                isStackTick ? 1 : 0, gameObject, hit.point, hit.direction));
            if (!result.IsHit)
            {
                continue;
            }

            GainDarkMana(target);
            progress.count++;
            progress.damage += damage;

            if (isStackTick)
            {
                TripleHitLanded?.Invoke(target, progress.damage);
                progress = default;
            }

            _hitProgress[target] = progress;
        }
    }

    // 적을 처음 맞힌 순간 어둠 마나를 채운다(6-2 마나). 한 번 쏘는 동안 같은 적은 1번만 세고, 수호자·문지기는 여러 명으로 센다.
    private void GainDarkMana(IDamageable target)
    {
        if (!_manaGainedTargets.Add(target)) return;

        PlayerBasicStatusSO stats = _status.BasicStatus;
        float amount = stats.LightBeamDarkManaGainPerTarget * ManaGainTarget.GetWeight(target, stats.BossManaGainWeight);
        amount = Mathf.Min(amount, stats.LightBeamMaxDarkManaGain - _darkManaGained);
        if (amount <= 0f) return;

        _darkManaGained += amount;
        _status.AddMana(PlayerMode.Dark, amount);
    }

    private void OnModeChanged(PlayerMode mode)
    {
        Stop();
    }

    private void OnDrawGizmosSelected()
    {
        if (_rightHand == null && _orb == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(Origin, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(new Vector3(0f, 0f, _length * 0.5f), new Vector3(_width, _width, _length));
    }
}
