using TMPro;
using UnityEngine;

/// <summary>
/// 튜토리얼 안내 한 줄(문구 + 키 + 진행 횟수)을 화면 하단에 띄운다. TutorialDirector만 부른다.
/// 증강 선택처럼 게임 시간이 멈춰도 나타나고 사라지도록 실제 시간으로 페이드한다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TutorialPromptUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _promptText;
    [Tooltip("키 표시 (예: Shift). 비어 있는 단계에서는 이 오브젝트를 끈다")]
    [SerializeField] private TextMeshProUGUI _keyHintText;
    [Tooltip("진행 횟수 표시 (예: 2 / 3). 필요 횟수가 1 이하인 단계에서는 끈다")]
    [SerializeField] private TextMeshProUGUI _progressText;
    [SerializeField, Min(0.01f)] private float _fadeDuration = 0.25f;
    [Tooltip("조건을 채웠을 때 문구 색")]
    [SerializeField] private Color _completedColor = new Color(1f, 0.92f, 0.55f);

    private CanvasGroup _canvasGroup;
    private Color _defaultColor;
    private float _targetAlpha;
    // 증강 선택 보드·설정 창처럼 입력이 막힌 동안 잠시 숨긴다. 문구는 그대로 두고 풀리면 다시 보인다.
    private bool _isSuppressed;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        if (_promptText != null)
        {
            _defaultColor = _promptText.color;
        }
    }

    private void Update()
    {
        float target = _isSuppressed ? 0f : _targetAlpha;
        _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, target, Time.unscaledDeltaTime / _fadeDuration);
    }

    /// <summary>true면 문구를 지우지 않고 잠시 숨긴다. false로 되돌리면 다시 나타난다.</summary>
    public void SetSuppressed(bool isSuppressed)
    {
        _isSuppressed = isSuppressed;
    }

    public void Show(string prompt, string keyHint)
    {
        if (_promptText != null)
        {
            _promptText.text = prompt;
            _promptText.color = _defaultColor;
        }

        if (_keyHintText != null)
        {
            bool hasKey = !string.IsNullOrEmpty(keyHint);
            _keyHintText.gameObject.SetActive(hasKey);
            _keyHintText.text = keyHint;
        }

        SetProgress(0, 0);
        _targetAlpha = string.IsNullOrEmpty(prompt) ? 0f : 1f;
    }

    /// <summary>required가 1 이하면 진행 횟수를 숨긴다.</summary>
    public void SetProgress(int current, int required)
    {
        if (_progressText == null) return;

        bool visible = required > 1;
        _progressText.gameObject.SetActive(visible);
        if (visible)
        {
            _progressText.text = $"{Mathf.Min(current, required)} / {required}";
        }
    }

    public void MarkCompleted()
    {
        if (_promptText != null)
        {
            _promptText.color = _completedColor;
        }
    }

    public void Hide()
    {
        _targetAlpha = 0f;
    }
}
