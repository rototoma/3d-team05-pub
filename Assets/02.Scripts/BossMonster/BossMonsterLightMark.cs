using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 보스의 빛 스택을 몸에 박힌 빛 알갱이로 보여준다. 스택 1개당 알갱이 1개가 켜진다.
/// 알갱이 자리는 등록한 Collider(Surface Colliders)들의 표면 위에서 고른다.
/// 각 Collider 표면에 넓이에 비례해 후보 점을 뿌리고, 최원점 샘플링으로 서로 멀리 떨어진 점부터 골라 고르게 퍼뜨린다.
/// 각 자리는 그 Collider의 Transform 기준 위치로 기억해 두었다가 LateUpdate에서 따라가므로, 뼈에 붙은 Collider라면 애니메이션을 따라 움직인다.
/// 값은 BossLightStackModule의 OnLightStackChanged 이벤트로 받는다.
/// 알갱이 외형은 재질(BossLightStackGrain_MT 등)로 정하고, 알갱이별 값은 MaterialPropertyBlock으로 넣는다.
/// </summary>
[DisallowMultipleComponent]
public class BossMonsterLightMark : MonoBehaviour
{
    private const float PhaseStep = 1.37f;      // 알갱이마다 맥동 위상을 어긋나게 할 간격
    private const int CandidateCount = 512;     // 모든 Collider 표면에 뿌릴 후보 점 수 (넓이에 비례해 나눔)
    private const int MinCandidatesPerCollider = 16;
    private const int RandomSeed = 5;           // 매번 같은 자리가 나오도록 고정

    private static readonly int StackId = Shader.PropertyToID("_Stack");
    private static readonly int MaxStacksId = Shader.PropertyToID("_MaxStacks");
    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
    private static readonly int CameraOffsetId = Shader.PropertyToID("_CameraOffset");
    private static readonly int PhaseId = Shader.PropertyToID("_Phase");
    private static readonly int AppearTimeId = Shader.PropertyToID("_AppearTime");
    private static readonly int DisappearTimeId = Shader.PropertyToID("_DisappearTime");
    private static readonly int DisappearDurationId = Shader.PropertyToID("_DisappearDuration");

    [Header("References")]
    [SerializeField] private BossLightStackModule _lightStack;

    [Header("Surface")]
    [Tooltip("알갱이를 박을 Collider. 이 Collider들의 표면 위에 알갱이를 고르게 나눠 둔다 (넓은 Collider일수록 많이).\nBox·Sphere·Capsule만 지원하며, 꺼져 있어도 된다 (피격 판정과 무관한 표시용 Collider를 따로 둬도 됨)")]
    [SerializeField] private Collider[] _surfaceColliders;

    [Header("Visual")]
    [Tooltip("알갱이 메시 (MonsterLightMark_Billboard)")]
    [SerializeField] private Mesh _grainMesh;
    [Tooltip("알갱이 재질 (BossLightStackGrain_MT)")]
    [SerializeField] private Material _grainMaterial;

    // 수치는 미확정 연출값
    [Header("Grain")]
    [Tooltip("알갱이 지름 (월드 단위)")]
    [SerializeField, Min(0.01f)] private float _grainSize = 0.35f;
    [Tooltip("Collider 표면에서 바깥쪽으로 띄우는 거리 (월드 단위). 음수면 안쪽으로 들어간다")]
    [SerializeField] private float _surfaceOffset = 0f;
    [Tooltip("카메라 쪽으로 당기는 거리 (월드 단위). 작을수록 몸에 박혀 보이고, 몸 뒤쪽 알갱이는 가려진다")]
    [SerializeField, Min(0f)] private float _cameraOffset = 0.15f;
    [SerializeField, Range(0f, 1f)] private float _opacity = 1f;

    private sealed class Slot
    {
        public Transform Anchor;        // 알갱이가 따라갈 Collider의 Transform
        public Vector3 LocalPosition;   // Anchor 기준 표면 위치
        public Vector3 LocalNormal;     // Anchor 기준 바깥 방향
        public MeshRenderer Grain;
        public bool IsShown;            // 스택상 켜져 있는지 (퇴장 연출 중이면 false)
        public float AppearTime = -1000f;   // 셰이더 _AppearTime (셰이더 _Time.y와 같은 시계, ShaderTime() 참고)
        public float DisappearTime = -1f;   // 셰이더 _DisappearTime. 음수면 퇴장 중이 아님
        public float HideAt = -1f;          // 퇴장 연출이 끝나 오브젝트를 끌 시각. 음수면 예약 없음
    }

