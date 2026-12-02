using UnityEngine;

/// <summary>
/// 플레이어 모드에 따라 Directional Light의 색을 바꾼다.
/// 빛 모드는 #FFE394, 어둠 모드는 #000080이며, 짧은 시간 동안 부드럽게 오간다.
/// </summary>
[RequireComponent(typeof(Light))]
public class ModeLightColor : MonoBehaviour
{
    [SerializeField] private PlayerModeController _playerMode;
    [SerializeField] private Color _lightColor = new Color32(0xFF, 0xE3, 0x94, 0xFF);
    [SerializeField] private Color _darkColor = new Color32(0x00, 0x00, 0x80, 0xFF);
    // 색이 바뀌는 데 걸리는 시간(초). 0이면 즉시 바뀐다.
    [SerializeField] private float _transitionTime = 0.25f;

    private Light _sun;
    // 0 = 빛 색, 1 = 어둠 색
    private float _blend;

    private void Awake()
    {
        _sun = GetComponent<Light>();
    }

    private void Start()
    {
        _blend = TargetBlend();
        ApplyColor();
    }

    private void Update()
    {
        float target = TargetBlend();
        if (_blend == target)
        {
            return;
        }

        float step = _transitionTime > 0f ? Time.unscaledDeltaTime / _transitionTime : 1f;
        _blend = Mathf.MoveTowards(_blend, target, step);
        ApplyColor();
    }

    private float TargetBlend()
    {
        if (_playerMode == null)
        {
            return _blend;
        }

        return _playerMode.CurrentMode == PlayerMode.Dark ? 1f : 0f;
    }

    private void ApplyColor()
    {
        _sun.color = Color.Lerp(_lightColor, _darkColor, _blend);
    }
}
