using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 모드를 전환할 때 화면 가장자리를 번쩍인다.
/// 어둠 → 빛은 밝은 노란색만, 빛 → 어둠은 진한 보라색만 번쩍이고 사라진다.
/// 오버레이 캔버스와 가장자리 텍스처는 스스로 만들기 때문에 씬에 UI를 따로 둘 필요가 없다.
/// </summary>
[RequireComponent(typeof(PlayerModeController))]
public class ModeScreenFlash : MonoBehaviour
{
    private const int TextureSize = 256;

    [Header("색")]
    [SerializeField] private Color _brightYellow = new Color(1f, 0.92f, 0.3f, 1f);
    [SerializeField] private Color _deepPurple = new Color(0.35f, 0.04f, 0.7f, 1f);

    [Header("연출")]
    // 번쩍임 전체 길이(초)
    private float _duration = 0.6f;
    // 가장 진해지기까지 걸리는 시간(초)
    private float _riseTime = 0.08f;
    // 가장 진할 때의 투명도
    private float _peakAlpha = 0.7f;
    // 가장자리 띠의 두께. 화면 짧은 변 기준 비율이며 클수록 안쪽까지 번진다.
    private float _edgeWidth = 0.1f;
    // 값이 클수록 가장자리에 몰리고 안쪽이 빨리 옅어진다.
    private float _falloff = 3.2f;
    private int _sortingOrder = 500;

    private PlayerModeController _mode;
    private RawImage _image;
    private Texture2D _texture;
    private GameObject _canvasObject;
    private Color _from;
    private Color _to;
    private float _elapsed;
    private bool _playing;

    private void Awake()
    {
        _mode = GetComponent<PlayerModeController>();
        BuildOverlay();
    }

    private void OnEnable()
    {
        _mode.ModeChanged += OnModeChanged;
    }

    private void OnDisable()
    {
        _mode.ModeChanged -= OnModeChanged;
        Stop();
    }

    private void OnDestroy()
    {
        if (_canvasObject != null)
        {
            Destroy(_canvasObject);
        }

        if (_texture != null)
        {
            Destroy(_texture);
        }
    }

    private void Update()
    {
        if (!_playing)
        {
            return;
        }

        // 일시정지·증강 선택 중에도 끝까지 재생되도록 실제 시간을 쓴다.
        _elapsed += Time.unscaledDeltaTime;
        float t = _duration > 0f ? Mathf.Clamp01(_elapsed / _duration) : 1f;
        if (t >= 1f)
        {
            Stop();
            return;
        }

        Color color = Color.Lerp(_from, _to, Mathf.SmoothStep(0f, 1f, t));
        float rise = _riseTime > 0f ? Mathf.Clamp01(_elapsed / _riseTime) : 1f;
        float fadeStart = _duration > 0f ? _riseTime / _duration : 0f;
        float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeStart, 1f, t));
        color.a = _peakAlpha * rise * fade;
        _image.color = color;
    }

    private void OnModeChanged(PlayerMode mode)
    {
        bool toDark = mode == PlayerMode.Dark;
        // 들어가는 모드의 색 하나만 번쩍이고 사라진다. 어둠 → 빛은 노랑, 빛 → 어둠은 보라.
        _from = toDark ? _deepPurple : _brightYellow;
        _to = _from;
        _elapsed = 0f;
        _playing = true;
        _image.enabled = true;
        Color start = _from;
        start.a = 0f;
        _image.color = start;
    }

    private void Stop()
    {
        _playing = false;
        if (_image != null)
        {
            _image.enabled = false;
        }
    }

    private void BuildOverlay()
    {
        _canvasObject = new GameObject("ModeScreenFlashCanvas");
        Canvas canvas = _canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = _sortingOrder;

        GameObject imageObject = new GameObject("EdgeFlash");
        imageObject.transform.SetParent(_canvasObject.transform, false);
        _image = imageObject.AddComponent<RawImage>();
        _image.raycastTarget = false;
        _image.texture = CreateEdgeTexture();

        RectTransform rect = _image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _image.enabled = false;
    }

    // 가운데는 투명하고 가장자리로 갈수록 진해지는 흰색 텍스처. 색은 RawImage 색으로 입힌다.
    private Texture2D CreateEdgeTexture()
    {
        _texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            float v = (y + 0.5f) / TextureSize;
            for (int x = 0; x < TextureSize; x++)
            {
                float u = (x + 0.5f) / TextureSize;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                float strength = Mathf.Pow(1f - Mathf.Clamp01(edge / _edgeWidth), _falloff);
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(strength * 255f));
            }
        }

        _texture.SetPixels32(pixels);
        _texture.Apply(false, true);
        return _texture;
    }
}