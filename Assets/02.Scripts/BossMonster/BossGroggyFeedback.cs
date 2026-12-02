using UnityEngine;

/// <summary>
/// 보스 그로기 연출(VFX)을 담당한다. BossGroggyModule의 그로기 이벤트를 받아 동작한다.
/// 그로기 시작: 시작 이펙트를 생성하고 아웃라인을 켠다.
/// 그로기 종료(사망으로 끊긴 경우 포함): 아웃라인을 끈다.
/// 아웃라인 색·두께·페이드는 MeshOutlineVFX에 지정된 값을 그대로 쓴다.
/// 비어 있는 슬롯은 건너뛴다 (에셋이 준비되면 인스펙터에서 연결).
/// </summary>
public class BossGroggyFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossGroggyModule _groggy;

    [Header("Groggy Start Effect")]
    [Tooltip("그로기 시작 시 한 번 생성하는 이펙트 프리팹")]
    [SerializeField] private GameObject _groggyStartEffectPrefab;
    [Tooltip("시작 이펙트를 생성할 위치. 비어 있으면 보스 위치에 생성한다")]
    [SerializeField] private Transform _effectAnchor;
    [Tooltip("생성한 시작 이펙트를 파괴하기까지의 시간(초). 이펙트 재생 시간보다 길게 잡는다")]
    [Min(0f)]
    [SerializeField] private float _startEffectLifetime = 3f;

    [Header("Outline")]
    [Tooltip("그로기 중에만 켜 둘 아웃라인. 비어 있으면 보스 하위에서 찾는다")]
    [SerializeField] private MeshOutlineVFX _outline;

    private void Awake()
    {
        if (_groggy == null)
        {
            _groggy = GetComponentInParent<BossGroggyModule>();
        }

        if (_outline == null && _groggy != null)
        {
            _outline = _groggy.GetComponentInChildren<MeshOutlineVFX>(true);
        }

        SetOutline(false);
    }

    private void OnEnable()
    {
        if (_groggy == null) return;

        _groggy.OnGroggyStarted += HandleGroggyStarted;
        _groggy.OnGroggyEnded += HandleGroggyEnded;
    }

    private void OnDisable()
    {
        if (_groggy == null) return;

        _groggy.OnGroggyStarted -= HandleGroggyStarted;
        _groggy.OnGroggyEnded -= HandleGroggyEnded;
    }

    private void HandleGroggyStarted()
    {
        SpawnStartEffect();
        SetOutline(true);
    }

    private void HandleGroggyEnded()
    {
        SetOutline(false);
    }

    private void SpawnStartEffect()
    {
        if (_groggyStartEffectPrefab == null) return;

        Transform anchor = _effectAnchor != null ? _effectAnchor : transform;
        ObjectSpawnManager.SpawnVfx(_groggyStartEffectPrefab, anchor.position, anchor.rotation, _startEffectLifetime);
    }

    private void SetOutline(bool isOn)
    {
        if (_outline == null) return;

        _outline.SetVisible(isOn);
    }
}
