using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬 사이를 옮길 때 화면을 검게 덮었다가(페이드 아웃) 씬을 불러온 뒤 다시 밝히는(페이드 인) 공용 전환기.
/// 사용법: SceneFader.LoadScene("ForestStage"); 씬에 배치할 필요 없이 처음 호출할 때 스스로 만들어지고 씬이 바뀌어도 유지된다.
/// Time.timeScale이 0이어도(증강 선택·런 종료 화면 등) 흐르도록 실제 시간으로 센다.
/// 전환 중에는 IsTransitioning이 true이며, 검은 화면이 UI 클릭을 막고 PlayerManager.IsInputBlocked가 플레이어 조작을 막는다.
/// </summary>
public class SceneFader : MonoBehaviour
{
    /// <summary>화면이 검게 덮이는 기본 시간(초).</summary>
    public const float DefaultFadeOutDuration = 0.5f;

    /// <summary>새 씬에서 화면이 밝아지는 기본 시간(초).</summary>
    public const float DefaultFadeInDuration = 0.6f;

    // 다른 UI보다 항상 위에 그려지도록 가장 큰 정렬 순서를 쓴다.
    private const int SortingOrder = short.MaxValue;

    // 씬을 불러온 직후 첫 프레임은 길게 걸려 페이드가 한 번에 건너뛰지 않도록 프레임당 흐르는 시간을 제한한다.
    private const float MaxFadeDeltaTime = 1f / 30f;

    private static SceneFader _instance;

    private CanvasGroup _canvasGroup;
    private Coroutine _transitionRoutine;

    /// <summary>페이드 아웃부터 페이드 인이 끝날 때까지 true.</summary>
    public static bool IsTransitioning => _instance != null && _instance._transitionRoutine != null;

    // 도메인 리로드를 끈 상태(Enter Play Mode Options)에서도 이전 플레이의 값이 남지 않게 한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    /// <summary>
    /// 화면을 검게 덮은 뒤 sceneName 씬을 불러오고, 다 불러오면 화면을 다시 밝힌다.
    /// 이미 전환 중이면 무시하고 false를 돌려준다.
    /// </summary>
    /// <param name="beforeLoad">화면이 다 덮인 뒤, 씬을 불러오기 직전에 부를 처리(플레이어 상태 저장 등).</param>
    /// <param name="startBlack">호출한 쪽에서 이미 화면을 검게 덮었으면 true. 페이드 아웃 없이 바로 검은 화면에서 시작한다.</param>
    public static bool LoadScene(string sceneName, Action beforeLoad = null, bool startBlack = false,
        float fadeOutDuration = DefaultFadeOutDuration, float fadeInDuration = DefaultFadeInDuration)
    {
        SceneFader fader = GetOrCreate();
        if (fader._transitionRoutine != null)
        {
            Debug.LogWarning($"[{nameof(SceneFader)}] 이미 씬 전환 중이라 '{sceneName}' 전환 요청을 무시합니다.");
            return false;
        }

        fader._transitionRoutine = fader.StartCoroutine(
            fader.TransitionRoutine(sceneName, beforeLoad, startBlack, fadeOutDuration, fadeInDuration));
        return true;
    }

    private static SceneFader GetOrCreate()
    {
        if (_instance != null) return _instance;

        var root = new GameObject(nameof(SceneFader));
        DontDestroyOnLoad(root);
        _instance = root.AddComponent<SceneFader>();
        _instance.BuildOverlay();
        return _instance;
    }

    // 화면 전체를 덮는 검은 이미지 하나짜리 오버레이 Canvas를 만든다.
    private void BuildOverlay()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        gameObject.AddComponent<GraphicRaycaster>();

        _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        var imageObject = new GameObject("Black", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(transform, false);

        var rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = imageObject.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;
    }

    private IEnumerator TransitionRoutine(string sceneName, Action beforeLoad, bool startBlack,
        float fadeOutDuration, float fadeInDuration)
    {
        // 전환하는 동안 검은 화면이 UI 클릭을 막는다.
        _canvasGroup.blocksRaycasts = true;

        if (startBlack)
        {
            _canvasGroup.alpha = 1f;
        }
        else
        {
            yield return Fade(_canvasGroup.alpha, 1f, fadeOutDuration);
        }

        beforeLoad?.Invoke();

        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
        if (load == null)
        {
            Debug.LogWarning($"[{nameof(SceneFader)}] 씬 '{sceneName}'을(를) 불러올 수 없습니다. Build Profiles의 씬 목록을 확인하세요.");
        }
        else
        {
            while (!load.isDone) yield return null;
        }

        // 새 씬의 Start가 돌고 첫 화면이 그려진 뒤에 밝힌다.
        yield return null;

        yield return Fade(1f, 0f, fadeInDuration);

        _canvasGroup.blocksRaycasts = false;
        _transitionRoutine = null;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (duration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxFadeDeltaTime);
                _canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }
        }

        _canvasGroup.alpha = to;
    }
}