    private struct Candidate
    {
        public Transform Anchor;
        public Vector3 WorldPosition;   // 최원점 샘플링용 (시작 시 자세 기준)
        public Vector3 LocalPosition;
        public Vector3 LocalNormal;
    }

    private readonly List<Slot> _slots = new List<Slot>();
    private Candidate[] _candidates;
    private float[] _candidateMinSqrDistances;   // 이미 고른 자리까지의 최소 거리². 고른 후보는 -1
    private MaterialPropertyBlock _properties;
    private int _visibleCount;
    private bool _isReady;

    public int SlotCount => _slots.Count;
    public int VisibleCount => _visibleCount;

    private void Awake()
    {
        if (_lightStack == null)
        {
            _lightStack = GetComponentInParent<BossLightStackModule>();
        }

        _isReady = PrepareCandidates();
    }

    private void OnEnable()
    {
        if (_lightStack == null) return;

        _lightStack.OnLightStackChanged += SetStack;

        // 보스 초기화 때의 이벤트가 구독보다 먼저 지나갔을 수 있으므로 현재 값으로 한 번 맞춘다
        SetStack(_lightStack.LightStack, _lightStack.MaxLightStack);
    }

    private void OnDisable()
    {
        if (_lightStack != null)
        {
            _lightStack.OnLightStackChanged -= SetStack;
        }

        ShowGrains(0, immediate: true);
    }

    private void LateUpdate()
    {
        float now = ShaderTime();
        foreach (Slot slot in _slots)
        {
            if (slot.Grain == null || !slot.Grain.gameObject.activeSelf) continue;

            // 퇴장 연출이 끝난 알갱이는 끈다
            if (slot.HideAt >= 0f && now >= slot.HideAt)
            {
                slot.HideAt = -1f;
                slot.Grain.gameObject.SetActive(false);
                continue;
            }

            FollowAnchor(slot);
        }
    }

    // 실행 중 인스펙터에서 연출값을 바꾸면 바로 반영한다
    private void OnValidate()
    {
        if (!Application.isPlaying || _properties == null) return;

        for (int i = 0; i < _slots.Count; i++)
        {
            ApplyGrainProperties(_slots[i], i);
        }
    }

    /// <summary>
    /// 앞에서부터 current개의 알갱이를 켜고 나머지는 끈다. 알갱이 자리는 maximum개까지 미리 만든다.
    /// </summary>
    public void SetStack(int current, int maximum)
    {
        if (!_isReady) return;

        EnsureSlots(maximum);
        ShowGrains(Mathf.Clamp(current, 0, _slots.Count));
    }

    #region Candidates

    // 등록한 Collider 표면에 넓이에 비례해 후보 점을 뿌린다
    private bool PrepareCandidates()
    {
        if (_lightStack == null || _grainMesh == null || _grainMaterial == null)
        {
            Debug.LogWarning($"[{nameof(BossMonsterLightMark)}] Light Stack, Grain Mesh, Grain Material 중 할당되지 않은 것이 있어 빛 알갱이를 표시하지 않습니다.", this);
            return false;
        }

        var colliders = new List<Collider>();
        var areas = new List<float>();
        float totalArea = 0f;
        if (_surfaceColliders != null)
        {
            foreach (Collider surface in _surfaceColliders)
            {
                if (surface == null) continue;

                float area = GetSurfaceArea(surface);
                if (area <= 0f)
                {
                    Debug.LogWarning($"[{nameof(BossMonsterLightMark)}] {surface.name}의 {surface.GetType().Name}은(는) 지원하지 않거나 크기가 0이라 건너뜁니다. Box·Sphere·Capsule만 지원합니다.", this);
                    continue;
                }

                colliders.Add(surface);
                areas.Add(area);
                totalArea += area;
            }
        }

        if (colliders.Count == 0)
        {
            Debug.LogWarning($"[{nameof(BossMonsterLightMark)}] 사용할 수 있는 Surface Collider가 없어 빛 알갱이를 표시하지 않습니다.", this);
            return false;
        }

        var random = new System.Random(RandomSeed);
        var candidates = new List<Candidate>(CandidateCount);
        for (int i = 0; i < colliders.Count; i++)
        {
            int count = Mathf.Max(MinCandidatesPerCollider, Mathf.RoundToInt(CandidateCount * areas[i] / totalArea));
            Transform anchor = colliders[i].transform;
            for (int n = 0; n < count; n++)
            {
                SampleSurface(colliders[i], random, out Vector3 worldPosition, out Vector3 worldNormal);
                candidates.Add(new Candidate
                {
                    Anchor = anchor,
                    WorldPosition = worldPosition,
                    LocalPosition = anchor.InverseTransformPoint(worldPosition),
                    LocalNormal = anchor.InverseTransformDirection(worldNormal),
                });
            }
        }

        _candidates = candidates.ToArray();
        _candidateMinSqrDistances = new float[_candidates.Length];
        for (int i = 0; i < _candidateMinSqrDistances.Length; i++)
        {
            _candidateMinSqrDistances[i] = float.MaxValue;
        }

        _properties = new MaterialPropertyBlock();
        return true;
    }

