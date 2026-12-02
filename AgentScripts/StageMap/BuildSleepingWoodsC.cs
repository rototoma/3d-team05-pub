using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Team05.StageMap.Tools
{
    // 잠든 숲 C안(뒤틀린 순환 숲) 블록아웃.
    // A안 씬(Test_Stage_Map)을 Test_Stage_Map_C로 복제한 뒤, 지형·바위·다리·기믹·기준점만 C안으로 바꾼다.
    // 외곽 절벽·숲·조명·미리보기 캐릭터·카메라는 A안 것을 그대로 쓴다. A안 씬과 에셋은 건드리지 않는다.
    // 수치 원본: Docs/StageMap/Concepts/2026-11-10/design-brief-c.md, render-plan-c.py (모두 제안값)
    public static class BuildSleepingWoodsC
    {
        private const string SourceScene = "Assets/01.Scenes/Test_Stage_Map.unity";
        private const string ScenePath = "Assets/01.Scenes/Test_Stage_Map_C.unity";
        private const string SourceRoot = "StageMap_SleepingWoods_A";
        private const string RootName = "StageMap_SleepingWoods_C";
        private const string DataRoot = "Assets/11.DataTables/StageMap/SleepingWoods";
        private const string MaterialRoot = "Assets/06.Materials/StageMap/SleepingWoods";
        private const string ModelRoot = "Assets/05.Models/StageMap/SleepingWoods";
        private const string Pack = "Assets/EmaceArt/Low Poly Nature Project - Forest Meadows/";
        private static readonly Dictionary<Material, Material> MaterialCopies = new Dictionary<Material, Material>();

        // ------------------------------------------------------------ 배치 데이터
        private static readonly Vector2 Start = new Vector2(0, -30);
        private static readonly Vector2 Guardian = new Vector2(0, 26);
        private const float GuardianRadius = 10f;

        private sealed class Plateau
        {
            public string Id; public Vector2 C; public float R; public float H; public Vector3 Phase;
            public Plateau(string id, float x, float z, float r, float h, float a, float b, float c) { Id = id; C = new Vector2(x, z); R = r; H = h; Phase = new Vector3(a, b, c); }
            public float RadiusAt(float theta) => R * (1f + 0.06f * (0.6f * Mathf.Sin(2 * theta + Phase.x) + 0.3f * Mathf.Sin(3 * theta + Phase.y) + 0.1f * Mathf.Sin(5 * theta + Phase.z)));
        }
        private static readonly Plateau[] Plateaus =
        {
            new Plateau("P1", -25, 8, 8.0f, 2.2f, 0.4f, 1.9f, 3.1f),
            new Plateau("P2", 25, 14, 7.0f, 2.4f, 2.2f, 0.7f, 5.0f),
            new Plateau("P3", -23, -22, 7.0f, 2.0f, 4.1f, 2.6f, 1.2f),
            new Plateau("P4", 22, -24, 8.0f, 2.5f, 1.3f, 4.4f, 0.3f),
            new Plateau("H1", -25, 31, 6.5f, 4.5f, 5.3f, 3.3f, 2.4f),
        };
        private const float RampHalf = 3.5f;   // 경사로 폭 [7m]
        private sealed class Ramp
        {
            public string From; public float AngleDeg; public float Run; public string To;
            public Ramp(string from, float angle, float run, string to = null) { From = from; AngleDeg = angle; Run = run; To = to; }
        }
        private static readonly Ramp[] Ramps =
        {
            new Ramp("P1", -45, 11), new Ramp("P1", 160, 9),
            new Ramp("P2", 180, 10), new Ramp("P2", -45, 10),
            new Ramp("P3", 0, 10), new Ramp("P3", 90, 11),
            new Ramp("P4", 135, 11), new Ramp("P4", 0, 11),
            new Ramp("H1", -90, 8.5f, "P1"),   // 높은 고원은 한 방향 경사로 (기획서 5-3)
        };
        private static readonly Vector2[] Stream = { new Vector2(46, -11), new Vector2(38, -10.5f), new Vector2(31, -9.5f), new Vector2(24, -8.5f), new Vector2(17, -7) };
        private static readonly Vector2 StreamExitEnd = new Vector2(12.1f, -5.95f);   // 서쪽 끝 완만한 출구 (빠져도 걸어 나옴)
        // 다리 상판 밑(높이 1m)은 Agent가 못 지나가 개울 바닥이 다리마다 끊긴다. 끊긴 구간마다 남쪽 둑으로 나오는 여울을 둔다.
        private static readonly (Vector2 from, Vector2 to)[] Fords =
        {
            (new Vector2(17, -7), StreamExitEnd),                    // 서쪽 구간 (B1 서쪽)
            (new Vector2(26, -9.0f), new Vector2(26.5f, -14f)),      // B1~B2 사이
            (new Vector2(40, -10.6f), new Vector2(40, -15.6f)),      // 동쪽 구간 (B2 동쪽)
        };
        private const float StreamDepth = 1.0f, StreamBedHalf = 2.0f, StreamBankHalf = 2.6f;
        private static readonly Vector2[] Bridges = { new Vector2(21, -8), new Vector2(31, -9.5f) };
        private static readonly Vector2[] CoverRocks = { new Vector2(-14, 6), new Vector2(14, -2), new Vector2(-14, -12), new Vector2(-3, 13) };
        private static readonly Vector2[] OuterRocks = { new Vector2(-40, 24), new Vector2(40, 26), new Vector2(38, -34), new Vector2(-38, -32), new Vector2(-14, -41), new Vector2(14, -41) };
        private static readonly Vector2[] Crystals = { new Vector2(-12, 11), new Vector2(11, 6), new Vector2(8, -19) };
        private static readonly (Vector2 pos, string on)[] Altars = { (new Vector2(-20, -26), "P3"), (new Vector2(28, 10), "P2") };
        private static readonly Vector2 Fog = new Vector2(-35, -6);
        private static readonly Vector2 Landmark = new Vector2(9, 39);
        private static readonly Vector2[][] Routes =
        {
            new[] { new Vector2(-3, -26), new Vector2(-14, -32), new Vector2(-31, -30), new Vector2(-38, -16), new Vector2(-40, -3), new Vector2(-40, 13), new Vector2(-30, 11), new Vector2(-24, 6), new Vector2(-16, 0), new Vector2(-12, -4), new Vector2(-7, -3) },
            new[] { new Vector2(3, -26), new Vector2(8, -19), new Vector2(13, -14), new Vector2(21, -8), new Vector2(19, 0), new Vector2(11, 6), new Vector2(12, 20), new Vector2(5, 10) },
            new[] { new Vector2(-10, 9), new Vector2(-14, 20), new Vector2(-12, 34), new Vector2(0, 41), new Vector2(12, 34), new Vector2(16, 22), new Vector2(13, 14) },
        };

        // ------------------------------------------------------------ 진입점
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before building.");
            var active = SceneManager.GetActiveScene();
            if (active.path == SourceScene && active.isDirty) throw new InvalidOperationException("A안 씬에 저장되지 않은 변경이 있다. 먼저 확인할 것.");
            if (File.Exists(ScenePath)) throw new InvalidOperationException(ScenePath + " 이(가) 이미 있다. 덮어쓰지 않는다.");
            if (!AssetDatabase.CopyAsset(SourceScene, ScenePath)) throw new IOException("씬 복제 실패");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var rootGo = GameObject.Find(SourceRoot) ?? throw new InvalidOperationException("A안 루트가 없다");
            rootGo.name = RootName;
            var root = rootGo.transform;

            // 1. 바꿀 그룹 비우기
            foreach (var name in new[] { "04_Rocks_and_Ground_Dressing", "05_Bridges", "07_Layout_Anchors" })
            {
                var g = root.Find(name);
                for (int i = g.childCount - 1; i >= 0; i--) Object.DestroyImmediate(g.GetChild(i).gameObject);
            }
            var step1 = root.Find("10_C_Step1_CoverRocks");
            if (step1 != null) Object.DestroyImmediate(step1.gameObject);

            // 2. 지형
            var ground = root.Find("01_Terrain_and_Ramps/ContinuousGround_92m_PlayBoundary").gameObject;
            ground.name = "ContinuousGround_C_92m_PlayBoundary";
            var mesh = BuildGroundMesh();
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<MeshRenderer>().sharedMaterial = GroundMaterial();

            var rockPaths = AssetDatabase.FindAssets("t:Prefab", new[] { Pack + "Prefabs/Env/Rock" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("Sand")).OrderBy(p => p).ToArray();
            var bushes = AssetDatabase.FindAssets("t:Prefab", new[] { Pack + "Prefabs/Env/Bush" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("Dried")).OrderBy(p => p).ToArray();
            var rocksGroup = root.Find("04_Rocks_and_Ground_Dressing");

            // 3. 고원 절벽 장식 (충돌 없음, 절벽 충돌은 지형이 담당)
            foreach (var p in Plateaus)
            {
                int n = Mathf.CeilToInt(2 * Mathf.PI * p.R / 3.4f);
                for (int i = 0; i < n; i++)
                {
                    float th = i * 2 * Mathf.PI / n;
                    var dir = new Vector2(Mathf.Cos(th), Mathf.Sin(th));
                    var edge = p.C + dir * p.RadiusAt(th);
                    if (RampsTouching(p.Id).Any(r => RampDistance(r, edge) < RampHalf + 1.2f)) continue;
                    var pos = p.C + dir * (p.RadiusAt(th) - 0.35f);
                    Place(rockPaths[i % rockPaths.Length], rocksGroup, $"{p.Id}_CliffShoulder_{i:00}", new Vector3(pos.x, -0.25f, pos.y), new Vector3(3.6f, p.H + 0.2f, 2.0f), -th * Mathf.Rad2Deg - 90f);
                }
            }
            // 4. 엄폐 바위 4 (원거리형 탄 차단) + 외곽 바위 6
            for (int i = 0; i < CoverRocks.Length; i++)
                MakeRock(rockPaths[i % 2 == 0 ? 0 : Math.Min(2, rockPaths.Length - 1)], rocksGroup, "CoverRock_" + (i + 1), CoverRocks[i], new Vector3(3.6f, 2.8f, 3.3f), 1.8f, 3.0f, i * 83f + 20f);
            for (int i = 0; i < OuterRocks.Length; i++)
                MakeRock(rockPaths[(i + 1) % rockPaths.Length], rocksGroup, "RockObstacle_" + (i + 1).ToString("00"), OuterRocks[i], new Vector3(3.5f, 2.1f + (i % 3) * 0.45f, 3.2f), 1.65f, 2.6f, i * 47f);
            // 5. 바닥 장식 (충돌 없음)
            var rng = new System.Random(606);
            var scatter = new List<Vector2>();
            for (int attempt = 0; attempt < 900 && scatter.Count < 100; attempt++)
            {
                var p = new Vector2((float)rng.NextDouble() * 86f - 43f, (float)rng.NextDouble() * 86f - 43f);
                if (BoundaryDistance(p) > -2f || Protected(p, 2f) || OnRamp(p, 1.5f) || StreamDistance(p) < StreamBankHalf + 1.5f) continue;
                if (Plateaus.Any(q => Mathf.Abs(Vector2.Distance(p, q.C) - q.RadiusAt(Angle(p - q.C))) < 1.4f)) continue;
                if (RouteDistance(p) < 4.5f) continue;
                if (CoverRocks.Concat(OuterRocks).Concat(Bridges).Concat(Crystals).Concat(Altars.Select(a => a.pos)).Any(v => Vector2.Distance(v, p) < 3.5f)) continue;
                if (scatter.Any(v => Vector2.Distance(v, p) < 4f)) continue;
                scatter.Add(p);
                var pos = new Vector3(p.x, Height(p.x, p.y) - 0.15f, p.y);
                if (scatter.Count % 4 == 0) Place(rockPaths[scatter.Count % rockPaths.Length], rocksGroup, "SmallRock_" + scatter.Count, pos, new Vector3(1.0f, 0.6f, 0.8f), scatter.Count * 73f);
                else PlaceUniform(bushes[scatter.Count % bushes.Length], rocksGroup, "Understory_" + scatter.Count, pos, 0.5f + (float)rng.NextDouble() * 0.65f, scatter.Count * 73f);
            }

            // 6. 다리
            var bridgeGroup = root.Find("05_Bridges");
            for (int i = 0; i < Bridges.Length; i++)
            {
                var b = Bridges[i];
                var bridge = Place(Pack + "Prefabs/Props/Bridge/EA01_Env_Bridge_03_PRE.prefab", bridgeGroup, $"B{i + 1}_StreamBridge_6x8m", new Vector3(b.x, -0.28f, b.y), new Vector3(8, 0.7f, 6), 90);
                var deck = new GameObject("SmoothWalkDeck"); deck.transform.SetParent(bridge.transform, false);
                var box = deck.AddComponent<BoxCollider>(); box.center = new Vector3(0, -0.05f, 0); box.size = new Vector3(6, 0.12f, 8);
                deck.transform.position = new Vector3(b.x, 0, b.y);
                deck.transform.rotation = Quaternion.identity;
            }

            // 7. 기믹·랜드마크 이동 (시각 전용, 효과 미연결)
            var gim = root.Find("06_Landmark_and_Gimmick_Visuals");
            for (int i = 0; i < Crystals.Length; i++) MoveGroup(gim.Find($"LightCrystal_{i + 1}_VisualOnly"), "StoneBase", Crystals[i], 0f);
            for (int i = 0; i < Altars.Length; i++) MoveGroup(gim.Find($"HealingAltar_{i + 1}_VisualOnly"), "Footing", Altars[i].pos, PlateauById(Altars[i].on).H);
            gim.Find("DarkMist_VisualOnly").position = new Vector3(Fog.x, 0.4f, Fog.y);
            var tree = gim.Find("Landmark_AncientTree");
            var treeDelta = new Vector3(Landmark.x, 0, Landmark.y) - new Vector3(tree.position.x, 0, tree.position.z);
            tree.position += treeDelta;
            var canopy = root.Find("03_Forest/Landmark_Canopy");
            if (canopy != null) canopy.position += treeDelta;
            var treeMod = tree.gameObject.GetComponent<NavMeshModifier>() ?? tree.gameObject.AddComponent<NavMeshModifier>();
            treeMod.overrideArea = true; treeMod.area = NavMesh.GetAreaFromName("Not Walkable");
            var forest = root.Find("03_Forest");
            Move(forest.Find("InnerEdgeTree_3"), new Vector2(43, -19));   // P4 동쪽 경사로 끝·동쪽 여울과 겹침
            Move(forest.Find("InnerEdgeTree_5"), new Vector2(25, 40));    // 옮긴 고목 수관과 겹침

            // 8. 기준점
            var markers = root.Find("07_Layout_Anchors");
            foreach (var p in Plateaus) Anchor(markers, $"{p.Id}_Top_{p.H}m", new Vector3(p.C.x, p.H, p.C.y));
            foreach (var r in Ramps)
            {
                Seg(r, out var a, out var b);
                var mid = (a + b) * 0.5f; var hFrom = PlateauById(r.From).H; var hTo = r.To == null ? 0 : PlateauById(r.To).H;
                Anchor(markers, $"{r.From}_Ramp_{r.AngleDeg:0}deg_to_{r.To ?? "Ground"}", new Vector3(mid.x, (hFrom + hTo) * 0.5f, mid.y));
            }
            for (int i = 0; i < Bridges.Length; i++) Anchor(markers, $"B{i + 1}_BridgeDeck", new Vector3(Bridges[i].x, 0.05f, Bridges[i].y));
            Anchor(markers, "Stream_Bed_East", new Vector3(36, -StreamDepth, -10.4f));
            Anchor(markers, "Stream_WestExit", new Vector3(StreamExitEnd.x, 0, StreamExitEnd.y));
            Anchor(markers, "PlayerStart", new Vector3(Start.x, 0.08f, Start.y));
            Anchor(markers, "PortalSpawn_AfterWave3", Vector3.zero);
            Anchor(markers, "GuardianCombat_ClearRadius10", new Vector3(Guardian.x, 0, Guardian.y));

            // 9. NavMesh (Humanoid). 미리보기 캡슐 콜라이더가 시작 지점을 뚫지 않게 bake 동안 끈다.
            var surface = rootGo.GetComponent<NavMeshSurface>();
            var player = root.Find("09_MapPreview_Player").gameObject;
            player.transform.position = new Vector3(Start.x, 0.08f, Start.y);
            bool wasActive = player.activeSelf; player.SetActive(false);
            try { surface.RemoveData(); surface.navMeshData = null; surface.BuildNavMesh(); }
            finally { player.SetActive(wasActive); }
            if (surface.navMeshData == null) throw new InvalidOperationException("NavMesh bake returned no data.");
            var navPath = DataRoot + "/NavMesh-SleepingWoods-C.asset";
            if (File.Exists(navPath)) throw new InvalidOperationException(navPath + " 이(가) 이미 있다.");
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            return Validate();
        }

        // C 씬이 이미 있을 때 지형 메시·텍스처·NavMesh만 다시 만든다 (같은 에셋 파일·GUID 유지). 배치물은 그대로.
        public static string RebuildTerrainAndNavMesh()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("활성 씬이 " + ScenePath + " 이어야 한다.");
            var root = GameObject.Find(RootName).transform;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ModelRoot + "/SleepingWoods-C-Ground.asset");
            var fresh = BuildMeshData();
            mesh.Clear(); mesh.indexFormat = IndexFormat.UInt32; mesh.vertices = fresh.vertices; mesh.uv = fresh.uv; mesh.triangles = fresh.triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Object.DestroyImmediate(fresh); EditorUtility.SetDirty(mesh);
            var ground = root.Find("01_Terrain_and_Ramps/ContinuousGround_C_92m_PlayBoundary").gameObject;
            var col = ground.GetComponent<MeshCollider>(); col.sharedMesh = null; col.sharedMesh = mesh;
            WriteAlbedo(MaterialRoot + "/SleepingWoods-C-Ground-Albedo.png", true);
            Move(root.Find("03_Forest/InnerEdgeTree_3"), new Vector2(43, -19));
            foreach (var name in new[] { "Stream_WestExit" }) { var a = root.Find("07_Layout_Anchors/" + name); if (a != null) a.position = new Vector3(StreamExitEnd.x, 0, StreamExitEnd.y); }
            var surface = root.GetComponent<NavMeshSurface>();
            var navPath = DataRoot + "/NavMesh-SleepingWoods-C.asset";
            var navAsset = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
            var player = root.Find("09_MapPreview_Player").gameObject; bool wasActive = player.activeSelf; player.SetActive(false);
            try { surface.RemoveData(); surface.navMeshData = null; surface.BuildNavMesh(); } finally { player.SetActive(wasActive); }
            var built = surface.navMeshData;
            EditorUtility.CopySerialized(built, navAsset); navAsset.name = "NavMesh-SleepingWoods-C"; EditorUtility.SetDirty(navAsset);
            surface.RemoveData(); surface.navMeshData = navAsset; surface.AddData(); Object.DestroyImmediate(built);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return Validate();
        }

        // ------------------------------------------------------------ 검증
        public static string Validate()
        {
            var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            var lines = new List<string>();
            NavMesh.SamplePosition(Vector3.zero, out var center, 2f, filter);
            NavMesh.SamplePosition(new Vector3(Start.x, 0, Start.y), out var start, 2f, filter);
            int ok = 0, fail = 0;
            void Check(string name, Vector3 p, float expectY = float.NaN)
            {
                if (!NavMesh.SamplePosition(p, out var h, 1.5f, filter)) { fail++; lines.Add($"FAIL {name}: off-mesh {p}"); return; }
                if (!float.IsNaN(expectY) && Mathf.Abs(h.position.y - expectY) > 0.35f) { fail++; lines.Add($"FAIL {name}: height {h.position.y:F2} != {expectY:F2}"); return; }
                var path = new NavMeshPath();
                NavMesh.CalculatePath(h.position, center.position, filter, path);
                if (path.status != NavMeshPathStatus.PathComplete) { fail++; lines.Add($"FAIL {name}: {path.status}"); return; }
                ok++;
            }
            foreach (var p in Plateaus) Check(p.Id + " top", new Vector3(p.C.x, p.H, p.C.y), p.H);
            foreach (var r in Ramps)
            {
                Seg(r, out var a, out var b);
                float hFrom = PlateauById(r.From).H, hTo = r.To == null ? 0 : PlateauById(r.To).H;
                foreach (var t in new[] { 0.1f, 0.5f, 0.9f })
                {
                    var q = Vector2.Lerp(a, b, t);
                    Check($"{r.From}->{r.To ?? "지면"} {t:0.0}", new Vector3(q.x, Mathf.Lerp(hFrom, hTo, t), q.y), Mathf.Lerp(hFrom, hTo, t));
                }
            }
            for (int i = 0; i < Bridges.Length; i++) Check($"B{i + 1} deck", new Vector3(Bridges[i].x, 0, Bridges[i].y), 0f);
            Check("개울 바닥 동쪽 (빠졌을 때 탈출)", new Vector3(36, -StreamDepth, -10.4f), -StreamDepth);
            Check("개울 바닥 B1~B2 사이", new Vector3(26, -StreamDepth, -8.9f), -StreamDepth);
            Check("개울 바닥 서쪽 (B1 서쪽 여울 입구)", new Vector3(16.5f, -0.9f, -6.9f), -0.9f);
            for (int i = 0; i < Crystals.Length; i++) Check($"C{i + 1}", new Vector3(Crystals[i].x, 0, Crystals[i].y), 0f);
            for (int i = 0; i < Altars.Length; i++) Check($"A{i + 1}", new Vector3(Altars[i].pos.x, PlateauById(Altars[i].on).H, Altars[i].pos.y), PlateauById(Altars[i].on).H);
            Check("fog", new Vector3(Fog.x, 0, Fog.y), 0f);
            Check("start", new Vector3(Start.x, 0, Start.y), 0f);
            // 다리가 실제 지름길인지: 개울 남북 경로 길이
            float PathLen(Vector2 a, Vector2 b)
            {
                NavMesh.SamplePosition(new Vector3(a.x, 0, a.y), out var ha, 2f, filter); NavMesh.SamplePosition(new Vector3(b.x, 0, b.y), out var hb, 2f, filter);
                var path = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, filter, path);
                if (path.status != NavMeshPathStatus.PathComplete) return -1;
                float len = 0; for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]); return len;
            }
            lines.Add($"개울 횡단 (36,-16)→(36,-4): {PathLen(new Vector2(36, -16), new Vector2(36, -4)):F1}m (직선 12m, B2 경유)");
            lines.Add($"개울 횡단 (26,-15)→(26,-2): {PathLen(new Vector2(26, -15), new Vector2(26, -2)):F1}m (직선 13m)");
            lines.Add($"시작→중앙: {PathLen(Start, Vector2.zero):F1}m");
            // 이동 경계 안 NavMesh 중 중앙과 끊긴 조각
            var tri = NavMesh.CalculateTriangulation();
            int inside = 0, islands = 0; var islandSamples = new List<string>();
            var pth = new NavMeshPath();
            for (int i = 0; i < tri.indices.Length; i += 3)
            {
                var c = (tri.vertices[tri.indices[i]] + tri.vertices[tri.indices[i + 1]] + tri.vertices[tri.indices[i + 2]]) / 3f;
                if (BoundaryDistance(new Vector2(c.x, c.z)) > -1f) continue;
                inside++;
                NavMesh.CalculatePath(c, center.position, filter, pth);
                if (pth.status != NavMeshPathStatus.PathComplete) { islands++; if (islandSamples.Count < 8) islandSamples.Add(c.ToString("F1")); }
            }
            lines.Add($"경계 안 삼각형 {inside}개 중 중앙과 끊긴 것 {islands}개 {string.Join(" ", islandSamples)}");
            return $"검사 통과 {ok} / 실패 {fail}\n" + string.Join("\n", lines);
        }

        // ------------------------------------------------------------ 지형
        private static float Height(float x, float z)
        {
            var p = new Vector2(x, z); float h = 0;
            foreach (var q in Plateaus)
            {
                var d = p - q.C; float dist = d.magnitude; float r = q.RadiusAt(Mathf.Atan2(d.y, d.x));
                h = Mathf.Max(h, q.H * (1f - Mathf.Clamp01((dist - r) / 0.7f)));
            }
            foreach (var r in Ramps)
            {
                var from = PlateauById(r.From); Seg(r, out var a, out var b);
                var dir = (b - a).normalized; var rel = p - a;
                float along = Vector2.Dot(rel, dir), across = Mathf.Abs(dir.x * rel.y - dir.y * rel.x);
                if (along < -from.R * 0.35f || along > r.Run || across > RampHalf + 0.45f) continue;
                float hFrom = from.H, hTo = r.To == null ? 0 : PlateauById(r.To).H;
                float hr = Mathf.Lerp(hFrom, hTo, Mathf.Clamp01(along / r.Run));
                float side = 1f - Mathf.Clamp01((across - RampHalf) / 0.45f);
                // 지면 경사로: 옆면이 지면까지 가파르게. 연결 경사로: 옆면이 지면까지 떨어지는 둑길.
                h = Mathf.Max(h, hr * side);
            }
            // 개울: 바닥 폭 4m, 둑 0.6m (약 59°, 걸어서 못 오름). 서쪽 끝은 5m 완만한 출구.
            float streamCut = StreamDepth * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(StreamBedHalf, StreamBankHalf, StreamDistance(p))));
            float exitCut = 0;
            foreach (var f in Fords)
            {
                var ed = f.to - f.from; float u = Mathf.Clamp01(Vector2.Dot(p - f.from, ed) / ed.sqrMagnitude);
                float fd = SegmentDistance(p, f.from, f.to);
                exitCut = Mathf.Max(exitCut, StreamDepth * (1f - u) * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(StreamBedHalf, StreamBankHalf, fd))));
            }
            h -= Mathf.Max(streamCut, exitCut);
            float outside = BoundaryDistance(p);
            if (outside > 0) h = Mathf.Max(h, Mathf.SmoothStep(0, 1, Mathf.Clamp01(outside / 9f)) * (6f + Mathf.PerlinNoise(x * 0.055f + 20, z * 0.055f + 10) * 6f));
            return h;
        }

        private static Mesh BuildGroundMesh()
        {
            var path = ModelRoot + "/SleepingWoods-C-Ground.asset";
            if (File.Exists(path)) throw new InvalidOperationException(path + " 이(가) 이미 있다.");
            var mesh = BuildMeshData();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh BuildMeshData()
        {
            const int n = 353; const float half = 88; var vertices = new Vector3[n * n]; var uv = new Vector2[n * n]; var triangles = new int[(n - 1) * (n - 1) * 6];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { int i = z * n + x; float px = -half + x * 0.5f, pz = -half + z * 0.5f; vertices[i] = new Vector3(px, Height(px, pz), pz); uv[i] = new Vector2(x / (float)(n - 1), z / (float)(n - 1)); }
            int k = 0; for (int z = 0; z < n - 1; z++) for (int x = 0; x < n - 1; x++) { int i = z * n + x; triangles[k++] = i; triangles[k++] = i + n; triangles[k++] = i + 1; triangles[k++] = i + 1; triangles[k++] = i + n; triangles[k++] = i + n + 1; }
            var mesh = new Mesh { name = "SleepingWoods_C_ContinuousTerrain", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static Material GroundMaterial()
        {
            var pathTex = MaterialRoot + "/SleepingWoods-C-Ground-Albedo.png";
            WriteAlbedo(pathTex, false);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "SleepingWoods_C_Ground" };
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(pathTex)); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", 0.04f);
            AssetDatabase.CreateAsset(mat, MaterialRoot + "/SleepingWoods-C-Ground.mat");
            return mat;
        }

        private static void WriteAlbedo(string pathTex, bool overwrite)
        {
            const int n = 1024; var tex = new Texture2D(n, n, TextureFormat.RGB24, true); var pixels = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float wx = x / (float)(n - 1) * 176 - 88, wz = y / (float)(n - 1) * 176 - 88; var p = new Vector2(wx, wz);
                float noise = Mathf.PerlinNoise(wx * 0.15f + 15, wz * 0.15f + 20), micro = Mathf.PerlinNoise(wx * 1.5f + 45, wz * 1.5f + 35);
                var grass = Color.Lerp(new Color(0.25f, 0.34f, 0.20f), new Color(0.44f, 0.47f, 0.29f), noise) * (0.91f + micro * 0.15f);
                float path = 1 - SmoothRange(2.2f, 5.0f, RouteDistance(p));
                path = Mathf.Max(path, (1 - SmoothRange(5.5f, 8.7f, p.magnitude)) * 0.65f, 1 - SmoothRange(3, 6, Vector2.Distance(p, Start)));
                if (OnRamp(p, 0)) path = Mathf.Max(path, 0.6f);
                var earth = Color.Lerp(new Color(0.35f, 0.30f, 0.21f), new Color(0.48f, 0.41f, 0.29f), noise);
                var color = Color.Lerp(grass, earth, path * 0.67f);
                // 고원 절벽면은 바위색, 상부는 약간 밝게
                foreach (var q in Plateaus)
                {
                    var d = p - q.C; float edge = d.magnitude - q.RadiusAt(Mathf.Atan2(d.y, d.x));
                    if (edge > -0.4f && edge < 1.0f && !OnRamp(p, 0.3f)) color = Color.Lerp(color, new Color(0.36f, 0.38f, 0.34f) * (0.9f + micro * 0.2f), 0.85f);
                    else if (edge <= -0.4f) color = Color.Lerp(color, new Color(0.47f, 0.52f, 0.33f), 0.18f);
                }
                float sd = Mathf.Min(StreamDistance(p), Fords.Min(f => SegmentDistance(p, f.from, f.to)));
                if (sd < StreamBankHalf + 0.3f) color = Color.Lerp(color, new Color(0.22f, 0.33f, 0.33f) * (0.9f + micro * 0.2f), 1f - SmoothRange(StreamBedHalf - 0.5f, StreamBankHalf + 0.3f, sd) * 0.6f);
                if (BoundaryDistance(p) > 0) color = Color.Lerp(color, new Color(0.24f, 0.30f, 0.23f), 0.45f);
                pixels[y * n + x] = color;
            }
            tex.SetPixels(pixels); tex.Apply();
            if (!overwrite && File.Exists(pathTex)) throw new InvalidOperationException(pathTex + " 이(가) 이미 있다.");
            File.WriteAllBytes(pathTex, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(pathTex, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(pathTex); importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 1024; importer.mipmapEnabled = true; importer.SaveAndReimport();
        }

        // ------------------------------------------------------------ 기하 도우미
        private static Plateau PlateauById(string id) => Plateaus.First(p => p.Id == id);
        private static IEnumerable<Ramp> RampsTouching(string id) => Ramps.Where(r => r.From == id || r.To == id);
        private static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x);
        private static void Seg(Ramp r, out Vector2 a, out Vector2 b)
        {
            var p = PlateauById(r.From); float t = r.AngleDeg * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(t), Mathf.Sin(t));
            a = p.C + dir * p.R; b = a + dir * r.Run;
        }
        private static float RampDistance(Ramp r, Vector2 p) { Seg(r, out var a, out var b); return SegmentDistance(p, a, b); }
        private static bool OnRamp(Vector2 p, float pad) => Ramps.Any(r => RampDistance(r, p) < RampHalf + pad);
        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; return Vector2.Distance(p, a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)); }
        private static float PolylineDistance(Vector2 p, Vector2[] pts) { float m = 999; for (int i = 0; i < pts.Length - 1; i++) m = Mathf.Min(m, SegmentDistance(p, pts[i], pts[i + 1])); return m; }
        private static float StreamDistance(Vector2 p) => PolylineDistance(p, Stream);
        private static float RouteDistance(Vector2 p) => Routes.Min(r => PolylineDistance(p, r));
        private static float BoundaryDistance(Vector2 p) => Mathf.Max(Mathf.Abs(p.x) - 46, Mathf.Abs(p.y) - 46, (Mathf.Abs(p.x) + Mathf.Abs(p.y) - 80) / 1.41421356f);
        private static bool Protected(Vector2 p, float pad) => p.magnitude < 8 + pad || Vector2.Distance(p, Start) < 6 + pad || Vector2.Distance(p, Guardian) < GuardianRadius + pad || Vector2.Distance(p, Fog) < 5 + pad || Vector2.Distance(p, Landmark) < 4 + pad;
        private static float SmoothRange(float min, float max, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(min, max, v));

        // ------------------------------------------------------------ 배치 도우미 (A안 도구와 같은 방식)
        private static void Anchor(Transform parent, string name, Vector3 pos) { var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos; }
        private static void Move(Transform t, Vector2 to) { if (t != null) t.position = new Vector3(to.x, Height(to.x, to.y), to.y); }
        private static void MoveGroup(Transform group, string baseChild, Vector2 to, float y)
        {
            var b = group.Find(baseChild); var delta = new Vector3(to.x - b.position.x, y, to.y - b.position.z);
            foreach (Transform c in group) c.position += delta;
        }
        private static void MakeRock(string prefab, Transform parent, string name, Vector2 at, Vector3 size, float radius, float height, float yaw)
        {
            var holder = Place(prefab, parent, name, new Vector3(at.x, Height(at.x, at.y) - 0.15f, at.y), size, yaw);
            var cap = holder.AddComponent<CapsuleCollider>(); cap.radius = radius; cap.height = height; cap.center = new Vector3(0, height * 0.5f, 0);
            var mod = holder.AddComponent<NavMeshModifier>(); mod.overrideArea = true; mod.area = NavMesh.GetAreaFromName("Not Walkable");   // 바위 위 NavMesh 섬 방지
        }
        private static Bounds BoundsOf(GameObject go) { var rs = go.GetComponentsInChildren<Renderer>(true); var b = new Bounds(go.transform.position, Vector3.zero); if (rs.Length > 0) { b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds); } return b; }
        private static GameObject PlaceUniform(string path, Transform parent, string name, Vector3 position, float height, float yaw) { var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); var b = BoundsOf(prefab); float s = height / b.size.y; return Place(path, parent, name, position, b.size * s, yaw); }
        private static GameObject Place(string path, Transform parent, string name, Vector3 position, Vector3 size, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new IOException("Missing prefab: " + path);
            var holder = new GameObject(name); holder.transform.SetParent(parent, false);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); go.transform.SetParent(holder.transform, false); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            var b = BoundsOf(go); go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(size.x / Mathf.Max(b.size.x, 0.01f), size.y / Mathf.Max(b.size.y, 0.01f), size.z / Mathf.Max(b.size.z, 0.01f)));
            b = BoundsOf(go); go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = materials[i]; if (original == null) continue;
                    if (!MaterialCopies.TryGetValue(original, out var copy))
                    {
                        var copyName = "Stage_" + original.name; var dest = MaterialRoot + "/" + copyName.Replace('/', '_') + ".mat";
                        copy = AssetDatabase.LoadAssetAtPath<Material>(dest);
                        if (copy == null) { copy = new Material(original) { name = copyName }; if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", copy.GetColor("_BaseColor") * new Color(0.90f, 0.94f, 0.88f, 1)); copy.enableInstancing = true; AssetDatabase.CreateAsset(copy, dest); }
                        MaterialCopies.Add(original, copy);
                    }
                    materials[i] = copy;
                }
                renderer.sharedMaterials = materials; renderer.shadowCastingMode = ShadowCastingMode.On;
            }
            holder.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0)); return holder;
        }
    }
}
