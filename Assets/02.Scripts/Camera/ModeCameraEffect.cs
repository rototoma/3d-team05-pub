using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 플레이어 모드에 따라 카메라의 분위기(후처리)를 바꾼다.
/// 빛 모드는 밝고 따뜻하게, 어둠 모드는 어둡고 차갑고 침울하게 보이도록 두 가지 룩 사이를 부드럽게 오간다.
/// 후처리 Volume은 코드로 만들어 쓰므로 별도 에셋이 필요 없고, 룩 수치는 인스펙터에서 조정한다.
/// </summary>
[RequireComponent(typeof(Camera), typeof(Volume))]
public class ModeCameraEffect : MonoBehaviour
{
    [Serializable]
    private struct Look
    {
        public float postExposure;
        public float contrast;
        public float saturation;
        public Color colorFilter;
        [Range(0f, 1f)] public float vignetteIntensity;
        public float bloomIntensity;
        public Color bloomTint;
    }

    [SerializeField] private PlayerModeController _playerMode;
    [SerializeField] private float _transitionTime = 0.25f;

    [SerializeField]
    private Look _lightLook = new Look
    {
        postExposure = 0.6f,
        contrast = 5f,
        saturation = 15f,
        colorFilter = new Color(1f, 0.97f, 0.88f),
        vignetteIntensity = 0.1f,
        bloomIntensity = 0.9f,
        bloomTint = new Color(1f, 0.9f, 0.6f)
    };

    [SerializeField]
    private Look _darkLook = new Look
    {
        postExposure = -1.3f,
        contrast = 30f,
        saturation = -40f,
        colorFilter = new Color(0.6f, 0.58f, 0.82f),
        vignetteIntensity = 0.5f,
        bloomIntensity = 0.3f,
        bloomTint = new Color(0.6f, 0.4f, 1f)
    };

    private VolumeProfile _profile;
    private ColorAdjustments _colorAdjustments;
    private Vignette _vignette;
    private Bloom _bloom;

    // 0 = 빛 룩, 1 = 어둠 룩
    private float _blend;

    private void Awake()
    {
        GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing = true;

        _profile = ScriptableObject.CreateInstance<VolumeProfile>();
        _colorAdjustments = _profile.Add<ColorAdjustments>(true);
        _vignette = _profile.Add<Vignette>(true);
        _bloom = _profile.Add<Bloom>(true);

        Volume volume = GetComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = _profile;
    }

    private void Start()
    {
        _blend = TargetBlend();
        Apply(_blend);
    }

    private void Update()
    {
        float target = TargetBlend();
        if (_blend == target)
        {
            return;
        }

        _blend = Mathf.MoveTowards(_blend, target, Time.unscaledDeltaTime / _transitionTime);
        Apply(_blend);
    }

    private void OnDestroy()
    {
        Destroy(_profile);
    }

    private float TargetBlend()
    {
        return _playerMode.CurrentMode == PlayerMode.Dark ? 1f : 0f;
    }

    private void Apply(float blend)
    {
        _colorAdjustments.postExposure.value = Mathf.Lerp(_lightLook.postExposure, _darkLook.postExposure, blend);
        _colorAdjustments.contrast.value = Mathf.Lerp(_lightLook.contrast, _darkLook.contrast, blend);
        _colorAdjustments.saturation.value = Mathf.Lerp(_lightLook.saturation, _darkLook.saturation, blend);
        _colorAdjustments.colorFilter.value = Color.Lerp(_lightLook.colorFilter, _darkLook.colorFilter, blend);

        _vignette.intensity.value = Mathf.Lerp(_lightLook.vignetteIntensity, _darkLook.vignetteIntensity, blend);

        _bloom.intensity.value = Mathf.Lerp(_lightLook.bloomIntensity, _darkLook.bloomIntensity, blend);
        _bloom.tint.value = Color.Lerp(_lightLook.bloomTint, _darkLook.bloomTint, blend);
    }
}
