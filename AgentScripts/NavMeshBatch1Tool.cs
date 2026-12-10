using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PrettyBattle.AgentTools
{
    /// <summary>
    /// Batch 1 Navigation audit, reversible NavMeshSurface rebake, and 14-route + connected-component verifier.
    /// Lives outside Assets/ under AgentScripts/ (no domain reload).
    /// </summary>
    public static class NavMeshBatch1Tool
    {
        const string TargetScenePath = "Assets/Scenes/Arena_CrystalGarden.unity";

        public static string AuditPreBake()
        {
            var sb = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            sb.AppendLine($"=== PRE-BAKE NAVMESH AUDIT (READ-ONLY) ===");
            sb.AppendLine($"ActiveScene: {scene.path} (isLoaded={scene.isLoaded}, isDirty={scene.isDirty})");
            if (scene.path != TargetScenePath)
            {
                sb.AppendLine($"NOTE: Active scene is NOT {TargetScenePath}. Need to open {TargetScenePath} before auditing/baking.");
                return sb.ToString();
            }

            var surfaces = UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"NavMeshSurfaces found: {surfaces.Length}");
            foreach (var s in surfaces)
            {
                string dataPath = s.navMeshData != null ? AssetDatabase.GetAssetPath(s.navMeshData) : "NULL";
                sb.AppendLine($"  - {s.gameObject.name} (active={s.gameObject.activeInHierarchy}): agentTypeID={s.agentTypeID}, collectObjects={s.collectObjects}, useGeometry={s.useGeometry}, layerMask={s.layerMask.value}, defaultArea={s.defaultArea}, overrideVoxel={s.overrideVoxelSize}, voxelSize={s.voxelSize:F4}, minRegionArea={s.minRegionArea:F2}, navMeshData={(s.navMeshData ? s.navMeshData.name : "NULL")} ({dataPath})");
            }

            var modifiers = UnityEngine.Object.FindObjectsByType<NavMeshModifier>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"NavMeshModifiers found: {modifiers.Length}");
            foreach (var m in modifiers)
            {
                sb.AppendLine($"  - {m.gameObject.name} (active={m.gameObject.activeInHierarchy}): overrideArea={m.overrideArea}, area={m.area}, ignoreFromBuild={m.ignoreFromBuild}, applyToChildren={m.applyToChildren}");
            }

            // Current baked triangulation summary
            DumpTriangulationSummary("BEFORE BAKE", sb);

            // Check agent settings
            var settings = NavMesh.GetSettingsByID(0);
            sb.AppendLine($"Humanoid Agent Settings: radius={settings.agentRadius:F2}, height={settings.agentHeight:F2}, slope={settings.agentSlope:F1}, climb={settings.agentClimb:F2}");

            // Check CrystalGardenArena structural colliders
            var arena = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "CrystalGardenArena");
            if (arena == null)
            {
                sb.AppendLine("BLOCKER: CrystalGardenArena root not found in scene!");
                return sb.ToString();
            }
            var activeCols = arena.GetComponentsInChildren<Collider>(false);
            sb.AppendLine($"CrystalGardenArena active colliders: {activeCols.Length}");
            foreach (var c in activeCols)
            {
                sb.AppendLine($"  col: {c.gameObject.name} ({c.GetType().Name}, trigger={c.isTrigger}, layer={LayerMask.LayerToName(c.gameObject.layer)}, boundsY=[{c.bounds.min.y:F2}..{c.bounds.max.y:F2}])");
            }

            // Check current spawn SamplePosition on OLD NavMesh
            sb.AppendLine("Spawn NavMesh.SamplePosition (BEFORE BAKE, maxDist=0.75m):");
            CheckSpawnsOnNavMesh(scene, sb);

            return sb.ToString();
        }

        public static string BakeAndVerify(bool saveSceneIfClean = true)
        {
            var sb = new StringBuilder();
            if (Application.isPlaying)
                throw new InvalidOperationException("SAFETY_STOP: Cannot bake NavMesh in Play Mode.");

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != TargetScenePath)
                throw new InvalidOperationException($"SAFETY_STOP: Expected active scene '{TargetScenePath}', got '{scene.path}'.");

            var groundGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Ground");
            if (groundGo == null)
                throw new InvalidOperationException("SAFETY_STOP: Ground object not found.");

            var surface = groundGo.GetComponent<NavMeshSurface>();
            if (surface == null)
                throw new InvalidOperationException("SAFETY_STOP: NavMeshSurface not found on Ground.");

            if (surface.useGeometry != NavMeshCollectGeometry.PhysicsColliders)
                throw new InvalidOperationException($"SAFETY_STOP: Expected PhysicsColliders geometry mode, got {surface.useGeometry}.");

            string dataPathBefore = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : "NULL";
            sb.AppendLine($"=== BATCH 1 NAVMESH REBAKE & VERIFICATION ===");
            sb.AppendLine($"Target NavMeshSurface: Ground (navMeshData before: {dataPathBefore})");

            // SAFETY: Detach from Arena_Blockout_V2/NavMesh-Ground.asset so Arena_Blockout_V2 is NEVER touched!
            const string dedicatedDir = "Assets/Scenes/Arena_CrystalGarden";
            const string dedicatedNavMeshPath = dedicatedDir + "/NavMesh-Ground.asset";
            string projectRoot = System.IO.Path.GetDirectoryName(Application.dataPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(projectRoot, dedicatedDir.Replace('/', System.IO.Path.DirectorySeparatorChar)));

            surface.RemoveData();
            surface.navMeshData = null;

            Physics.SyncTransforms();
            surface.BuildNavMesh();

            if (surface.navMeshData == null)
                throw new InvalidOperationException("SAFETY_STOP: BuildNavMesh() produced null navMeshData.");

            // Persist dedicated NavMeshData asset strictly under Assets/Scenes/Arena_CrystalGarden/
            NavMeshData existingDedicated = AssetDatabase.LoadAssetAtPath<NavMeshData>(dedicatedNavMeshPath);
            if (existingDedicated != null)
            {
                AssetDatabase.DeleteAsset(dedicatedNavMeshPath);
            }
            surface.navMeshData.name = "NavMesh-Ground";
            AssetDatabase.CreateAsset(surface.navMeshData, dedicatedNavMeshPath);
            AssetDatabase.SaveAssets();

            // Re-bind serialized asset reference and ensure runtime registration is active
            surface.RemoveData();
            surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(dedicatedNavMeshPath);
            surface.AddData();
            EditorUtility.SetDirty(surface);

            string dataPathAfter = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : "NULL";
            sb.AppendLine($"BuildNavMesh() completed. Dedicated navMeshData saved to: {dataPathAfter}");

            DumpTriangulationSummary("AFTER BAKE", sb);

            // 1. Spawn SamplePosition checks
            sb.AppendLine();
            sb.AppendLine("=== 1. SPAWN GROUNDING ON NAVMESH ===");
            bool allSpawnsOk = CheckSpawnsOnNavMesh(scene, sb);

            // 2. 14-Route Path Acceptance Matrix (T1..T14)
            sb.AppendLine();
            sb.AppendLine("=== 2. ROUTE CONNECTIVITY & CONTAINMENT MATRIX (T1..T14) ===");
            var tests = new (string id, string desc, Vector3 start, Vector3 end, bool expectComplete, float minLen)[]
            {
                ("T1",  "Blue Center -> Courtyard via FrontStair",       new Vector3(0.00f, 1.50f, -17.00f), new Vector3(0.00f, 0.00f, -7.00f),  true,  0f),
                ("T2",  "Blue Left (FriendlyBot1) -> Center Plinth",     new Vector3(-7.00f, 1.50f, -17.00f), new Vector3(0.00f, 0.20f, 0.00f),  true,  0f),
                ("T3",  "Blue Right (FriendlyBot2) -> Center Plinth",    new Vector3(7.00f, 1.50f, -17.00f), new Vector3(0.00f, 0.20f, 0.00f),   true,  0f),
                ("T4",  "FrontStair Bottom -> Top Seam",                 new Vector3(0.00f, 0.00f, -9.50f),  new Vector3(0.00f, 1.50f, -14.20f), true,  0f),
                ("T5",  "BackStair_NW Bottom -> FlushTopLanding Seam",   new Vector3(-5.67f, 0.00f, 9.58f),  new Vector3(-8.03f, 1.50f, 14.66f), true,  0f),
                ("T6",  "BackStair_NE Bottom -> FlushTopLanding Seam",   new Vector3(5.67f, 0.00f, 9.58f),   new Vector3(8.03f, 1.50f, 14.66f),  true,  0f),
                ("T7",  "Courtyard West -> Red Left (EnemyBot2, NW)",    new Vector3(-6.00f, 0.00f, 0.00f),  new Vector3(-7.00f, 1.50f, 17.00f), true,  0f),
                ("T8",  "Courtyard East -> Red Right (EnemyBot3, NE)",   new Vector3(6.00f, 0.00f, 0.00f),   new Vector3(7.00f, 1.50f, 17.00f),  true,  0f),
                ("T9",  "Center Plinth -> Red Center (EnemyBot1)",       new Vector3(0.00f, 0.20f, 0.00f),   new Vector3(0.00f, 1.50f, 17.00f),  true,  0f),
                ("T10", "Full Cross-Arena (Blue Center -> Red Center)",  new Vector3(0.00f, 1.50f, -17.00f), new Vector3(0.00f, 1.50f, 17.00f),  true,  0f),
                ("T11", "Center Plinth Crossing (West -> East)",         new Vector3(-6.00f, 0.00f, 0.00f),  new Vector3(6.00f, 0.00f, 0.00f),   true,  0f),
                ("T12", "North Balcony -> Courtyard (must use stairs)",  new Vector3(0.00f, 1.50f, 12.90f),  new Vector3(0.00f, 0.00f, 10.50f),  true,  12.0f),
                ("T13", "NEG: Courtyard -> Outside East Wall",           new Vector3(0.00f, 0.20f, 0.00f),   new Vector3(16.00f, 0.00f, 0.00f),  false, 0f),
                ("T14", "NEG: South Terrace -> Behind South Wall",       new Vector3(0.00f, 1.50f, -17.00f), new Vector3(0.00f, 0.00f, -23.00f), false, 0f),
            };

            int passed = 0;
            int failed = 0;
            foreach (var t in tests)
            {
                bool sOk = NavMesh.SamplePosition(t.start, out NavMeshHit sHit, 1.0f, NavMesh.AllAreas);
                bool eOk = NavMesh.SamplePosition(t.end, out NavMeshHit eHit, 1.0f, NavMesh.AllAreas);
                var path = new NavMeshPath();
                bool calc = sOk && eOk && NavMesh.CalculatePath(sHit.position, eHit.position, NavMesh.AllAreas, path);
                float len = PathLength(path);
                bool isComplete = calc && path.status == NavMeshPathStatus.PathComplete;

                bool ok;
                if (t.expectComplete)
                    ok = isComplete && len >= t.minLen;
                else
                    ok = !isComplete;

                if (ok) passed++; else failed++;
                sb.AppendLine($"  [{(ok ? "PASS" : "FAIL")}] {t.id} ({t.desc}): status={(calc ? path.status.ToString() : "NoSample")}, corners={path.corners.Length}, len={len:F2}m (sHit={sOk}, eHit={eOk})");
            }
            sb.AppendLine($"Route Matrix Summary: {passed}/{tests.Length} PASSED, {failed} FAILED");

            // 3. Playable Interior Connected-Component Analysis (Union-Find on triangles inside |x|<=12, |z|<=21)
            sb.AppendLine();
            sb.AppendLine("=== 3. PLAYABLE AREA CONNECTED COMPONENTS (DISCONNECTED ISLAND CHECK) ===");
            int interiorComponents = AnalyzeInteriorComponents(sb);

            bool overallClean = allSpawnsOk && failed == 0 && interiorComponents == 1;
            sb.AppendLine();
            sb.AppendLine($"OVERALL_NAVMESH_VERDICT: {(overallClean ? "CLEAN_PASS" : "NEEDS_ATTENTION")} (allSpawnsOk={allSpawnsOk}, routeFailures={failed}, playableComponents={interiorComponents})");

            if (saveSceneIfClean && overallClean)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                bool saved = EditorSceneManager.SaveScene(scene);
                sb.AppendLine($"Saved scene '{TargetScenePath}': {saved}, isDirty={scene.isDirty}");
            }
            else if (saveSceneIfClean)
            {
                sb.AppendLine("NOT saving scene because OVERALL_NAVMESH_VERDICT != CLEAN_PASS.");
            }

            return sb.ToString();
        }

        static bool CheckSpawnsOnNavMesh(Scene scene, StringBuilder sb)
        {
            string[] names = { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" };
            bool allOk = true;
            foreach (string cn in names)
            {
                var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == cn);
                if (go == null) { sb.AppendLine($"  - {cn}: NOT FOUND"); allOk = false; continue; }
                Vector3 feetTarget = new Vector3(go.transform.position.x, 1.50f, go.transform.position.z);
                bool hit = NavMesh.SamplePosition(feetTarget, out NavMeshHit nh, 0.75f, NavMesh.AllAreas);
                bool yOk = hit && Mathf.Abs(nh.position.y - 1.50f) <= 0.12f;
                if (!yOk) allOk = false;
                sb.AppendLine($"  - {cn} (active={go.activeSelf}): sample={(hit ? $"HIT @ {nh.position:F3} (dist={nh.distance:F3})" : "MISS")} => {(yOk ? "OK" : "FAIL")}");
            }
            return allOk;
        }

        static void DumpTriangulationSummary(string label, StringBuilder sb)
        {
            var tri = NavMesh.CalculateTriangulation();
            if (tri.vertices == null || tri.vertices.Length == 0)
            {
                sb.AppendLine($"Triangulation [{label}]: EMPTY");
                return;
            }
            Vector3 nMin = tri.vertices[0], nMax = tri.vertices[0];
            foreach (var v in tri.vertices) { nMin = Vector3.Min(nMin, v); nMax = Vector3.Max(nMax, v); }
            var yBins = tri.vertices.Select(v => Mathf.Round(v.y * 4f) / 4f).Distinct().OrderBy(y => y).ToArray();
            sb.AppendLine($"Triangulation [{label}]: verts={tri.vertices.Length}, tris={tri.indices.Length / 3}, bounds min={nMin:F2}, max={nMax:F2}");
            sb.AppendLine($"  Distinct Y elevations (0.25m bins): [{string.Join(", ", yBins.Select(y => y.ToString("F2")))}]");
        }

        static int AnalyzeInteriorComponents(StringBuilder sb)
        {
            var tri = NavMesh.CalculateTriangulation();
            int triCount = tri.indices.Length / 3;
            var interiorTris = new List<int>();
            int exteriorTris = 0;

            for (int t = 0; t < triCount; t++)
            {
                Vector3 v0 = tri.vertices[tri.indices[t * 3]];
                Vector3 v1 = tri.vertices[tri.indices[t * 3 + 1]];
                Vector3 v2 = tri.vertices[tri.indices[t * 3 + 2]];
                Vector3 c = (v0 + v1 + v2) / 3f;
                if (Mathf.Abs(c.x) <= 12.0f && Mathf.Abs(c.z) <= 21.0f)
                    interiorTris.Add(t);
                else
                    exteriorTris++;
            }

            // Spatial vertex deduplication (quantized to 1cm) for reliable adjacency across NavMesh tiles/vertices
            var vertKeyToId = new Dictionary<long, int>();
            int[] parent = new int[interiorTris.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;

            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Union(int a, int b) { int ra = Find(a), rb = Find(b); if (ra != rb) parent[ra] = rb; }

            var vertToTri = new Dictionary<long, int>();
            for (int i = 0; i < interiorTris.Count; i++)
            {
                int t = interiorTris[i];
                for (int k = 0; k < 3; k++)
                {
                    Vector3 v = tri.vertices[tri.indices[t * 3 + k]];
                    long key = QuantizeKey(v);
                    if (vertToTri.TryGetValue(key, out int prevIdx))
                        Union(i, prevIdx);
                    else
                        vertToTri[key] = i;
                }
            }

            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < interiorTris.Count; i++)
            {
                int r = Find(i);
                if (!groups.TryGetValue(r, out var list)) { list = new List<int>(); groups[r] = list; }
                list.Add(interiorTris[i]);
            }

            sb.AppendLine($"Interior playable triangles (|x|<=12, |z|<=21): {interiorTris.Count} | Exterior Ground margin triangles: {exteriorTris}");
            sb.AppendLine($"Interior connected components: {groups.Count}");
            int compIdx = 0;
            foreach (var kv in groups.OrderByDescending(g => g.Value.Count))
            {
                compIdx++;
                Vector3 bMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 bMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                foreach (int t in kv.Value)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 v = tri.vertices[tri.indices[t * 3 + k]];
                        bMin = Vector3.Min(bMin, v);
                        bMax = Vector3.Max(bMax, v);
                    }
                }
                sb.AppendLine($"  Component #{compIdx}: tris={kv.Value.Count}, bounds min={bMin:F2}, max={bMax:F2}");
            }
            return groups.Count;
        }

        static long QuantizeKey(Vector3 v)
        {
            long qx = (long)Mathf.Round(v.x * 50f) + 100000L; // 2cm quantization
            long qy = (long)Mathf.Round(v.y * 50f) + 100000L;
            long qz = (long)Mathf.Round(v.z * 50f) + 100000L;
            return (qx << 40) ^ (qy << 20) ^ qz;
        }

        static float PathLength(NavMeshPath path)
        {
            if (path == null || path.corners == null || path.corners.Length < 2) return 0f;
            float total = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                total += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return total;
        }
    }
}
