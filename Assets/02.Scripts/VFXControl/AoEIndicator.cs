using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 범위 공격 경고 표시의 공통 기반. Decal Projector 두 개로 굴곡진 지형 표면에 그린다.
/// Ring은 전체 범위를 보여 주는 테두리이고, Fill은 진행률에 따라 채워지는 영역이다. 모양별 크기 계산은 파생 클래스가 ApplyShape에서 한다.
/// 진행률을 주는 방법은 두 가지다.
///  - 외부 구동: Show → 매 프레임 SetProgress(0~1) → Hide. 보스처럼 애니메이션 시간으로 진행률을 계산할 때 쓴다.
///  - 자체 타이머: Play(..., duration). 시간만 정하면 되는 공격에 쓰며, 다 차면 Filled를 알리고 스스로 사라진다.
/// Decal Projector는 MaterialPropertyBlock을 지원하지 않으므로, 인스턴스마다 달라지는 값은 size·pivot·fadeFactor로만 바꾼다.
/// 그래서 머티리얼은 모든 인스턴스가 공유한다. 테두리 이미지를 바꾸면 (원본 머티리얼, 이미지) 조합마다 머티리얼을 하나만 만들어 공유한다.
/// 피해 판정은 하지 않는다. 판정은 공격하는 쪽에서 같은 크기로 처리한다.
/// </summary>
[DisallowMultipleComponent]
public abstract class AoEIndicator : MonoBehaviour
{
    protected const float MinVisibleFill = 0.001f; // 이보다 작으면 Fill을 끈다(크기 0인 Decal 방지)
    protected const float MinSize = 0.01f;

    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly Dictionary<(Material, Texture), Material> RingMaterialCache = new Dictionary<(Material, Texture), Material>();

    [Header("Decals")]
    [Tooltip("테두리를 그리는 Decal Projector. 아래(-Y)를 향하도록 회전되어 있어야 한다")]
    [SerializeField] private DecalProjector _ringProjector;
    [Tooltip("진행률에 따라 채워지는 Decal Projector. 아래(-Y)를 향하도록 회전되어 있어야 한다")]
    [SerializeField] private DecalProjector _fillProjector;

    [Header("Look")]
    [Tooltip("테두리 이미지. 비워 두면 Ring 머티리얼의 Base Map을 그대로 쓴다. 모양에 맞는 이미지를 쓴다")]
    [SerializeField] private Texture _ringTexture;

    [Header("Projection")]
    [Tooltip("기준 높이 위아래로 투영하는 전체 깊이(m). 지형 높낮이 차보다 커야 하고, 너무 크면 주변 물체에도 찍힌다")]
    [Min(0.01f)]
    [SerializeField] private float _projectionDepth = 4f;

    [Header("Timing")]
    [Tooltip("진행률(0~1)에 따른 채움 비율(0~1)")]
    [SerializeField] private AnimationCurve _fillCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    [Tooltip("나타날 때 페이드 시간(초). 0이면 바로 보인다")]
    [Min(0f)]
    [SerializeField] private float _fadeInDuration = 0.1f;
    [Tooltip("Hide 후 사라지는 페이드 시간(초). 0이면 바로 사라진다")]
    [Min(0f)]
    [SerializeField] private float _fadeOutDuration = 0.15f;

    [Header("Release")]
    [Tooltip("사라진 뒤 오브젝트를 파괴한다. 풀링해서 쓰면 끄고 Released 이벤트로 반납한다")]
    [SerializeField] private bool _destroyOnRelease;

    private Material _ringSourceMaterial;
    private float _progress;
    private float _fade;
    private bool _isShowing;
    private bool _isHiding;
    private bool _isTimed;
    private float _timedDuration;
    private float _timedElapsed;

    #region Properties
    public float Progress => _progress;
    public bool IsShowing => _isShowing;
    public Texture RingTexture => _ringTexture;
    #endregion

    /// <summary>
    /// 자체 타이머로 재생할 때 채움이 끝난 순간(판정 시점)에 알린다.
    /// </summary>
    public event Action<AoEIndicator> Filled;

    /// <summary>
    /// 페이드 아웃이 끝나 오브젝트가 꺼진 직후 알린다. 풀에 반납할 때 쓴다.
    /// </summary>
    public event Action<AoEIndicator> Released;

    protected virtual void Awake()
    {
        if (_ringProjector == null || _fillProjector == null)
        {
            Debug.LogError($"[{GetType().Name}] Ring Projector 또는 Fill Projector가 비어 있습니다.", this);
            enabled = false;
            return;
        }

        _ringSourceMaterial = _ringProjector.material;
        if (_ringTexture != null)
        {
            ApplyRingTexture(_ringTexture);
        }

        // 비활성 상태로 만든 뒤 Show로 처음 켜면 Awake가 Show 도중에 불리므로, 이미 정한 크기는 덮어쓰지 않는다
        InitializeDefaultSize();
        ApplyVisuals();
    }

    protected virtual void OnDisable()
    {
        _isShowing = false;
        _isHiding = false;
        _isTimed = false;
    }

