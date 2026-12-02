using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// 코드량이 많아지면 그때 MonsterFeedback을 API 클래스로 하고
// VfxFeedback, AudioFeedback, AnimationFeedback으로 분리
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(MonsterVfxFeddback))]
public class MonsterFeedback : MonoBehaviour
{
    private const float DamagedAnimationMinInterval = 0.3f;

    // Animator 파라미터 (문자열 비교 대신 해시 사용)
    private static readonly int TrackHash = Animator.StringToHash("Track");
    private static readonly int IdleHash = Animator.StringToHash("Idle");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int StunHash = Animator.StringToHash("Stun");
    private static readonly int DamagedHash = Animator.StringToHash("Damaged");
    private static readonly int DieHash = Animator.StringToHash("Die");

    // 돌진형 몬스터 전용 (선딜 → 돌진 루프 → 정지)
    private static readonly int ChargeRunHash = Animator.StringToHash("ChargeRun");
    private static readonly int ChargeStopHash = Animator.StringToHash("ChargeStop");
    private static readonly int WindUpSpeedHash = Animator.StringToHash("WindUpSpeed");

    // SetTrigger에서 이전 트리거를 지울 때 사용하는 목록
    private static readonly int[] TriggerHashes =
    {
        TrackHash, IdleHash, AttackHash, StunHash, DamagedHash, DieHash, ChargeRunHash, ChargeStopHash,
    };

