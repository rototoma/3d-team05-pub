using UnityEngine;

/// <summary>
/// 빛 모드 Q 시전 중 오브에서 하늘로 쏘아 올리는 빛줄기 이펙트. 원점(0,0,0)이 오브 중심이고 위(+Y)로 뻗는다.
/// 생기면 빛줄기가 빠르게 하늘 끝까지 자라고, 잠시 머문 뒤 가늘어지며 사라지고, 스스로 파괴된다.
/// 빛줄기 몸통은 이름이 Beam_으로 시작하는 자식(BeamTube 원통, 로컬 +Z가 위쪽)이다.
/// </summary>
public class LightSkyShotVFX : MonoBehaviour
{
    private const string BodyNamePrefix = "Beam_";

    // 빛줄기가 오브에서 하늘 끝까지 자라는 시간(초)
    [SerializeField] private float _growTime = 0.1f;
    // 끝까지 자란 뒤 머무는 시간(초)
    [SerializeField] private float _holdTime = 0.2f;
    // 가늘어지며 사라지는 시간(초)
    [SerializeField] private float _fadeTime = 0.25f;
    [SerializeField] private float _height = 16f;

    private Transform[] _bodies;
    private Vector3[] _baseScales;
    private float _age;

    private void Awake()
    {
        MeshRenderer[] meshes = GetComponentsInChildren<MeshRenderer>(true);
        int count = 0;
        foreach (MeshRenderer mesh in meshes)
        {
            if (mesh.name.StartsWith(BodyNamePrefix))
            {
                count++;
            }
        }

        _bodies = new Transform[count];
        _baseScales = new Vector3[count];
        int index = 0;
        foreach (MeshRenderer mesh in meshes)
        {
            if (!mesh.name.StartsWith(BodyNamePrefix))
            {
                continue;
            }

            _bodies[index] = mesh.transform;
            _baseScales[index] = mesh.transform.localScale;
            index++;
        }

        Apply(0f, 1f);
    }

    private void Update()
    {
        _age += Time.deltaTime;

        float grow = _growTime > 0f ? Mathf.Clamp01(_age / _growTime) : 1f;
        float fadeStart = _growTime + _holdTime;
        float thickness = _fadeTime > 0f ? 1f - Mathf.Clamp01((_age - fadeStart) / _fadeTime) : 1f;
        Apply(grow, thickness);

        if (_age >= fadeStart + _fadeTime)
        {
            Destroy(gameObject);
        }
    }

    // grow는 높이 비율(0~1), thickness는 굵기 비율(0~1)
    private void Apply(float grow, float thickness)
    {
        for (int i = 0; i < _bodies.Length; i++)
        {
            Vector3 scale = _baseScales[i];
            _bodies[i].localScale = new Vector3(scale.x * thickness, scale.y * thickness, _height * grow);
        }
    }
}
