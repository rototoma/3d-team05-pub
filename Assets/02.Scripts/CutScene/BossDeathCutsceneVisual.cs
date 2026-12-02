using System.Collections;
using UnityEngine;

/// <summary>
/// 보스 사망 컷신 연출 제어. Timeline이 연출 타이밍을 정하고, 이 컴포넌트가 실제 연출 컴포넌트를 움직인다.
/// Timeline의 Signal Emitter → Signal Receiver에서 아래 public 함수를 호출한다.
/// - PlayDissolve(초): 보스 메시를 주어진 시간 동안 디졸브시키고, 사라지는 경계에서 입자를 함께 날린다 (Signal Receiver에서 float 인자로 시간 입력)
/// - ResetDissolve(): 디졸브를 되돌려 보스를 다시 보이게 하고, 남은 입자를 지운다 (컷신을 처음부터 다시 재생할 때)
/// - UseLightParticleColor() / UseDarkParticleColor(): 입자 색을 속성 색으로 바꾼다 (기본값은 빛 속성 색)
/// 코드에서는 SetParticleColor(Color) / SetParticleAttribute(DamageType)로 입자 색을 정할 수 있다.
/// 디졸브가 끝나면 보스 몸에서 나오던 이펙트(불씨·용암·연기)는 새 입자만 멈추고, 이미 나온 입자는 수명대로 사라지게 둔다.
/// PlayDeathAttribute(속성): 보스가 어둠 속성으로 죽었으면 메시를 어둠 속성 색으로 시작해 빛 속성 색으로 되돌린다 (컷신 시작 시 코드에서 호출)
/// </summary>
public class BossDeathCutsceneVisual : MonoBehaviour
{
    [Header("VFX")]
    [Tooltip("컷신 보스 메시를 사라지게 하는 디졸브 연출")]
    [SerializeField] private DissolveVFX _dissolveVFX;
    [Tooltip("디졸브 경계에서 떨어져 나와 바람에 날리는 입자 연출")]
    [SerializeField] private DissolveParticleVFX _dissolveParticle;
    [Tooltip("보스 몸에서 계속 나오는 이펙트(Embers, Dripping Lava, Smoke). 디졸브가 끝나면 방출을 멈춘다")]
    [SerializeField] private ParticleSystem[] _bodyParticles;

