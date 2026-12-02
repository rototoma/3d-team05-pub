using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 모드에 맞춰 무기 오브젝트를 켜고 끈다. 빛 모드는 빛 구슬, 어둠 모드는 검만 보인다.
/// 모드를 바꾸면 사라지는 무기가 쪼개져 먼지로 흩어지는 이펙트를 낸 뒤, 새 무기가 나타나며 밝은 오라가 감싼다.
/// </summary>
[RequireComponent(typeof(PlayerModeController))]
public class PlayerWeaponSwitcher : MonoBehaviour
{
    // 검이 이보다 짧게 측정되면 메시 계산을 믿지 않고 트랜스폼 기준으로 대신한다(m).
    private const float MinBladeLength = 0.05f;

    [Header("Weapons")]
    [SerializeField] private GameObject _lightWeapon;
    [SerializeField] private GameObject _darkWeapon;

    [Header("어둠 → 빛 VFX (검이 쪼개지고, 오브를 오라가 감싼다)")]
    [FormerlySerializedAs("_swordShatterPrefab")]
    [SerializeField] private GameObject _darkToLightShatterPrefab;
    [FormerlySerializedAs("_orbAuraPrefab")]
    [SerializeField] private GameObject _darkToLightAuraPrefab;

    [Header("빛 → 어둠 VFX (오브가 사라지는 이펙트는 월드에 남고, 검이 생기는 이펙트는 손을 따라간다)")]
    // 사라지는 오브 자리에 월드 공간으로 남는 이펙트. 파티클은 World 시뮬레이션 공간이어야 한다.
    [FormerlySerializedAs("_lightToDarkAuraPrefab")]
    [SerializeField] private GameObject _lightToDarkOrbVanishPrefab;
    // 검이 나타날 때 칼날 위치에 만들어 검 오브젝트의 자식으로 붙이는 이펙트. 파티클은 Local 시뮬레이션 공간이어야 손을 따라간다.
    [FormerlySerializedAs("_lightToDarkShatterPrefab")]
    [SerializeField] private GameObject _lightToDarkSwordCreatePrefab;

    [Header("전환 VFX 공통")]
    // 이전 무기가 쪼개진 뒤 새 무기가 나타나기까지의 시간(초)
    [FormerlySerializedAs("_orbAppearDelay")]
    [SerializeField] private float _appearDelay = 0.15f;
    // 이펙트 오브젝트를 지우기까지의 시간(초). 프리팹의 가장 긴 파티클보다 길어야 한다.
    [SerializeField] private float _shatterLifetime = 3.5f;
    [SerializeField] private float _auraLifetime = 2.5f;

    [Header("빛 → 어둠 VFX 크기")]
    // 오브가 사라질 때·검이 생길 때 각 프리팹에 곱하는 크기. 프리팹을 그 무기 크기에 맞춰 만들었다면 1이다.
    [SerializeField] private float _lightToDarkOrbVanishScale = 1f;
    [SerializeField] private float _lightToDarkSwordCreateScale = 1f;

    private PlayerModeController _mode;
    private Coroutine _showRoutine;
    private GameObject _activeAura;
    private Mesh _bakeMesh;
    private readonly List<Vector3> _bakedVertices = new List<Vector3>();

    private void Awake()
    {
        _mode = GetComponent<PlayerModeController>();
    }

    private void OnEnable()
    {
        _mode.ModeChanged += OnModeChanged;
        Apply(_mode.CurrentMode, false);
    }

    private void OnDisable()
    {
        _mode.ModeChanged -= OnModeChanged;
        _showRoutine = null;
    }

    private void OnDestroy()
    {
        if (_bakeMesh != null)
        {
            Destroy(_bakeMesh);
        }
    }

    private void OnModeChanged(PlayerMode mode)
    {
        Apply(mode, true);
    }

    private void Apply(PlayerMode mode, bool playEffects)
    {
        // 전환이 빨리 반복돼도 이전 등장 연출이 남지 않게 정리한다.
        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
            _showRoutine = null;
        }

        if (_activeAura != null)
        {
            Destroy(_activeAura);
            _activeAura = null;
        }

        bool toDark = mode == PlayerMode.Dark;
        GameObject incoming = toDark ? _darkWeapon : _lightWeapon;
        GameObject outgoing = toDark ? _lightWeapon : _darkWeapon;

        bool outgoingWasVisible = playEffects && outgoing != null && outgoing.activeInHierarchy;
        if (outgoingWasVisible)
        {
            SpawnShatter(outgoing);
        }

