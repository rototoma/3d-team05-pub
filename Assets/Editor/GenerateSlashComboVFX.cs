#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// "Free Slash VFX/Prefabs/Slash VFX.prefab" 을 베이스로 3타 콤보 이펙트 3종을 생성합니다.
///   Slash Combo 1 VFX (일반공격1) : 빠르고 작은 사선 베기, 차가운 흰/청색
///   Slash Combo 2 VFX (일반공격2) : 반대 방향 사선 베기(미러), 1타보다 크고 밝음
///   Slash Combo 3 VFX (강공격)    : 내려찍는 큰 베기 + 교차 잔상 + 불꽃 + 큰 임팩트, 따뜻한 금/주황색
///
/// 메뉴: Tools > Slash Combo VFX > Generate 3-Hit Prefabs
/// 결과: Assets/Free Slash VFX/Prefabs/Combo/ 아래에 프리팹 3개 (원본 프리팹은 수정하지 않음)
///
/// 참고: 모두 원본과 같은 구조(Particle System + Smoke + Distortion + Flying + Light + Impact)이므로
/// 기존 ParticleAnimationEvent.PlayParticle() 로 그대로 재생할 수 있습니다.
/// 방향/크기가 어색하면 아래 Spec 값(roll, flipX, scale 등)만 바꿔서 다시 Generate 하세요.
/// </summary>
public static class GenerateSlashComboVFX
{
    const string SrcPath = "Assets/Free Slash VFX/Prefabs/Slash VFX.prefab";
    const string OutDir = "Assets/Free Slash VFX/Prefabs/Combo";

    // 원본 VFX의 진행 방향은 로컬 -X 입니다(Impact가 x=-1.43 에 있음).
    // roll 은 이 진행 방향 축을 기준으로 베기 궤적을 기울이는 각도입니다.
    static readonly Vector3 RollAxis = Vector3.right;

    class Spec
    {
        public string name;
        public float roll;          // 베기 기울기 (도)
        public float flipX;         // 1 이면 슬래시 메쉬를 미러링(반대 방향 휘두르기)
        public float scale;         // 전체 크기 배율
        public float slashLife;     // 슬래시 지속 시간
        public float distLife;      // 왜곡(Distortion) 지속 시간
        public Color slashColor;
        public int smokeCount;
        public float smokeSize;
        public Color smokeColor;
        public int sparkCount;      // 0 이면 Flying 비활성
        public Color sparkColor;
        public float impactScale;
        public float impactX;       // Impact 로컬 x 위치 (원본 -1.43)
        public Color lightColor;
        public float lightIntensity;
        public float lightRange;
        public bool echo;           // 교차 잔상 슬래시 추가 (강공격)
        public float echoExtraRoll;
        public float echoDelay;
    }

    static readonly Spec[] Specs =
    {
        new Spec {
            name = "Slash Combo 1 VFX", roll = 25f, flipX = 0f, scale = 1.0f,
            slashLife = 0.30f, distLife = 0.15f,
            slashColor = new Color(0.85f, 0.95f, 1.00f, 0.80f),
            smokeCount = 18, smokeSize = 0.34f, smokeColor = new Color(0.35f, 0.38f, 0.42f, 0.40f),
            sparkCount = 0, sparkColor = Color.white,
            impactScale = 0.5f, impactX = -1.2f,
            lightColor = new Color(0.70f, 0.85f, 1.00f), lightIntensity = 0.15f, lightRange = 2f,
        },
        new Spec {
            name = "Slash Combo 2 VFX", roll = -25f, flipX = 1f, scale = 1.15f,
            slashLife = 0.34f, distLife = 0.18f,
            slashColor = new Color(0.70f, 0.88f, 1.00f, 0.85f),
            smokeCount = 28, smokeSize = 0.40f, smokeColor = new Color(0.35f, 0.38f, 0.42f, 0.45f),
            sparkCount = 12, sparkColor = new Color(0.8f, 0.92f, 1f, 1f),
            impactScale = 0.7f, impactX = -1.35f,
            lightColor = new Color(0.65f, 0.85f, 1.00f), lightIntensity = 0.20f, lightRange = 2.5f,
        },
        new Spec {
            name = "Slash Combo 3 VFX", roll = 90f, flipX = 0f, scale = 1.6f,
            slashLife = 0.50f, distLife = 0.30f,
            slashColor = new Color(1.00f, 0.72f, 0.35f, 0.90f),
            smokeCount = 80, smokeSize = 0.70f, smokeColor = new Color(0.40f, 0.33f, 0.28f, 0.50f),
            sparkCount = 45, sparkColor = new Color(1.0f, 0.80f, 0.40f, 1f),
            impactScale = 1.5f, impactX = -1.9f,
            lightColor = new Color(1.00f, 0.65f, 0.30f), lightIntensity = 0.50f, lightRange = 5f,
            echo = true, echoExtraRoll = 55f, echoDelay = 0.07f,
        },
    };