    private static float GetSurfaceArea(Collider surface)
    {
        switch (surface)
        {
            case SphereCollider sphere:
            {
                GetSphere(sphere, out _, out float radius);
                return 4f * Mathf.PI * radius * radius;
            }
            case CapsuleCollider capsule:
            {
                GetCapsule(capsule, out _, out _, out float radius, out float halfSegment);
                return 4f * Mathf.PI * radius * radius + 2f * Mathf.PI * radius * halfSegment * 2f;
            }
            case BoxCollider box:
            {
                GetBox(box, out _, out _, out Vector3 half);
                return 8f * (half.x * half.y + half.y * half.z + half.z * half.x);
            }
            default:
                return 0f;
        }
    }

    // 표면 위의 균일한 무작위 점과 바깥 방향 (월드 공간)
    private static void SampleSurface(Collider surface, System.Random random, out Vector3 position, out Vector3 normal)
    {
        switch (surface)
        {
            case SphereCollider sphere:
            {
                GetSphere(sphere, out Vector3 center, out float radius);
                normal = RandomDirection(random);
                position = center + normal * radius;
                return;
            }
            case CapsuleCollider capsule:
            {
                GetCapsule(capsule, out Vector3 center, out Vector3 axis, out float radius, out float halfSegment);
                float capArea = 4f * Mathf.PI * radius * radius;
                float sideArea = 2f * Mathf.PI * radius * halfSegment * 2f;

                if (random.NextDouble() * (capArea + sideArea) < capArea)
                {
                    // 양 끝 반구: 구 위의 점을 축 방향 부호에 따라 위·아래 끝으로 옮긴다
                    normal = RandomDirection(random);
                    float side = Vector3.Dot(normal, axis) >= 0f ? 1f : -1f;
                    position = center + axis * (halfSegment * side) + normal * radius;
                    return;
                }

                // 옆면 원통
                Vector3 tangent = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.99f ? Vector3.up : Vector3.right).normalized;
                Vector3 bitangent = Vector3.Cross(axis, tangent);
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float along = ((float)random.NextDouble() * 2f - 1f) * halfSegment;
                normal = tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle);
                position = center + axis * along + normal * radius;
                return;
            }
            case BoxCollider box:
            {
                GetBox(box, out Vector3 center, out Vector3[] axes, out Vector3 half);

                // 면 넓이에 비례해 면(축)을 고르고, 그 면 위에서 균일하게 고른다
                float areaX = half.y * half.z;
                float areaY = half.z * half.x;
                float areaZ = half.x * half.y;
                double pick = random.NextDouble() * (areaX + areaY + areaZ);
                int face = pick < areaX ? 0 : pick < areaX + areaY ? 1 : 2;
                float sign = random.NextDouble() < 0.5 ? -1f : 1f;

                position = center + axes[face] * (half[face] * sign);
                for (int i = 0; i < 3; i++)
                {
                    if (i == face) continue;

                    position += axes[i] * (((float)random.NextDouble() * 2f - 1f) * half[i]);
                }

                normal = axes[face] * sign;
                return;
            }
            default:
                position = surface.transform.position;
                normal = Vector3.up;
                return;
        }
    }

    private static void GetSphere(SphereCollider sphere, out Vector3 center, out float radius)
    {
        Vector3 scale = Abs(sphere.transform.lossyScale);
        center = sphere.transform.TransformPoint(sphere.center);
        radius = sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
    }

    // direction: 0 = X, 1 = Y, 2 = Z. 반지름은 축이 아닌 두 방향 스케일 중 큰 값을 따른다 (Unity와 동일)
    private static void GetCapsule(CapsuleCollider capsule, out Vector3 center, out Vector3 axis, out float radius, out float halfSegment)
    {
        Transform capsuleTransform = capsule.transform;
        Vector3 scale = Abs(capsuleTransform.lossyScale);
        int direction = capsule.direction;

        radius = capsule.radius * Mathf.Max(scale[(direction + 1) % 3], scale[(direction + 2) % 3]);
        halfSegment = Mathf.Max(0f, capsule.height * scale[direction] * 0.5f - radius);

        Vector3 localAxis = Vector3.zero;
        localAxis[direction] = 1f;
        axis = capsuleTransform.TransformDirection(localAxis).normalized;
        center = capsuleTransform.TransformPoint(capsule.center);
    }

    private static void GetBox(BoxCollider box, out Vector3 center, out Vector3[] axes, out Vector3 half)
    {
        Transform boxTransform = box.transform;
        Vector3 scale = Abs(boxTransform.lossyScale);

        center = boxTransform.TransformPoint(box.center);
        axes = new[] { boxTransform.right, boxTransform.up, boxTransform.forward };
        half = Vector3.Scale(Abs(box.size), scale) * 0.5f;
    }

    private static Vector3 RandomDirection(System.Random random)
    {
        float z = (float)random.NextDouble() * 2f - 1f;
        float angle = (float)random.NextDouble() * Mathf.PI * 2f;
        float ring = Mathf.Sqrt(1f - z * z);
        return new Vector3(ring * Mathf.Cos(angle), ring * Mathf.Sin(angle), z);
    }

    private static Vector3 Abs(Vector3 value)
    {
        return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    }

    #endregion

    #region Slots

    // 알갱이 자리를 count개가 될 때까지 이어서 고른다. 이미 고른 자리는 바뀌지 않는다
    private void EnsureSlots(int count)
    {
        while (_slots.Count < count)
        {
            int candidate = _slots.Count == 0 ? FindClosestToCentroid() : FindFarthestCandidate();
            if (candidate < 0) return;  // 후보를 모두 썼다

            _slots.Add(CreateSlot(_candidates[candidate], _slots.Count));
            MarkPicked(candidate);
        }
    }

    // 첫 자리는 전체 후보의 중심에 가장 가까운 점
    private int FindClosestToCentroid()
    {
        Vector3 centroid = Vector3.zero;
        foreach (Candidate candidate in _candidates)
        {
            centroid += candidate.WorldPosition;
        }

        centroid /= _candidates.Length;

        int closest = -1;
        float closestSqrDistance = float.MaxValue;
        for (int i = 0; i < _candidates.Length; i++)
        {
            float sqrDistance = (_candidates[i].WorldPosition - centroid).sqrMagnitude;
            if (sqrDistance < closestSqrDistance)
            {
                closestSqrDistance = sqrDistance;
                closest = i;
            }
        }

        return closest;
    }

    // 이미 고른 자리들에서 가장 멀리 떨어진 후보
    private int FindFarthestCandidate()
    {
        int farthest = -1;
        float farthestSqrDistance = 0f;
        for (int i = 0; i < _candidateMinSqrDistances.Length; i++)
        {
            if (_candidateMinSqrDistances[i] > farthestSqrDistance)
            {
                farthestSqrDistance = _candidateMinSqrDistances[i];
                farthest = i;
            }
        }

        return farthest;
    }

    private void MarkPicked(int picked)
    {
        Vector3 pickedPosition = _candidates[picked].WorldPosition;
        for (int i = 0; i < _candidates.Length; i++)
        {
            if (_candidateMinSqrDistances[i] < 0f) continue;

            float sqrDistance = (_candidates[i].WorldPosition - pickedPosition).sqrMagnitude;
            if (sqrDistance < _candidateMinSqrDistances[i])
            {
                _candidateMinSqrDistances[i] = sqrDistance;
            }
        }

        _candidateMinSqrDistances[picked] = -1f;
    }

    private Slot CreateSlot(Candidate candidate, int index)
    {
        var grainObject = new GameObject($"LightGrain_{index}");
        grainObject.transform.SetParent(transform, false);

        // 셰이더가 오브젝트 스케일을 크기에 곱하므로, 부모 스케일을 상쇄해 월드 스케일을 1로 맞춘다
        Vector3 parentScale = transform.lossyScale;
        grainObject.transform.localScale = new Vector3(
            1f / Mathf.Max(0.0001f, parentScale.x),
            1f / Mathf.Max(0.0001f, parentScale.y),
            1f / Mathf.Max(0.0001f, parentScale.z));

        grainObject.AddComponent<MeshFilter>().sharedMesh = _grainMesh;
        var grain = grainObject.AddComponent<MeshRenderer>();
        grain.sharedMaterial = _grainMaterial;
        grain.shadowCastingMode = ShadowCastingMode.Off;
        grain.receiveShadows = false;
        grain.lightProbeUsage = LightProbeUsage.Off;
        grain.reflectionProbeUsage = ReflectionProbeUsage.Off;

        grainObject.SetActive(false);

        var slot = new Slot
        {
            Anchor = candidate.Anchor,
            LocalPosition = candidate.LocalPosition,
            LocalNormal = candidate.LocalNormal,
            Grain = grain,
        };

        ApplyGrainProperties(slot, index);
        return slot;
    }

    #endregion

    private void ApplyGrainProperties(Slot slot, int index)
    {
        MeshRenderer grain = slot.Grain;
        if (grain == null) return;

        grain.GetPropertyBlock(_properties);
        _properties.SetFloat(StackId, 1f);      // 1/1로 두어 표시는 켜되 스택에 따라 커지지 않게 한다
        _properties.SetFloat(MaxStacksId, 1f);
        _properties.SetFloat(SizeId, _grainSize);
        _properties.SetFloat(OpacityId, _opacity);
        _properties.SetFloat(CameraOffsetId, _cameraOffset);
        _properties.SetFloat(PhaseId, index * PhaseStep);
        _properties.SetFloat(AppearTimeId, slot.AppearTime);
        _properties.SetFloat(DisappearTimeId, slot.DisappearTime);
        grain.SetPropertyBlock(_properties);

        // 셰이더가 정점을 카메라 쪽으로 옮기고 섬광을 옆으로 늘리므로 컬링되지 않게 Bounds를 넉넉히 잡는다
        grain.localBounds = new Bounds(Vector3.zero, Vector3.one * ((_cameraOffset + _grainSize * 6f) * 2f + 1f));
    }

    // 앞에서부터 count개를 켜고 나머지는 끈다.
    // 새로 켜지는 알갱이는 등장 연출을, 꺼지는 알갱이는 퇴장 연출을 재생한다. immediate면 연출 없이 바로 끈다.
    private void ShowGrains(int count, bool immediate = false)
    {
        float now = ShaderTime();
        float disappearDuration = immediate ? 0f : GetDisappearDuration();

        for (int i = 0; i < _slots.Count; i++)
        {
            Slot slot = _slots[i];
            if (slot.Grain == null) continue;

            bool shouldShow = i < count;
            if (shouldShow == slot.IsShown)
            {
                if (immediate && !shouldShow && slot.Grain.gameObject.activeSelf)
                {
                    HideNow(slot, i);   // 퇴장 연출 중이던 알갱이도 바로 끈다
                }

                continue;
            }

            slot.IsShown = shouldShow;
            if (shouldShow)
            {
                slot.AppearTime = now;
                slot.DisappearTime = -1f;
                slot.HideAt = -1f;
                ApplyGrainProperties(slot, i);
                FollowAnchor(slot);   // 켜지는 프레임에 이전 위치가 보이지 않게 먼저 옮긴다
                slot.Grain.gameObject.SetActive(true);
            }
            else if (disappearDuration > 0f)
            {
                slot.DisappearTime = now;
                slot.HideAt = now + disappearDuration;
                ApplyGrainProperties(slot, i);
            }
            else
            {
                HideNow(slot, i);
            }
        }

        _visibleCount = Mathf.Min(count, _slots.Count);
    }

    private void HideNow(Slot slot, int index)
    {
        slot.IsShown = false;
        slot.DisappearTime = -1f;
        slot.HideAt = -1f;
        ApplyGrainProperties(slot, index);
        slot.Grain.gameObject.SetActive(false);
    }

    // 퇴장 연출 길이는 재질 값을 따른다. 재질에 없으면 연출 없이 바로 끈다
    private float GetDisappearDuration()
    {
        return _grainMaterial != null && _grainMaterial.HasProperty(DisappearDurationId)
            ? _grainMaterial.GetFloat(DisappearDurationId)
            : 0f;
    }

    private void FollowAnchor(Slot slot)
    {
        if (slot.Anchor == null || slot.Grain == null) return;

        Vector3 normal = slot.Anchor.TransformDirection(slot.LocalNormal).normalized;
        slot.Grain.transform.position = slot.Anchor.TransformPoint(slot.LocalPosition) + normal * _surfaceOffset;
    }

    // URP가 셰이더 _Time.y에 넣는 값과 같은 시계 (ScriptableRenderer: 플레이 중 Time.time, 에디터 Time.realtimeSinceStartup)
    private static float ShaderTime()
    {
        return Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
    }
}