    // URP Lit 기본 색상 프로퍼티
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Header("컴포넌트")]
    [SerializeField] private Animator _animator;
    [SerializeField] private MonsterVfxFeddback _vfxFeedback;
    [Tooltip("선택. 비워 두면 같은 오브젝트에서 찾고, 없으면 효과음 없이 동작")]
    [SerializeField] private MonsterSfxFeedback _sfxFeedback;

    [Header("사망 연출")]
    [SerializeField] private Renderer[] _renderers; // 페이드할 렌더러 (비어 있으면 자식에서 자동 수집)
    [SerializeField] private Material _fadeMaterial; // Surface Type이 Transparent인 머티리얼
    [Tooltip("텍스처 없이 머티리얼 슬롯마다 단색인 모델용 : 페이드 중에도 슬롯별 원래 색상을 유지")]
    [SerializeField] private bool _keepSlotColors;

    [Header("기절 연출")]
    [Tooltip("기절하는 동안 몸 위에 한 겹 더 그릴 반투명 흰색 머티리얼 (Team05/Monster/StunOverlay). 비워 두면 덧칠하지 않는다")]
    [SerializeField] private Material _stunOverlayMaterial;

    private Renderer[] _stunOverlays; // 몸 렌더러를 복제해 덧칠 머티리얼만 씌운 렌더러. 처음 기절할 때 만든다

    private Material[][] _originalMaterials; // 페이드 후 되돌릴 원래 머티리얼
    private UnityEngine.Rendering.ShadowCastingMode[] _originalShadowModes;
    private MaterialPropertyBlock _propertyBlock;
    private Coroutine _fadeRoutine;
    private HashSet<int> _parameterHashes; // Animator에 실제로 있는 파라미터
    private float _nextDamagedAnimationTime;

    // 패턴 전용 효과음을 재생하는 자식 피드백(거미 엘리트 등)용. 효과음이 없는 몬스터면 null
    protected MonsterSfxFeedback SfxFeedback => _sfxFeedback;

    private void Awake()
    {
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        if (_renderers == null || _renderers.Length == 0)
        {
            _renderers = GetComponentsInChildren<Renderer>();
        }

        if (_vfxFeedback == null)
        {
            _vfxFeedback = GetComponent<MonsterVfxFeddback>();
        }

        if (_sfxFeedback == null)
        {
            _sfxFeedback = GetComponent<MonsterSfxFeedback>();
        }

        _originalMaterials = new Material[_renderers.Length][];
        _originalShadowModes = new UnityEngine.Rendering.ShadowCastingMode[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++)
        {
            _originalMaterials[i] = _renderers[i].sharedMaterials;
            _originalShadowModes[i] = _renderers[i].shadowCastingMode;
        }

        _propertyBlock = new MaterialPropertyBlock();
    }

    private void OnDisable()
    {
        SetStunOverlayActive(false);
        _nextDamagedAnimationTime = 0f;

        // 페이드 도중 비활성화돼도 다음 재사용 때 원래 모습으로 나오도록
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
            RestoreMaterials();
        }
    }

    // TrackingState 진입 시 : 이동(WalkFWD) 애니메이션
    public void PlayTrack()
    {
        SetTrigger(TrackHash);
    }

    // 추적 중 사거리 안에서 쿨타임을 기다릴 때 : 제자리 대기(IdleBattle) 애니메이션.
    // Animator에 Idle 파라미터가 없는 몬스터는 이전 애니메이션을 그대로 유지한다
    public void PlayIdle()
    {
        SetTrigger(IdleHash);
    }

    // AttackState 진입 시 : 공격(Attack01) 애니메이션 + 선딜 효과음
    public void PlayAttack()
    {
        SetTrigger(AttackHash);
        _vfxFeedback.PlayAttack();

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayWindUp();
        }
    }

    // AttackState를 벗어날 때 1회. 피격·사망으로 공격이 끊겨도 호출되므로 돌진 먼지·차징·선딜 효과음도 여기서 멈춘다
    public void PlayAttackStop()
    {
        _vfxFeedback.PlayAttackStop();
        _vfxFeedback.StopChargeDust();
        _vfxFeedback.StopAttackCharge();

        if (_sfxFeedback != null)
        {
            _sfxFeedback.StopWindUp();
            _sfxFeedback.StopChargeRun();
        }
    }

    // 공격 선딜 시작 시 : 차징 VFX (발사형 몬스터). 선딜 효과음은 PlayAttack에서 재생한다
    public void PlayAttackCharge()
    {
        _vfxFeedback.PlayAttackCharge();
    }

    // 투사체를 실제로 발사한 순간 : 판정 효과음 (발사형 몬스터)
    public void PlayAttackFire()
    {
        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayStrike();
        }
    }

    // 공격 발사 시 : 차징 VFX 제거
    public void StopAttackCharge()
    {
        _vfxFeedback.StopAttackCharge();
    }

    // 공격 판정 순간 : 판정 위치에 타격 VFX (근접 몬스터의 점액 튐 등) + 판정 효과음
    public void PlayAttackHit(Vector3 position, Quaternion rotation)
    {
        _vfxFeedback.PlayAttackHit(position, rotation);

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayStrike();
        }
    }

    // DamagedState 진입 시 : 피격(GetHit) 애니메이션. 0.3초 안의 연속 피격은 트리거를 생략한다
    // playHitMotion이 false면 애니메이션은 그대로 두고 피격 VFX·효과음만 낸다 (기절 중 피격)
    public virtual void PlayDamaged(DamageInfo damageInfo, bool playHitMotion = true)
    {
        if (playHitMotion && Time.time >= _nextDamagedAnimationTime)
        {
            SetTrigger(DamagedHash);
            _nextDamagedAnimationTime = Time.time + DamagedAnimationMinInterval;
        }

        PlayHitVfx(damageInfo);

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayDamaged();
        }
    }

    // 피격 부위(damageInfo.HitPoint)에 속성별 피격 VFX만 낸다. 죽는 타격에서도 사망 연출 전에 호출한다
    public void PlayHitVfx(DamageInfo damageInfo)
    {
        _vfxFeedback.PlayDamaged(damageInfo);
    }

    // 죽는 타격 : 피격 VFX를 내고, 사망음이 늦게 나는 몬스터(MonsterSfxSO.PlayDamagedOnDeath)는 피격음도 낸다
    public void PlayKillingBlow(DamageInfo damageInfo)
    {
        PlayHitVfx(damageInfo);

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayDamagedOnDeath();
        }
    }

    // StunState 진입 시 : 피격 자세에서 멈춘 기절(Stun) 애니메이션 + 몸에 반투명 흰색 덧칠
    public void PlayStun()
    {
        SetTrigger(StunHash);
        SetStunOverlayActive(true);
    }

    // StunState를 벗어날 때 1회. 기절이 끝나거나 사망으로 끊겨도 호출된다
    public void StopStun()
    {
        SetStunOverlayActive(false);
    }

    private void SetStunOverlayActive(bool isActive)
    {
        if (_stunOverlayMaterial == null) return;

        if (_stunOverlays == null)
        {
            if (!isActive) return;

            _stunOverlays = CreateStunOverlays();
        }

        foreach (Renderer overlay in _stunOverlays)
        {
            if (overlay != null)
            {
                overlay.enabled = isActive;
            }
        }
    }

    // 몸 렌더러마다 같은 메시를 그리는 렌더러를 자식으로 만들고, 모든 서브메시에 덧칠 머티리얼을 씌운다.
    // 원래 머티리얼 배열에 덧칠 머티리얼을 덧붙이면 마지막 서브메시에만 그려지므로 렌더러를 따로 둔다.
    // 빛 스택 표식과 파티클은 몸이 아니므로 뺀다
    private Renderer[] CreateStunOverlays()
    {
        var overlays = new List<Renderer>();
        foreach (Renderer body in _renderers)
        {
            if (body == null) continue;
            if (body.GetComponentInParent<MonsterLightMark>() != null) continue;
            if (body.GetComponentInParent<ParticleSystem>() != null) continue;

            Renderer overlay = CreateStunOverlay(body);
            if (overlay != null)
            {
                overlays.Add(overlay);
            }
        }

        return overlays.ToArray();
    }

    private Renderer CreateStunOverlay(Renderer body)
    {
        Mesh mesh;
        Renderer overlay;
        var holder = new GameObject($"{body.name}_StunOverlay");
        holder.transform.SetParent(body.transform, false);

        if (body is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
        {
            mesh = skinned.sharedMesh;
            var skinnedOverlay = holder.AddComponent<SkinnedMeshRenderer>();
            skinnedOverlay.sharedMesh = mesh;
            skinnedOverlay.bones = skinned.bones;
            skinnedOverlay.rootBone = skinned.rootBone;
            skinnedOverlay.localBounds = skinned.localBounds;
            skinnedOverlay.updateWhenOffscreen = skinned.updateWhenOffscreen;
            overlay = skinnedOverlay;
        }
        else if (body is MeshRenderer && body.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
        {
            mesh = filter.sharedMesh;
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            overlay = holder.AddComponent<MeshRenderer>();
        }
        else
        {
            Destroy(holder);
            return null;
        }

        var materials = new Material[mesh.subMeshCount];
        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = _stunOverlayMaterial;
        }

        overlay.sharedMaterials = materials;
        overlay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        overlay.receiveShadows = false;
        overlay.enabled = false;
        return overlay;
    }

    // 어둠 공격으로 빛 스택이 터질 때 : 빛 폭발 VFX·효과음 (스택 폭발로 죽는 경우에도 재생)
    // 효과음은 터뜨린 스택(stack)이 최대 스택(maxStack)에 가까울수록 크게 난다
    public void PlayLightBurst(Vector3 position, int stack, int maxStack)
    {
        _vfxFeedback.PlayLightBurst(position);

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayLightBurst(stack, maxStack);
        }
    }

    // DeadState 진입 시 : 사망(Die) 애니메이션
    public virtual void PlayDie()
    {
        SetTrigger(DieHash);

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayDie();
        }
    }

    // delay 후 duration 동안 Alpha를 1 → 0으로 줄이고, 끝나면 onComplete 호출
    public void PlayDeathFade(float delay, float duration, Action onComplete)
    {
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
        }

        _fadeRoutine = StartCoroutine(DeathFadeRoutine(delay, duration, onComplete));
    }

    private IEnumerator DeathFadeRoutine(float delay, float duration, Action onComplete)
    {
        yield return new WaitForSeconds(delay);

        if (_fadeMaterial == null)
        {
            Debug.LogWarning($"{name} : _fadeMaterial이 비어 있어 페이드 없이 사라집니다.");
        }
        else
        {
            SwapToFadeMaterial();

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                SetAlpha(1f - Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            SetAlpha(0f);
        }

        // 원래 머티리얼로 되돌린 같은 프레임에 onComplete(비활성화)가 실행되므로 깜빡임 없음
        _fadeRoutine = null;
        RestoreMaterials();
        onComplete?.Invoke();
    }

    private void SwapToFadeMaterial()
    {
        foreach (Renderer r in _renderers)
        {
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = _fadeMaterial;
            }
            r.sharedMaterials = mats;

            // 그림자는 Alpha와 무관하게 진하게 남으므로 페이드 동안 끈다
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // 머티리얼 에셋을 직접 바꾸지 않고 렌더러마다 Alpha만 덮어씀 (같은 머티리얼을 쓰는 다른 몬스터에 영향 없음)
    private void SetAlpha(float alpha)
    {
        Color color = _fadeMaterial.GetColor(BaseColorId);
        color.a = alpha;

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];

            if (!_keepSlotColors)
            {
                r.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                r.SetPropertyBlock(_propertyBlock);
                continue;
            }

            // 슬롯마다 원래 머티리얼의 색상에 Alpha만 적용
            Material[] originals = _originalMaterials[i];
            for (int slot = 0; slot < originals.Length; slot++)
            {
                Color slotColor = originals[slot] != null && originals[slot].HasProperty(BaseColorId)
                    ? originals[slot].GetColor(BaseColorId)
                    : color;
                slotColor.a = alpha;

                r.GetPropertyBlock(_propertyBlock, slot);
                _propertyBlock.SetColor(BaseColorId, slotColor);
                r.SetPropertyBlock(_propertyBlock, slot);
            }
        }
    }

    private void RestoreMaterials()
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            _renderers[i].sharedMaterials = _originalMaterials[i];
            _renderers[i].shadowCastingMode = _originalShadowModes[i];
            _renderers[i].SetPropertyBlock(null);

            if (_keepSlotColors)
            {
                // 슬롯별로 덮어쓴 색상도 지움
                _propertyBlock.Clear();
                for (int slot = 0; slot < _originalMaterials[i].Length; slot++)
                {
                    _renderers[i].SetPropertyBlock(_propertyBlock, slot);
                }
            }
        }
    }

    // 돌진 선딜 중 발로 땅을 긁을 때 : 앞발 흙먼지 + 발 구르는 소리
    public void PlayPawDust()
    {
        _vfxFeedback.PlayPawDust();

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayPaw();
        }
    }

    // 돌진 Active 진입 시 : 돌진 루프(ChargeRun) 애니메이션 + 발밑 먼지 + 발굽 소리 반복
    public void PlayChargeRun()
    {
        SetTrigger(ChargeRunHash);
        _vfxFeedback.PlayChargeDust();

        if (_sfxFeedback != null)
        {
            _sfxFeedback.PlayChargeRun();
        }
    }

    // 돌진 End 진입 시 : 정지(ChargeStop) 애니메이션 + 먼지 방출 중지 + 발굽 소리 중지
    public void PlayChargeStop()
    {
        SetTrigger(ChargeStopHash);
        _vfxFeedback.StopChargeDust();

        if (_sfxFeedback != null)
        {
            _sfxFeedback.StopChargeRun();
        }
    }

    // 선딜 애니메이션이 선딜 시간과 같이 끝나도록 재생 속도 배율을 지정
    public void SetWindUpSpeed(float speed)
    {
        EnsureAnimator();

        if (HasParameter(WindUpSpeedHash))
        {
            _animator.SetFloat(WindUpSpeedHash, speed);
        }
    }

    // 소비되지 않은 이전 트리거가 남아 있으면 다음 상태에서 엉뚱한 전환이 일어나므로
    // 마지막으로 요청한 트리거 하나만 남긴다.
    // 몬스터마다 Animator에 있는 파라미터가 다르므로 없는 파라미터는 건너뛴다 (없는 파라미터를 건드리면 경고가 뜸)
    private void SetTrigger(int hash)
    {
        EnsureAnimator();

        foreach (int trigger in TriggerHashes)
        {
            if (HasParameter(trigger))
            {
                _animator.ResetTrigger(trigger);
            }
        }

        if (HasParameter(hash))
        {
            _animator.SetTrigger(hash);
        }
    }

    // Monster.Awake가 이 컴포넌트의 Awake보다 먼저 실행되어 호출될 수 있음
    private void EnsureAnimator()
    {
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }
    }

    // Animator.parameters는 호출할 때마다 배열을 새로 만들므로 처음 한 번만 읽어 둔다
    private bool HasParameter(int hash)
    {
        if (_parameterHashes == null)
        {
            _parameterHashes = new HashSet<int>();
            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                _parameterHashes.Add(parameter.nameHash);
            }
        }

        return _parameterHashes.Contains(hash);
    }
}
