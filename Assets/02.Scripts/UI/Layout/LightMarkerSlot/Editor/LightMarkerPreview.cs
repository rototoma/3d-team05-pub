using System;
using System.Collections.Generic;
using System.Reflection;
using DG.Tweening;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 빛 스택 마커 연출을 Play 없이 에디터에서 재생한다.
// 에디터에서는 DOTween이 스스로 돌지 않으므로 재생 중인 트윈을 직접 진행시킨다.
// 또 DOTween이 초기화되지 않은 상태라 tween.Kill()과 완료 후 자동 정리가 동작하지 않으므로, 미리보기 동안만 초기화 표시를 켠다.
// 미리보기 동안 바뀐 Image·RectTransform 값은 끝날 때 되돌리고, 연출이 만든 오브젝트는 저장되지 않게 표시했다가 지운다.
// Play 모드에 들어가거나, 스크립트를 다시 불러오거나, 씬·프리팹을 저장하기 전에는 자동으로 멈춘다.
[InitializeOnLoad]
public static class LightMarkerPreview
{
    private const float MaxDeltaTime = 0.1f;

    private struct RectState
    {
        public RectTransform Rect;
        public Vector2 AnchoredPosition;
        public Vector2 SizeDelta;
        public Vector3 LocalScale;
        public Quaternion LocalRotation;
        public bool Active;
    }

    private struct GraphicState
    {
        public Graphic Graphic;
        public Color Color;
        public Sprite Sprite;
    }

    private static readonly List<RectState> RectStates = new List<RectState>();
    private static readonly List<GraphicState> GraphicStates = new List<GraphicState>();
    private static readonly HashSet<Transform> OriginalTransforms = new HashSet<Transform>();
    private static readonly List<Tween> TweenBuffer = new List<Tween>();
    private static readonly FieldInfo InitializedField =
        typeof(DOTween).GetField("initialized", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

    private static GameObject _root;
    private static bool _running;
    private static bool _forcedInitialized;
    private static double _lastTime;

    static LightMarkerPreview()
    {
        EditorApplication.playModeStateChanged += _ => Stop();
        AssemblyReloadEvents.beforeAssemblyReload += Stop;
        EditorSceneManager.sceneSaving += (_, _) => Stop();
        PrefabStage.prefabSaving += _ => Stop();
    }

    public static bool IsRunning => _running;

    // Play 중이면 바로 실행하고, 에디터에서는 지금 상태를 기억한 뒤 실행하고 트윈을 돌린다.
    public static void Play(GameObject root, Action action)
    {
        if (root == null || action == null) return;

        if (Application.isPlaying)
        {
            action();
            return;
        }

        Stop();
        Capture(root);
        ForceInitialized(true);
        _running = true;
        _lastTime = EditorApplication.timeSinceStartup;
        EditorApplication.update += Update;

        action();
        MarkCreatedObjects();
        Repaint();
    }

    public static void Stop()
    {
        if (!_running) return;

        _running = false;
        EditorApplication.update -= Update;
        KillPlayingTweens();

        if (_root != null)
        {
            LightMarkerFX[] effects = _root.GetComponentsInChildren<LightMarkerFX>(true);
            foreach (LightMarkerFX effect in effects)
            {
                effect.Kill();
            }

            DestroyCreatedObjects();

            foreach (LightMarkerFX effect in effects)
            {
                effect.ForgetCreatedObjects();
            }

            Restore();
        }

        ForceInitialized(false);
        _root = null;
        RectStates.Clear();
        GraphicStates.Clear();
        OriginalTransforms.Clear();
        Repaint();
    }

    private static void Update()
    {
        if (_root == null)
        {
            Stop();
            return;
        }

        double now = EditorApplication.timeSinceStartup;
        float deltaTime = Mathf.Min((float)(now - _lastTime), MaxDeltaTime);
        _lastTime = now;

        // 트윈 콜백에서 새 트윈이 생길 수 있으므로 복사본을 돈다. 새 트윈은 다음 프레임부터 진행된다.
        TweenBuffer.Clear();
        List<Tween> playing = DOTween.PlayingTweens(TweenBuffer);
        if (playing != null)
        {
            Tween[] tweens = playing.ToArray();
            foreach (Tween tween in tweens)
            {
                if (tween.IsActive()) tween.ManualUpdate(deltaTime, deltaTime);
            }
        }

        MarkCreatedObjects();
        Repaint();
    }

    // 에디터에서 도는 트윈은 미리보기가 만든 것뿐이다.
    private static void KillPlayingTweens()
    {
        TweenBuffer.Clear();
        List<Tween> playing = DOTween.PlayingTweens(TweenBuffer);
        if (playing != null)
        {
            Tween[] tweens = playing.ToArray();
            foreach (Tween tween in tweens)
            {
                if (tween.IsActive()) tween.Kill();
            }
        }

        // 지연 중이거나 멈춘 트윈까지 정리한다.
        DOTween.KillAll();
    }

    // 미리보기가 켠 경우에만 되돌린다. Play 모드에 들어가기 전에 반드시 꺼야 DOTween이 정상적으로 초기화된다.
    private static void ForceInitialized(bool on)
    {
        if (InitializedField == null) return;

        if (on)
        {
            if ((bool)InitializedField.GetValue(null)) return;

            InitializedField.SetValue(null, true);
            _forcedInitialized = true;
        }
        else if (_forcedInitialized)
        {
            InitializedField.SetValue(null, false);
            _forcedInitialized = false;
        }
    }

    private static void Capture(GameObject root)
    {
        _root = root;

        foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
        {
            RectStates.Add(new RectState
            {
                Rect = rect,
                AnchoredPosition = rect.anchoredPosition,
                SizeDelta = rect.sizeDelta,
                LocalScale = rect.localScale,
                LocalRotation = rect.localRotation,
                Active = rect.gameObject.activeSelf,
            });
        }

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            OriginalTransforms.Add(child);
        }

        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            Image image = graphic as Image;
            GraphicStates.Add(new GraphicState
            {
                Graphic = graphic,
                Color = graphic.color,
                Sprite = image != null ? image.sprite : null,
            });
        }
    }

    private static void Restore()
    {
        foreach (RectState state in RectStates)
        {
            if (state.Rect == null) continue;

            state.Rect.anchoredPosition = state.AnchoredPosition;
            state.Rect.sizeDelta = state.SizeDelta;
            state.Rect.localScale = state.LocalScale;
            state.Rect.localRotation = state.LocalRotation;
            state.Rect.gameObject.SetActive(state.Active);
        }

        foreach (GraphicState state in GraphicStates)
        {
            if (state.Graphic == null) continue;

            state.Graphic.color = state.Color;
            if (state.Graphic is Image image) image.sprite = state.Sprite;
        }
    }

    // 연출이 만든 오브젝트(불꽃·조각)는 씬이나 프리팹에 저장되지 않게 한다.
    private static void MarkCreatedObjects()
    {
        if (_root == null) return;

        foreach (Transform child in _root.GetComponentsInChildren<Transform>(true))
        {
            if (!OriginalTransforms.Contains(child)) child.gameObject.hideFlags |= HideFlags.DontSave;
        }
    }

    private static void DestroyCreatedObjects()
    {
        List<GameObject> created = new List<GameObject>();
        foreach (Transform child in _root.GetComponentsInChildren<Transform>(true))
        {
            if (!OriginalTransforms.Contains(child)) created.Add(child.gameObject);
        }

        foreach (GameObject go in created)
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }
    }

    private static void Repaint()
    {
        SceneView.RepaintAll();
        EditorApplication.QueuePlayerLoopUpdate();
    }
}