    protected virtual void Update()
    {
        if (!_isShowing) return;

        if (_isTimed && !_isHiding)
        {
            _timedElapsed += Time.deltaTime;
            SetProgress(_timedDuration > 0f ? _timedElapsed / _timedDuration : 1f);

            if (_timedElapsed >= _timedDuration)
            {
                _isTimed = false;
                Filled?.Invoke(this);
                Hide();
            }
        }

        UpdateFade();
    }

    /// <summary>
    /// 채움 진행률(0~1)을 정한다. 1이면 Fill이 테두리 전체를 채운다.
    /// </summary>
    public void SetProgress(float progress)
    {
        _progress = Mathf.Clamp01(progress);
        ApplyVisuals();
    }

    /// <summary>
    /// 테두리 이미지를 바꾼다. 같은 이미지를 쓰는 인스턴스끼리는 머티리얼을 공유한다.
    /// </summary>
    public void SetRingTexture(Texture ringTexture)
    {
        _ringTexture = ringTexture;
        if (ringTexture != null)
        {
            ApplyRingTexture(ringTexture);
        }
    }

    /// <summary>
    /// 페이드 아웃한 뒤 오브젝트를 끄고 Released를 알린다.
    /// </summary>
    public void Hide()
    {
        if (!_isShowing) return;

        _isTimed = false;
        _isHiding = true;
        if (_fadeOutDuration <= 0f)
        {
            Release();
        }
    }

    /// <summary>
    /// 페이드 없이 바로 끄고 Released를 알린다.
    /// </summary>
    public void HideImmediate()
    {
        if (!_isShowing) return;

        Release();
    }

    /// <summary>
    /// 크기가 아직 정해지지 않았으면(0 이하) 기본 크기로 채운다. Awake에서 불린다.
    /// </summary>
    protected abstract void InitializeDefaultSize();

    /// <summary>
    /// 현재 크기와 채움 비율(0~1, Fill Curve 적용 후)로 두 Projector의 size·pivot·enabled를 정한다.
    /// </summary>
    protected abstract void ApplyShape(DecalProjector ringProjector, DecalProjector fillProjector, float projectionDepth, float fillRatio);

    /// <summary>
    /// 크기와 위치를 정한 뒤 호출한다. 진행률을 0으로 되돌리고 페이드 인을 시작하며 오브젝트를 켠다.
    /// </summary>
    protected void BeginShow()
    {
        _progress = 0f;
        _fade = _fadeInDuration > 0f ? 0f : 1f;
        _isTimed = false;
        _isHiding = false;
        _isShowing = true;

        gameObject.SetActive(true);
        ApplyVisuals();
    }

    /// <summary>
    /// BeginShow 뒤에 호출한다. duration초 동안 스스로 채우고, 다 차면 Filled를 알리고 사라진다.
    /// </summary>
    protected void BeginTimer(float duration)
    {
        _isTimed = true;
        _timedDuration = Mathf.Max(0f, duration);
        _timedElapsed = 0f;
    }

    /// <summary>
    /// 크기나 채움 방식이 바뀌었을 때 호출해 Decal에 반영한다.
    /// </summary>
    protected void ApplyVisuals()
    {
        if (_ringProjector == null || _fillProjector == null) return;

        float fillRatio = Mathf.Clamp01(_fillCurve.Evaluate(_progress));
        ApplyShape(_ringProjector, _fillProjector, _projectionDepth, fillRatio);
        ApplyFade();
    }

    private void UpdateFade()
    {
        if (_isHiding)
        {
            _fade -= Time.deltaTime / _fadeOutDuration;
            if (_fade <= 0f)
            {
                Release();
                return;
            }
        }
        else if (_fade < 1f)
        {
            _fade = _fadeInDuration > 0f ? Mathf.Min(1f, _fade + Time.deltaTime / _fadeInDuration) : 1f;
        }

        ApplyFade();
    }

    private void Release()
    {
        _isShowing = false;
        _isHiding = false;
        _isTimed = false;
        _fade = 0f;
        ApplyFade();

        gameObject.SetActive(false);
        Released?.Invoke(this);

        if (_destroyOnRelease)
        {
            Destroy(gameObject);
        }
    }

    private void ApplyFade()
    {
        if (_ringProjector == null || _fillProjector == null) return;

        _ringProjector.fadeFactor = _fade;
        _fillProjector.fadeFactor = _fade;
    }

    private void ApplyRingTexture(Texture ringTexture)
    {
        Material sourceMaterial = _ringSourceMaterial;
        if (sourceMaterial == null) return;

        if (sourceMaterial.GetTexture(BaseMapId) == ringTexture)
        {
            _ringProjector.material = sourceMaterial;
            return;
        }

        (Material, Texture) key = (sourceMaterial, ringTexture);
        if (!RingMaterialCache.TryGetValue(key, out Material ringMaterial) || ringMaterial == null)
        {
            ringMaterial = new Material(sourceMaterial)
            {
                name = $"{sourceMaterial.name} ({ringTexture.name})"
            };
            ringMaterial.SetTexture(BaseMapId, ringTexture);
            RingMaterialCache[key] = ringMaterial;
        }

        _ringProjector.material = ringMaterial;
    }
}