        SetActive(outgoing, false);
        if (playEffects && incoming != null)
        {
            SetActive(incoming, false);
            _showRoutine = StartCoroutine(ShowWeapon(incoming, outgoingWasVisible ? _appearDelay : 0f));
        }
        else
        {
            SetActive(incoming, true);
        }
    }

    private IEnumerator ShowWeapon(GameObject weapon, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        weapon.SetActive(true);

        // OrbFollower·애니메이션이 첫 프레임에 손 위치로 옮긴 뒤에 오라를 붙인다.
        yield return null;
        SpawnAura(weapon);
        _showRoutine = null;
    }

    private void SpawnShatter(GameObject weapon)
    {
        bool isSword = weapon == _darkWeapon;
        GameObject prefab = isSword ? _darkToLightShatterPrefab : _lightToDarkOrbVanishPrefab;
        if (prefab == null)
        {
            return;
        }

        Vector3 center;
        Vector3 axis;
        float scale = 1f;
        if (isSword)
        {
            GetBladePose(out center, out axis);
        }
        else
        {
            // 오브가 사라진 자리에 부모 없이 월드에 남긴다. 플레이어가 움직여도 이펙트는 따라가지 않는다.
            center = weapon.transform.position;
            axis = transform.forward;
            scale = _lightToDarkOrbVanishScale;
        }

        GameObject effect = Instantiate(prefab, center, Quaternion.LookRotation(axis));
        if (!Mathf.Approximately(scale, 1f))
        {
            ScaleEffect(effect, scale);
        }

        Destroy(effect, _shatterLifetime);
    }

    private void SpawnAura(GameObject weapon)
    {
        if (weapon == _darkWeapon)
        {
            SpawnSwordAura();
            return;
        }

        if (_darkToLightAuraPrefab == null)
        {
            return;
        }

        Transform orb = weapon.transform;
        _activeAura = Instantiate(_darkToLightAuraPrefab, orb);
        _activeAura.transform.localPosition = Vector3.zero;
        _activeAura.transform.localRotation = Quaternion.identity;

        // 오브가 0.5배로 줄어 있어도 이펙트는 월드 크기 그대로 보이게 한다.
        float scale = orb.lossyScale.x;
        if (scale > 0.0001f)
        {
            _activeAura.transform.localScale = Vector3.one / scale;
        }

        Destroy(_activeAura, _auraLifetime);
    }

    // 검이 나타날 때: 칼날 중앙에 이펙트를 만들고 검 오브젝트의 자식으로 붙여 검을 따라가게 한다.
    private void SpawnSwordAura()
    {
        if (_lightToDarkSwordCreatePrefab == null)
        {
            return;
        }

        GetBladePose(out Vector3 center, out Vector3 axis);
        _activeAura = Instantiate(_lightToDarkSwordCreatePrefab, center, Quaternion.LookRotation(axis));
        if (!Mathf.Approximately(_lightToDarkSwordCreateScale, 1f))
        {
            ScaleEffect(_activeAura, _lightToDarkSwordCreateScale);
        }

        // 검 오브젝트의 자식으로 붙여 검(손)을 따라가게 한다. 월드 위치·회전·크기는 그대로 유지한다.
        _activeAura.transform.SetParent(_darkWeapon.transform, true);

        Destroy(_activeAura, _auraLifetime);
    }

    // 프리팹의 파티클은 자기 스케일만 따르므로, 루트 스케일이 반영되도록 계층 스케일 모드로 바꾼 뒤 키운다.
    private static void ScaleEffect(GameObject effect, float scale)
    {
        foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = system.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        effect.transform.localScale = Vector3.one * scale;
    }

    // 검의 월드 중심과 칼날 방향. 스킨드 메시를 구워서 가장 먼 두 정점을 양 끝으로 본다.
    private void GetBladePose(out Vector3 center, out Vector3 axis)
    {
        Transform swordTransform = _darkWeapon.transform;
        center = swordTransform.position;
        axis = swordTransform.forward;

        SkinnedMeshRenderer skinned = _darkWeapon.GetComponentInChildren<SkinnedMeshRenderer>();
        if (skinned == null)
        {
            GetStaticBladePose(out center, out axis);
            return;
        }

        if (_bakeMesh == null)
        {
            _bakeMesh = new Mesh();
        }

        skinned.BakeMesh(_bakeMesh);
        _bakeMesh.GetVertices(_bakedVertices);
        if (_bakedVertices.Count == 0)
        {
            center = skinned.bounds.center;
            return;
        }

        Transform meshTransform = skinned.transform;
        Vector3 centroid = Vector3.zero;
        for (int i = 0; i < _bakedVertices.Count; i++)
        {
            centroid += meshTransform.TransformPoint(_bakedVertices[i]);
        }

        centroid /= _bakedVertices.Count;
        Vector3 tipA = FarthestPointFrom(meshTransform, centroid);
        Vector3 tipB = FarthestPointFrom(meshTransform, tipA);

        Vector3 blade = tipA - tipB;
        if (blade.magnitude < MinBladeLength)
        {
            center = skinned.bounds.center;
            return;
        }

        center = (tipA + tipB) * 0.5f;
        axis = blade.normalized;
    }

    // 스킨드가 아닌 일반 메시 검: 메시 경계에서 가장 긴 로컬 축을 칼날 방향으로 본다.
    private void GetStaticBladePose(out Vector3 center, out Vector3 axis)
    {
        Transform swordTransform = _darkWeapon.transform;
        center = swordTransform.position;
        axis = swordTransform.forward;

        MeshFilter filter = _darkWeapon.GetComponentInChildren<MeshFilter>();
        if (filter == null || filter.sharedMesh == null)
        {
            Renderer meshRenderer = _darkWeapon.GetComponentInChildren<Renderer>();
            if (meshRenderer != null)
            {
                center = meshRenderer.bounds.center;
            }

            return;
        }

        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 size = bounds.size;
        Vector3 localAxis = Vector3.forward;
        if (size.y >= size.x && size.y >= size.z)
        {
            localAxis = Vector3.up;
        }
        else if (size.x >= size.z)
        {
            localAxis = Vector3.right;
        }

        Transform meshTransform = filter.transform;
        center = meshTransform.TransformPoint(bounds.center);
        axis = meshTransform.TransformDirection(localAxis).normalized;
    }

    private Vector3 FarthestPointFrom(Transform meshTransform, Vector3 origin)
    {
        Vector3 farthest = origin;
        float best = -1f;
        for (int i = 0; i < _bakedVertices.Count; i++)
        {
            Vector3 point = meshTransform.TransformPoint(_bakedVertices[i]);
            float distance = (point - origin).sqrMagnitude;
            if (distance > best)
            {
                best = distance;
                farthest = point;
            }
        }

        return farthest;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null)
        {
            target.SetActive(active);
        }
    }
}