    [MenuItem("Tools/Slash Combo VFX/Generate 3-Hit Prefabs")]
    static void Generate()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(SrcPath);
        if (src == null)
        {
            Debug.LogError("원본 프리팹을 찾을 수 없습니다: " + SrcPath);
            return;
        }

        if (!AssetDatabase.IsValidFolder(OutDir))
            AssetDatabase.CreateFolder("Assets/Free Slash VFX/Prefabs", "Combo");

        foreach (var s in Specs)
            Build(src, s);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Slash Combo VFX 3종 생성 완료: " + OutDir);
    }

    static void Build(GameObject src, Spec s)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        // 최상위만 unpack: 내부의 Impact 프리팹 인스턴스는 그대로 유지
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        go.name = s.name;
        go.transform.localRotation = Quaternion.AngleAxis(s.roll, RollAxis);

        // 1) 메인 슬래시 (루트)
        var root = go.GetComponent<ParticleSystem>();
        var rm = root.main;
        rm.startLifetime = s.slashLife;
        rm.startSize = 2f * s.scale;
        rm.startColor = s.slashColor;
        var rr = root.GetComponent<ParticleSystemRenderer>();
        rr.flip = new Vector3(s.flipX, 0f, 0f);

        // 2) 왜곡
        var dist = FindPS(go, "Slash Distortion");
        if (dist != null)
        {
            var dm = dist.main;
            dm.startLifetime = s.distLife;
            dm.startSize = 2f * s.scale;
            dist.GetComponent<ParticleSystemRenderer>().flip = new Vector3(s.flipX, 0f, 0f);
        }

        // 3) 연기
        var smoke = FindPS(go, "Smoke");
        if (smoke != null)
        {
            var sm = smoke.main;
            sm.startSize = s.smokeSize;
            sm.startColor = s.smokeColor;
            var se = smoke.emission;
            se.SetBurst(0, new ParticleSystem.Burst(0f, (short)s.smokeCount));
        }

        // 4) 스파크 (Flying) - 원본은 비활성
        var fly = FindPS(go, "Flying");
        if (fly != null)
        {
            var fe = fly.emission;
            fe.enabled = s.sparkCount > 0;
            if (s.sparkCount > 0)
            {
                fe.SetBurst(0, new ParticleSystem.Burst(0f, (short)s.sparkCount));
                var fm = fly.main;
                fm.startColor = s.sparkColor;
            }
        }

        // 5) 라이트
        var light = go.GetComponentInChildren<Light>();
        if (light != null)
        {
            light.color = s.lightColor;
            light.intensity = s.lightIntensity;
            light.range = s.lightRange;
        }

        // 6) 임팩트 (중첩 프리팹)
        var impact = go.transform.Find("Impact");
        if (impact != null)
        {
            impact.localScale = Vector3.one * s.impactScale;
            var p = impact.localPosition;
            impact.localPosition = new Vector3(s.impactX, p.y, p.z);
        }

        // 7) 강공격: 교차 잔상 슬래시
        if (s.echo) AddEcho(go, root, rr, s);

        string path = OutDir + "/" + s.name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static ParticleSystem FindPS(GameObject root, string childName)
    {
        var t = root.transform.Find(childName);
        return t != null ? t.GetComponent<ParticleSystem>() : null;
    }

    static void AddEcho(GameObject go, ParticleSystem rootPs, ParticleSystemRenderer rootRenderer, Spec s)
    {
        var child = new GameObject("Slash Echo");
        child.transform.SetParent(go.transform, false);
        child.transform.localRotation = Quaternion.AngleAxis(s.echoExtraRoll, RollAxis);

        var ps = child.AddComponent<ParticleSystem>();
        var renderer = child.GetComponent<ParticleSystemRenderer>();

        UnityEditorInternal.ComponentUtility.CopyComponent(rootPs);
        UnityEditorInternal.ComponentUtility.PasteComponentValues(ps);
        UnityEditorInternal.ComponentUtility.CopyComponent(rootRenderer);
        UnityEditorInternal.ComponentUtility.PasteComponentValues(renderer);

        var m = ps.main;
        m.startDelay = s.echoDelay;
        m.startSize = 2f * s.scale * 0.8f;
        m.startLifetime = s.slashLife * 0.9f;
        m.playOnAwake = false;
        renderer.flip = new Vector3(1f, 0f, 0f);
        renderer.sortingOrder = rootRenderer.sortingOrder - 1;
    }
}
#endif