    [Header("Attribute Color")]
    [Tooltip("보스 메시의 속성 머티리얼 슬롯 색을 트위닝하는 컴포넌트")]
    [SerializeField] private RendererColorTween _colorTween;
    [Tooltip("속성별 메시 색. 게임 보스와 같은 에셋을 쓴다")]
    [SerializeField] private BossAttributeVisualSO _attributeVisual;
    [Tooltip("어둠 속성으로 죽었을 때 빛 속성 색으로 돌아오기 시작할 때까지의 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _lightRestoreDelay = 1f;
    [Tooltip("어둠 속성 색에서 빛 속성 색으로 돌아오는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _lightRestoreDuration = 2.5f;

    private Coroutine _lightRestoreRoutine;

    private void OnEnable()
    {
        if (_dissolveVFX != null)
        {
            _dissolveVFX.OnDissolveCompleted += StopBodyParticles;
        }
    }

    private void OnDisable()
    {
        if (_dissolveVFX != null)
        {
            _dissolveVFX.OnDissolveCompleted -= StopBodyParticles;
        }
    }

    private void Awake()
    {
        if (_dissolveVFX == null)
        {
            _dissolveVFX = GetComponentInChildren<DissolveVFX>(true);
        }

        if (_dissolveParticle == null)
        {
            _dissolveParticle = GetComponentInChildren<DissolveParticleVFX>(true);
        }

        if (_dissolveVFX == null)
        {
            Debug.LogError($"[{nameof(BossDeathCutsceneVisual)}] Dissolve VFX가 할당되지 않았습니다.", this);
        }

        if (_dissolveParticle == null)
        {
            Debug.LogWarning($"[{nameof(BossDeathCutsceneVisual)}] Dissolve Particle이 할당되지 않아 디졸브 입자를 재생하지 않습니다.", this);
        }
    }

    /// <summary>보스 메시를 duration초 동안 디졸브시키고, 사라지는 경계에서 입자를 날린다.</summary>
    public void PlayDissolve(float duration)
    {
        if (_dissolveVFX == null) return;

        _dissolveVFX.Play(duration);
        if (_dissolveParticle != null)
        {
            _dissolveParticle.Play();
        }
    }

    /// <summary>디졸브를 되돌려 보스 메시를 다시 보이게 하고, 남은 입자를 지운다.</summary>
    public void ResetDissolve()
    {
        if (_dissolveParticle != null)
        {
            _dissolveParticle.Clear();
        }

        PlayBodyParticles();
        SetMeshAttributeColor(DamageType.Light);

        if (_dissolveVFX == null) return;

        _dissolveVFX.ResetDissolve();
    }

    /// <summary>
    /// 죽은 순간의 보스 속성에 맞춰 메시 색을 정한다. 어둠 속성이면 어둠 속성 색으로 시작해 잠시 뒤 빛 속성 색으로 트위닝하고,
    /// 그 밖의 속성이면 빛 속성 색 그대로 둔다. 컷신 보스가 켜진 뒤에 부른다.
    /// </summary>
    public void PlayDeathAttribute(DamageType deathAttribute)
    {
        StopLightRestore();

        if (deathAttribute != DamageType.Dark)
        {
            SetMeshAttributeColor(DamageType.Light);
            return;
        }

        SetMeshAttributeColor(DamageType.Dark);
        _lightRestoreRoutine = StartCoroutine(RestoreLightColor());
    }

    private IEnumerator RestoreLightColor()
    {
        yield return new WaitForSeconds(_lightRestoreDelay);

        _lightRestoreRoutine = null;
        if (_colorTween == null || _attributeVisual == null) yield break;
        if (!_attributeVisual.TryGetMeshColors(DamageType.Light, out Color baseColor, out Color emissionColor)) yield break;

        _colorTween.TweenTo(baseColor, emissionColor, _lightRestoreDuration);
    }

    private void SetMeshAttributeColor(DamageType attribute)
    {
        if (_colorTween == null || _attributeVisual == null) return;
        if (!_attributeVisual.TryGetMeshColors(attribute, out Color baseColor, out Color emissionColor)) return;

        _colorTween.SetColors(baseColor, emissionColor);
    }

    private void StopLightRestore()
    {
        if (_lightRestoreRoutine == null) return;

        StopCoroutine(_lightRestoreRoutine);
        _lightRestoreRoutine = null;
    }

    // 새 입자만 멈춘다. 이미 나온 입자는 남은 수명 동안 원래 페이드대로 사라진다
    private void StopBodyParticles()
    {
        if (_bodyParticles == null) return;

        foreach (ParticleSystem body in _bodyParticles)
        {
            if (body != null)
            {
                body.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void PlayBodyParticles()
    {
        if (_bodyParticles == null) return;

        foreach (ParticleSystem body in _bodyParticles)
        {
            if (body != null && !body.isPlaying)
            {
                body.Play(true);
            }
        }
    }

    /// <summary>앞으로 날릴 디졸브 입자의 색을 바꾼다.</summary>
    public void SetParticleColor(Color color)
    {
        if (_dissolveParticle == null) return;

        _dissolveParticle.SetColor(color);
    }

    /// <summary>앞으로 날릴 디졸브 입자의 색을 속성 색으로 바꾼다.</summary>
    public void SetParticleAttribute(DamageType attribute)
    {
        if (_dissolveParticle == null) return;

        _dissolveParticle.SetAttribute(attribute);
    }

    /// <summary>Timeline Signal Receiver용. 디졸브 입자를 빛 속성 색으로 바꾼다.</summary>
    public void UseLightParticleColor()
    {
        SetParticleAttribute(DamageType.Light);
    }

    /// <summary>Timeline Signal Receiver용. 디졸브 입자를 어둠 속성 색으로 바꾼다.</summary>
    public void UseDarkParticleColor()
    {
        SetParticleAttribute(DamageType.Dark);
    }
}
