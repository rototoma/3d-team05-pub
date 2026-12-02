using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 범용 디졸브 연출. 대상 Renderer의 디졸브 머티리얼 프로퍼티(기본 _DissolveAmount)를 0 → 1로 올려 메시를 사라지게 한다.
/// 상위 컨트롤러(컷신, 사망 처리 등)가 Play(초)로 진행 시간을 정하고, 사라지는 형태(가속·감속)는 이 컴포넌트의 곡선으로 정한다.
/// 대상 Renderer에는 미리 디졸브 머티리얼(Team05/Boss/Dissolve Lit 등)을 넣어 둔다.
/// 머티리얼을 갈아 끼우거나 에셋 값을 바꾸지 않고, 슬롯별 MaterialPropertyBlock에 값만 넣는다.
/// 슬롯의 기존 PropertyBlock 값(RendererColorTween의 색 등)은 그대로 유지된다.
/// </summary>
[DisallowMultipleComponent]
public class DissolveVFX : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("디졸브할 Renderer. 컴포넌트를 추가하면 자식의 Renderer로 채워진다")]
    [SerializeField] private Renderer[] _targetRenderers;
    [Tooltip("디졸브 머티리얼에서 진행도(0: 온전함, 1: 사라짐)를 받는 프로퍼티 이름")]
    [SerializeField] private string _dissolvePropertyName = "_DissolveAmount";

    [Header("Shape")]
    [Tooltip("진행 비율(가로 0~1)을 디졸브 값(세로 0~1)으로 바꾸는 곡선. 사라지는 속도 변화를 정한다")]
    [SerializeField] private AnimationCurve _dissolveCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private MaterialPropertyBlock _propertyBlock;
    private int _dissolvePropertyId;
    private bool _hasPropertyId;
    private float _dissolveAmount;
    private Coroutine _dissolveRoutine;

    /// <summary>디졸브가 끝까지 진행된 직후 한 번 호출된다.</summary>
    public event Action OnDissolveCompleted;

    public bool IsPlaying => _dissolveRoutine != null;

    /// <summary>마지막으로 넣은 디졸브 값(0: 온전함, 1: 완전히 사라짐)</summary>
    public float DissolveAmount => _dissolveAmount;

    private void Awake()
    {
        WarnInvalidTargets();
    }

    private void OnDisable()
    {
        // 꺼지면 코루틴이 멈추므로 진행 상태도 정리한다
        _dissolveRoutine = null;
    }

    /// <summary>
    /// 디졸브를 처음부터 재생한다. 이미 재생 중이면 처음부터 다시 시작한다.
    /// </summary>
    /// <param name="duration">사라지는 데 걸리는 시간(초). 0 이하면 바로 곡선의 끝 값을 넣는다</param>
    public void Play(float duration)
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning($"[{nameof(DissolveVFX)}] 비활성 상태라 디졸브를 재생할 수 없습니다.", this);
            return;
        }

        Stop();
        _dissolveRoutine = StartCoroutine(DissolveRoutine(duration));
    }

    /// <summary>재생 중인 디졸브를 현재 값에서 멈춘다.</summary>
    public void Stop()
    {
        if (_dissolveRoutine == null) return;

        StopCoroutine(_dissolveRoutine);
        _dissolveRoutine = null;
    }

    /// <summary>재생을 멈추고 메시를 온전히 보이게 되돌린다.</summary>
    public void ResetDissolve()
    {
        Stop();
        SetDissolveAmount(0f);
    }

    /// <summary>
    /// 모든 대상 Renderer의 모든 슬롯에 디졸브 값을 바로 넣는다.
    /// 슬롯마다 기존 PropertyBlock 값을 읽은 뒤 디졸브 값만 덮어쓴다.
    /// </summary>
    public void SetDissolveAmount(float amount)
    {
        _dissolveAmount = Mathf.Clamp01(amount);

        if (_targetRenderers == null) return;

        _propertyBlock ??= new MaterialPropertyBlock();
        int propertyId = GetDissolvePropertyId();

        foreach (Renderer target in _targetRenderers)
        {
            if (target == null) continue;

            int slotCount = target.sharedMaterials.Length;
            for (int i = 0; i < slotCount; i++)
            {
                target.GetPropertyBlock(_propertyBlock, i);
                _propertyBlock.SetFloat(propertyId, _dissolveAmount);
                target.SetPropertyBlock(_propertyBlock, i);
            }
        }
    }

    private IEnumerator DissolveRoutine(float duration)
    {
        if (duration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                SetDissolveAmount(EvaluateCurve(elapsed / duration));
                yield return null;
                elapsed += Time.deltaTime;
            }
        }

        SetDissolveAmount(EvaluateCurve(1f));
        _dissolveRoutine = null;
        OnDissolveCompleted?.Invoke();
    }

    private float EvaluateCurve(float progress)
    {
        return Mathf.Clamp01(_dissolveCurve.Evaluate(Mathf.Clamp01(progress)));
    }

    // 프로퍼티 이름은 인스펙터에서 바뀔 수 있으므로 처음 쓸 때 ID로 바꿔 둔다
    private int GetDissolvePropertyId()
    {
        if (!_hasPropertyId)
        {
            _dissolvePropertyId = Shader.PropertyToID(_dissolvePropertyName);
            _hasPropertyId = true;
        }

        return _dissolvePropertyId;
    }

    private void OnValidate()
    {
        _hasPropertyId = false;
    }

    // 컴포넌트를 추가하거나 인스펙터에서 Reset을 누르면 자식 Renderer로 대상을 채운다
    private void Reset()
    {
        _targetRenderers = GetComponentsInChildren<Renderer>(true);
    }

    // 디졸브 프로퍼티가 없는 머티리얼은 사라지지 않으므로 미리 알린다
    private void WarnInvalidTargets()
    {
        if (_targetRenderers == null || _targetRenderers.Length == 0)
        {
            Debug.LogWarning($"[{nameof(DissolveVFX)}] Target Renderers가 비어 있습니다.", this);
            return;
        }

        int propertyId = GetDissolvePropertyId();
        foreach (Renderer target in _targetRenderers)
        {
            if (target == null) continue;

            foreach (Material material in target.sharedMaterials)
            {
                if (material != null && !material.HasProperty(propertyId))
                {
                    Debug.LogWarning($"[{nameof(DissolveVFX)}] {target.name}의 머티리얼 '{material.name}'에 '{_dissolvePropertyName}' 프로퍼티가 없습니다. 이 부위는 사라지지 않습니다.", this);
                }
            }
        }
    }
}
