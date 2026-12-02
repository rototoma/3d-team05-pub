using UnityEngine;

// 거미 방적돌기에서 위로 발사되는 거미줄 한 가닥 (LineRenderer, 월드 공간)
//  - Fire    : 방적돌기에서 위쪽 고정점까지 빠르게 뻗어 나간다. 뻗는 동안 끝이 흔들리다가 팽팽해진다
//  - 유지     : 끝은 하늘의 고정점에 매달려 있고, 시작점은 방적돌기를 따라간다 (거미가 끌려 올라갈수록 줄이 짧아진다)
//  - Release : 줄이 끊어져 위쪽 끝이 방적돌기 쪽으로 감기며 사라진다
// 거미(Animator)가 본을 움직인 뒤 위치를 잡도록 LateUpdate에서 갱신한다
[RequireComponent(typeof(LineRenderer))]
public class SpiderSilkThread : MonoBehaviour
{
    private enum ThreadState
    {
        Hidden,
        Shooting,
        Attached,
        Releasing,
    }

    [Header("모양")]
    [Tooltip("줄을 이루는 점 개수. 흔들림이 부드럽게 보이려면 16 이상")]
    [SerializeField, Min(2)] private int _segments = 24;
    [Tooltip("방적돌기에서 고정점까지의 높이(m). 화면 밖까지 이어지도록 넉넉하게")]
    [SerializeField, Min(1f)] private float _anchorHeight = 30f;

    [Header("발사")]
    [Tooltip("고정점까지 뻗어 나가는 시간(초)")]
    [SerializeField, Min(0.01f)] private float _shootDuration = 0.18f;
    [Tooltip("뻗어 나가는 동안 줄이 옆으로 출렁이는 폭(m)")]
    [SerializeField, Min(0f)] private float _shootWobble = 0.6f;
    [Tooltip("출렁임의 빠르기 (초당 횟수)")]
    [SerializeField, Min(0f)] private float _wobbleFrequency = 5f;
    [Tooltip("고정된 뒤 남는 출렁임이 사라지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float _settleDuration = 0.35f;

    [Header("해제")]
    [Tooltip("줄이 끊어져 사라지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float _releaseDuration = 0.25f;

    private LineRenderer _line;
    private Transform _origin;
    private Vector3 _anchor;
    private Vector3 _side;          // 출렁임 방향 (줄에 수직인 수평 방향)
    private ThreadState _state = ThreadState.Hidden;
    private float _timer;
    private Gradient _baseGradient;

    public bool IsVisible => _state != ThreadState.Hidden;

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _line.useWorldSpace = true;
        _line.positionCount = _segments + 1;
        _baseGradient = _line.colorGradient;
        _line.enabled = false;
    }

    // origin(방적돌기) 위치에서 위쪽으로 줄을 발사한다
    public void Fire(Transform origin)
    {
        Fire(origin, _anchorHeight, attached: false);
    }

    // origin(방적돌기)에서 anchorHeight(m) 위 고정점까지 줄을 잇는다.
    // attached면 뻗어 나가는 연출 없이 이미 팽팽하게 매달린 상태로 시작한다 (등장 포효처럼 처음부터 줄에 매달려 내려올 때)
    public void Fire(Transform origin, float anchorHeight, bool attached)
    {
        if (origin == null) return;

        _origin = origin;
        _anchor = origin.position + Vector3.up * Mathf.Max(1f, anchorHeight);

        Vector3 horizontal = Vector3.ProjectOnPlane(origin.right, Vector3.up);
        _side = horizontal.sqrMagnitude > 0.0001f ? horizontal.normalized : Vector3.right;

        _state = attached ? ThreadState.Attached : ThreadState.Shooting;
        _timer = attached ? _settleDuration : 0f;
        _line.colorGradient = _baseGradient;
        _line.enabled = true;
        UpdateLine();
    }

    // 줄을 끊는다 (위쪽 끝이 방적돌기 쪽으로 감기며 사라짐)
    public void Release()
    {
        if (_state == ThreadState.Hidden || _state == ThreadState.Releasing) return;

        _state = ThreadState.Releasing;
        _timer = 0f;
    }

    public void HideImmediate()
    {
        _state = ThreadState.Hidden;
        _line.enabled = false;
    }

    private void LateUpdate()
    {
        if (_state == ThreadState.Hidden) return;

        if (_origin == null || !_origin.gameObject.activeInHierarchy)
        {
            HideImmediate();
            return;
        }

        _timer += Time.deltaTime;

        if (_state == ThreadState.Shooting && _timer >= _shootDuration)
        {
            _state = ThreadState.Attached;
            _timer = 0f;
        }
        else if (_state == ThreadState.Releasing && _timer >= _releaseDuration)
        {
            HideImmediate();
            return;
        }

        UpdateLine();
    }

    private void UpdateLine()
    {
        Vector3 start = _origin.position;
        Vector3 tip;
        float wobble;
        float alpha = 1f;

        switch (_state)
        {
            case ThreadState.Shooting:
            {
                float t = Mathf.Clamp01(_timer / _shootDuration);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);      // 빠르게 뻗고 끝에서 감속
                tip = Vector3.LerpUnclamped(start, _anchor, eased);
                wobble = _shootWobble * (1f - 0.5f * t);
                break;
            }
            case ThreadState.Attached:
            {
                tip = _anchor;
                float settle = Mathf.Clamp01(_timer / _settleDuration);
                wobble = _shootWobble * 0.5f * (1f - settle) * (1f - settle);   // 팽팽해지며 출렁임이 잦아든다
                break;
            }
            default: // Releasing
            {
                float r = Mathf.Clamp01(_timer / _releaseDuration);
                tip = Vector3.Lerp(_anchor, start, r * r);                // 끊어진 끝이 아래로 감긴다
                wobble = _shootWobble * 0.8f * r;                           // 장력이 풀려 느슨하게 출렁인다
                alpha = 1f - r;
                break;
            }
        }

        float phase = Time.time * _wobbleFrequency * Mathf.PI * 2f;
        for (int i = 0; i <= _segments; i++)
        {
            float s = (float)i / _segments;
            Vector3 point = Vector3.Lerp(start, tip, s);
            // 양 끝은 고정, 가운데가 가장 크게 흔들린다. 위로 갈수록 위상이 밀려 파동처럼 보인다
            float envelope = Mathf.Sin(s * Mathf.PI);
            point += _side * (wobble * envelope * Mathf.Sin(phase - s * 7f));
            _line.SetPosition(i, point);
        }

        if (alpha < 1f)
        {
            _line.colorGradient = WithAlpha(_baseGradient, alpha);
        }
    }

    private static Gradient WithAlpha(Gradient source, float alpha)
    {
        GradientAlphaKey[] alphaKeys = source.alphaKeys;
        for (int i = 0; i < alphaKeys.Length; i++)
        {
            alphaKeys[i].alpha *= alpha;
        }

        var gradient = new Gradient();
        gradient.SetKeys(source.colorKeys, alphaKeys);
        return gradient;
    }
}
