using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
    /// Batch 2A + 2B Symmetric Mirror NavMesh rebake, 4-stair + Blue/Red parity validation, QA audit,
    /// and Scene view capture tool. Lives outside Assets/ under AgentScripts/.
    /// </summary>
    public static class CrystalGardenBatch2ABQA
    {
        const string TargetScenePath = "Assets/Scenes/Arena_CrystalGarden.unity";
        const string DedicatedNavMeshPath = "Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset";
        const string BlockoutNavMeshPath = "Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset";

        public static string RebakeAndValidate(string topDownPngPath, string perspectivePngPath)
        {
            var sb = new StringBuilder();
            if (Application.isPlaying)
                throw new InvalidOperationException("SAFETY_STOP: Cannot run in Play Mode.");

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != TargetScenePath)
                throw new InvalidOperationException($"SAFETY_STOP: Expected '{TargetScenePath}', got '{scene.path}'.");

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string blockoutNavFull = Path.Combine(projectRoot, BlockoutNavMeshPath.Replace('/', Path.DirectorySeparatorChar));
            string blockoutHashBefore = File.Exists(blockoutNavFull) ? ComputeSha256(blockoutNavFull) : "MISSING";

            // 1. Rebake ONLY independent Arena_CrystalGarden/NavMesh-Ground.asset
            var groundGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Ground");
            if (groundGo == null) throw new InvalidOperationException("SAFETY_STOP: Ground not found.");
            var surface = groundGo.GetComponent<NavMeshSurface>();
            if (surface == null) throw new InvalidOperationException("SAFETY_STOP: NavMeshSurface not found on Ground.");

            surface.RemoveData();
            surface.navMeshData = null;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new InvalidOperationException("SAFETY_STOP: BuildNavMesh produced null.");

            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(projectRoot, DedicatedNavMeshPath.Replace('/', Path.DirectorySeparatorChar))));
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(DedicatedNavMeshPath) != null)
                AssetDatabase.DeleteAsset(DedicatedNavMeshPath);

            surface.navMeshData.name = "NavMesh-Ground";
            AssetDatabase.CreateAsset(surface.navMeshData, DedicatedNavMeshPath);
            AssetDatabase.SaveAssets();

            surface.RemoveData();
            surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(DedicatedNavMeshPath);
            surface.AddData();
            EditorUtility.SetDirty(surface);

            string blockoutHashAfter = File.Exists(blockoutNavFull) ? ComputeSha256(blockoutNavFull) : "MISSING";
            bool blockoutUntouched = blockoutHashBefore == blockoutHashAfter;
            string boundPath = AssetDatabase.GetAssetPath(surface.navMeshData);
            sb.AppendLine($"=== 1. NAVMESH REBAKE & ISOLATION ===");
            sb.AppendLine($"Bound NavMeshData: {boundPath}");
            sb.AppendLine($"Arena_Blockout_V2/NavMesh-Ground.asset SHA256 unchanged: {blockoutUntouched} ({blockoutHashBefore.Substring(0, Math.Min(12, blockoutHashBefore.Length))}...)");

            // 2. Spawns on NavMesh + Prop-free radius check
            sb.AppendLine();
            sb.AppendLine("=== 2. SPAWN NAVMESH & PROP CLEARANCE ===");
            bool allSpawnsOk = CheckSpawns(scene, sb);

            // 3. 4-Stair Symmetric Route Matrix (T1..T22)
            sb.AppendLine();
            sb.AppendLine("=== 3. SYMMETRIC 4-STAIR ROUTE CONNECTIVITY MATRIX (T1..T22) ===");
            float plinthY = 0.26f;
            var tests = new (string id, string desc, Vector3 start, Vector3 end, bool expectComplete, float minLen, float maxLen, int minCorners)[]
            {
                // 4 angled staircase seam tests (NW, NE, SW, SE)
                ("T1",  "BackStair_NW Bottom -> FlushTopLanding Seam",      new Vector3(-5.67f, 0.00f,   9.58f), new Vector3(-8.03f, 1.50f,  14.66f), true,  5.0f,  7.5f, 2),
                ("T2",  "BackStair_NE Bottom -> FlushTopLanding Seam",      new Vector3( 5.67f, 0.00f,   9.58f), new Vector3( 8.03f, 1.50f,  14.66f), true,  5.0f,  7.5f, 2),
                ("T3",  "FrontStair_SW Bottom -> FlushTopLanding Seam",     new Vector3(-5.67f, 0.00f,  -9.58f), new Vector3(-8.03f, 1.50f, -14.66f), true,  5.0f,  7.5f, 2),
                ("T4",  "FrontStair_SE Bottom -> FlushTopLanding Seam",     new Vector3( 5.67f, 0.00f,  -9.58f), new Vector3( 8.03f, 1.50f, -14.66f), true,  5.0f,  7.5f, 2),
                // Team spawns -> Center Plinth Rim (Blue vs Red pairs)
                ("T5",  "Blue Center (Player) -> Center Plinth Rim",        new Vector3( 0.00f, 1.50f, -17.00f), new Vector3( 0.00f, plinthY, -1.95f), true, 12.0f, 26.0f, 2),
                ("T6",  "Red Center (EnemyBot1) -> Center Plinth Rim",      new Vector3( 0.00f, 1.50f,  17.00f), new Vector3( 0.00f, plinthY,  1.95f), true, 12.0f, 26.0f, 2),
                ("T7",  "Blue Left (FriendlyBot1) -> Center Plinth Rim",    new Vector3(-7.00f, 1.50f, -17.00f), new Vector3( 0.00f, plinthY, -1.95f), true, 12.0f, 24.0f, 2),
                ("T8",  "Red Left (EnemyBot2) -> Center Plinth Rim",        new Vector3(-7.00f, 1.50f,  17.00f), new Vector3( 0.00f, plinthY,  1.95f), true, 12.0f, 24.0f, 2),
                ("T9",  "Blue Right (FriendlyBot2) -> Center Plinth Rim",   new Vector3( 7.00f, 1.50f, -17.00f), new Vector3( 0.00f, plinthY, -1.95f), true, 12.0f, 24.0f, 2),
                ("T10", "Red Right (EnemyBot3) -> Center Plinth Rim",       new Vector3( 7.00f, 1.50f,  17.00f), new Vector3( 0.00f, plinthY,  1.95f), true, 12.0f, 24.0f, 2),
                // Dual Balcony anti-shortcut checks (BOTH must route via side stairs >= 12.0m!)
                ("T11", "North Balcony -> Courtyard (must use side stairs)",new Vector3( 0.00f, 1.50f,  12.90f), new Vector3( 0.00f, 0.00f,  10.50f), true, 12.0f, 24.0f, 4),
                ("T12", "South Balcony -> Courtyard (must use side stairs)",new Vector3( 0.00f, 1.50f, -12.90f), new Vector3( 0.00f, 0.00f, -10.50f), true, 12.0f, 24.0f, 4),
                // Full cross-arena & courtyard crossings
                ("T13", "Full Cross-Arena (Blue Center -> Red Center)",     new Vector3( 0.00f, 1.50f, -17.00f), new Vector3( 0.00f, 1.50f,  17.00f), true, 30.0f, 52.0f, 4),
                ("T14", "Center Plinth Crossing (West -> East)",            new Vector3(-5.40f, 0.00f,   0.00f), new Vector3( 5.40f, 0.00f,   0.00f), true, 10.0f, 15.0f, 2),
                // Low-cover lanes (West & East inner + outer flank)
                ("T15", "West Low Cover -> Inner Lane (S -> N)",            new Vector3(-5.40f, 0.00f,  -5.00f), new Vector3(-5.40f, 0.00f,   5.00f), true,  9.5f, 12.5f, 2),
                ("T16", "West Low Cover -> Outer Flank Lane (S -> N)",      new Vector3(-9.90f, 0.00f,  -5.00f), new Vector3(-9.90f, 0.00f,   5.00f), true,  9.5f, 12.5f, 2),
                ("T17", "East Low Cover -> Inner Lane (S -> N)",            new Vector3( 5.40f, 0.00f,  -5.00f), new Vector3( 5.40f, 0.00f,   5.00f), true,  9.5f, 12.5f, 2),
                ("T18", "East Low Cover -> Outer Flank Lane (S -> N)",      new Vector3( 9.90f, 0.00f,  -5.00f), new Vector3( 9.90f, 0.00f,   5.00f), true,  9.5f, 12.5f, 2),
                // CrystalPedestal bypass
                ("T19", "Plinth N->S Bypass around CrystalPedestal",        new Vector3( 0.00f, plinthY,  2.40f), new Vector3( 0.00f, plinthY, -2.40f), true, 4.9f,  9.5f, 3),
                ("T20", "Plinth W->E Bypass around CrystalPedestal",        new Vector3(-2.40f, plinthY,  0.00f), new Vector3( 2.40f, plinthY,  0.00f), true, 4.9f,  9.5f, 3),
                // Negative containment checks
                ("T21", "NEG: Courtyard -> Outside East Wall",              new Vector3( 0.00f, plinthY, -1.95f), new Vector3(16.00f, 0.00f,   0.00f), false, 0f,   99f, 0),
                ("T22", "NEG: South/North Rear Wall Containment",           new Vector3( 0.00f, 1.50f, -17.00f), new Vector3( 0.00f, 0.00f, -23.00f), false, 0f,   99f, 0),
            };

            var measuredLens = new Dictionary<string, float>();
            int passed = 0, failed = 0;
            foreach (var t in tests)
            {
                bool sOk = NavMesh.SamplePosition(t.start, out NavMeshHit sHit, 1.0f, NavMesh.AllAreas);
                bool eOk = NavMesh.SamplePosition(t.end, out NavMeshHit eHit, 1.0f, NavMesh.AllAreas);
                var path = new NavMeshPath();
                bool calc = sOk && eOk && NavMesh.CalculatePath(sHit.position, eHit.position, NavMesh.AllAreas, path);
                float len = PathLength(path);
                measuredLens[t.id] = len;
                bool isComplete = calc && path.status == NavMeshPathStatus.PathComplete;
                bool ok = t.expectComplete
                    ? (isComplete && len >= t.minLen && len <= t.maxLen && path.corners.Length >= t.minCorners)
                    : !isComplete;
                if (ok) passed++; else failed++;
                sb.AppendLine($"  [{(ok ? "PASS" : "FAIL")}] {t.id} ({t.desc}): status={(calc ? path.status.ToString() : "NoSample")}, corners={path.corners.Length}, len={len:F2}m");
            }

            // Extra NEG check for North Rear Wall
            bool nRearBlocked = !CanReach(new Vector3(0f, 1.50f, 17.00f), new Vector3(0f, 0f, 23.00f));
            sb.AppendLine($"  [{(nRearBlocked ? "PASS" : "FAIL")}] T22b (NEG: North Terrace -> Behind North Wall): blocked={nRearBlocked}");
            if (!nRearBlocked) failed++;

            // Quantitative Blue vs Red Symmetry Pairs (tolerance <= 0.50m!)
            sb.AppendLine();
            sb.AppendLine("=== 4. QUANTITATIVE BLUE vs RED SYMMETRY PARITY (TOLERANCE <= 0.50m) ===");
            var symPairs = new (string label, string idA, string idB)[]
            {
                ("Center Spawn -> Plinth (Blue T5 vs Red T6)",      "T5",  "T6"),
                ("Left Spawn -> Plinth (Blue T7 vs Red T8)",        "T7",  "T8"),
                ("Right Spawn -> Plinth (Blue T9 vs Red T10)",      "T9",  "T10"),
                ("Balcony -> Courtyard (North T11 vs South T12)",   "T11", "T12"),
                ("West Stair Seam (NW T1 vs SW T3)",                "T1",  "T3"),
                ("East Stair Seam (NE T2 vs SE T4)",                "T2",  "T4"),
            };
            bool allSymmetric = true;
            foreach (var p in symPairs)
            {
                float d = Mathf.Abs(measuredLens[p.idA] - measuredLens[p.idB]);
                bool ok = d <= 0.50f;
                if (!ok) allSymmetric = false;
                sb.AppendLine($"  [{(ok ? "PASS" : "FAIL")}] {p.label}: {measuredLens[p.idA]:F2}m vs {measuredLens[p.idB]:F2}m (delta={d:F2}m)");
            }

            // Verify non-walkable carve on pedestal & low cover tops
            bool pedCenterWalkable = NavMesh.SamplePosition(new Vector3(0f, plinthY, 0f), out _, 0.35f, NavMesh.AllAreas);
            bool pedTopWalkable = NavMesh.SamplePosition(new Vector3(0f, 1.30f, 0f), out _, 0.35f, NavMesh.AllAreas);
            bool covWTopWalkable = NavMesh.SamplePosition(new Vector3(-7.60f, 1.10f, 0f), out _, 0.35f, NavMesh.AllAreas);
            bool covETopWalkable = NavMesh.SamplePosition(new Vector3(7.60f, 1.10f, 0f), out _, 0.35f, NavMesh.AllAreas);
            bool noClimbGhosts = !pedCenterWalkable && !pedTopWalkable && !covWTopWalkable && !covETopWalkable;
            sb.AppendLine($"  Non-walkable carve check: pedCenter={pedCenterWalkable}, pedTop={pedTopWalkable}, covWTop={covWTopWalkable}, covETop={covETopWalkable} => {(noClimbGhosts ? "PASS" : "FAIL")}");
            sb.AppendLine($"Route Summary: {passed}/{tests.Length} PASSED, {failed} FAILED, symmetryParity={allSymmetric}");

            // 5. Interior Connected Components
            sb.AppendLine();
            sb.AppendLine("=== 5. INTERIOR CONNECTED COMPONENTS ===");
            int interiorComponents = AnalyzeInteriorComponents(sb);

            // 6. Remnant & Dressing Collider Hygiene QA
            sb.AppendLine();
            sb.AppendLine("=== 6. REMNANT, COLLIDER & PROP QA ===");
            var arena = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "CrystalGardenArena");
            bool oldCentralRemnant = arena.GetComponentsInChildren<Transform>(true).Any(t =>
                t.name.Contains("FrontStair_Main") || t.name.Contains("Parapet_South_WestWing") || t.name.Contains("Parapet_South_EastWing"));
            int dressActiveCols = arena.GetComponentsInChildren<Collider>(true)
                .Count(c => c.enabled && (c.gameObject.name.StartsWith("ParapetDress_") || c.gameObject.name.StartsWith("WallDress_")
                    || (c.transform.parent != null && (c.transform.parent.name.StartsWith("ParapetDress_") || c.transform.parent.name.StartsWith("WallDress_")))));
            var allCols = arena.GetComponentsInChildren<Collider>(false);
            int enabledColCount = allCols.Count(c => c.enabled);
            int disabledColCount = allCols.Length - enabledColCount;
            sb.AppendLine($"Old central stair/wing remnants found: {oldCentralRemnant} (expected False)");
            sb.AppendLine($"Active colliders on ParapetDress/WallDress: {dressActiveCols} (expected 0)");
            sb.AppendLine($"CrystalGardenArena colliders: enabled={enabledColCount}, disabledOnPrefabCladding={disabledColCount} (total={allCols.Length})");

            var torchTest = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Torch_Test");
            var oldLayout = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "ArenaLayout_V2");
            sb.AppendLine($"Legacy preservation: Torch_Test active={(torchTest != null && torchTest.activeSelf)}, ArenaLayout_V2 active={(oldLayout != null && oldLayout.activeSelf)}");

            bool overallClean = blockoutUntouched && boundPath == DedicatedNavMeshPath && allSpawnsOk
                && failed == 0 && allSymmetric && noClimbGhosts && interiorComponents == 1
                && !oldCentralRemnant && dressActiveCols == 0;
            sb.AppendLine();
            sb.AppendLine($"OVERALL_SYMMETRIC_VERDICT: {(overallClean ? "CLEAN_PASS" : "NEEDS_ATTENTION")}");

            if (overallClean)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                bool saved = EditorSceneManager.SaveScene(scene);
                sb.AppendLine($"Saved scene '{TargetScenePath}': {saved}, isDirty={scene.isDirty}");
            }

            // 7. Capture Symmetric Top-Down & Perspective Views
            if (!string.IsNullOrEmpty(topDownPngPath))
            {
                CaptureCameraView(topDownPngPath,
                    pos: new Vector3(0f, 56f, 0f),
                    lookAt: new Vector3(0f, 0f, 0f),
                    ortho: true,
                    orthoSize: 32f,
                    fov: 50f,
                    width: 1400,
                    height: 1120);
                sb.AppendLine($"Captured Symmetric Top-Down View: {topDownPngPath}");
            }
            if (!string.IsNullOrEmpty(perspectivePngPath))
            {
                CaptureCameraView(perspectivePngPath,
                    pos: new Vector3(0f, 20.5f, -31.0f),
                    lookAt: new Vector3(0f, 1.0f, 0.0f),
                    ortho: false,
                    orthoSize: 25f,
                    fov: 52f,
                    width: 1400,
                    height: 900);
                sb.AppendLine($"Captured Symmetric Perspective View: {perspectivePngPath}");
            }

            return sb.ToString();
        }

        static bool CanReach(Vector3 start, Vector3 end)
        {
            if (!NavMesh.SamplePosition(start, out NavMeshHit sHit, 1.0f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(end, out NavMeshHit eHit, 1.0f, NavMesh.AllAreas)) return false;
            var p = new NavMeshPath();
            return NavMesh.CalculatePath(sHit.position, eHit.position, NavMesh.AllAreas, p) && p.status == NavMeshPathStatus.PathComplete;
        }

        static void CaptureCameraView(string outputPngPath, Vector3 pos, Vector3 lookAt, bool ortho, float orthoSize, float fov, int width, int height)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPngPath));
            var camGo = new GameObject("__TempCaptureCam__") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prev = RenderTexture.active;
            try
            {
                var cam = camGo.AddComponent<Camera>();
                cam.transform.position = pos;
                cam.transform.LookAt(lookAt, ortho ? Vector3.forward : Vector3.up);
                cam.orthographic = ortho;
                cam.orthographicSize = orthoSize;
                cam.fieldOfView = fov;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 200f;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outputPngPath, ImageConversion.EncodeToPNG(tex));
            }
            finally
            {
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        static bool CheckSpawns(Scene scene, StringBuilder sb)
        {
            string[] names = { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" };
            var arena = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "CrystalGardenArena");
            var torches = arena != null ? arena.GetComponentsInChildren<Transform>(false).Where(t => t.name.StartsWith("Torch_")).ToArray() : Array.Empty<Transform>();

            bool allOk = true;
            foreach (string cn in names)
            {
                var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == cn);
                if (go == null) { sb.AppendLine($"  - {cn}: NOT FOUND"); allOk = false; continue; }
                Vector3 feetTarget = new Vector3(go.transform.position.x, 1.50f, go.transform.position.z);
                bool hit = NavMesh.SamplePosition(feetTarget, out NavMeshHit nh, 0.75f, NavMesh.AllAreas);
                bool yOk = hit && Mathf.Abs(nh.position.y - 1.50f) <= 0.12f;
                float minTorchDist = torches.Length > 0 ? torches.Min(t => Vector3.Distance(feetTarget, t.position)) : 99f;
                if (!yOk || minTorchDist < 1.50f) allOk = false;
                sb.AppendLine($"  - {cn}: nav={(hit ? $"HIT@{nh.position:F2}(d={nh.distance:F2})" : "MISS")} | nearestTorch={minTorchDist:F2}m => {(yOk && minTorchDist >= 1.50f ? "OK" : "FAIL")}");
            }
            return allOk;
        }

        static int AnalyzeInteriorComponents(StringBuilder sb)
        {
            var tri = NavMesh.CalculateTriangulation();
            int triCount = tri.indices.Length / 3;
            var interiorTris = new List<int>();
            int exteriorTris = 0;

            for (int t = 0; t < triCount; t++)
            {
                Vector3 c = (tri.vertices[tri.indices[t * 3]] + tri.vertices[tri.indices[t * 3 + 1]] + tri.vertices[tri.indices[t * 3 + 2]]) / 3f;
                if (Mathf.Abs(c.x) <= 12.0f && Mathf.Abs(c.z) <= 21.0f) interiorTris.Add(t);
                else exteriorTris++;
            }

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
                    long key = (((long)Mathf.Round(v.x * 50f) + 100000L) << 40)
                             ^ (((long)Mathf.Round(v.y * 50f) + 100000L) << 20)
                             ^ ((long)Mathf.Round(v.z * 50f) + 100000L);
                    if (vertToTri.TryGetValue(key, out int prevIdx)) Union(i, prevIdx);
                    else vertToTri[key] = i;
                }
            }

            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < interiorTris.Count; i++)
            {
                int r = Find(i);
                if (!groups.TryGetValue(r, out var list)) { list = new List<int>(); groups[r] = list; }
                list.Add(interiorTris[i]);
            }

            sb.AppendLine($"Interior tris: {interiorTris.Count} | Exterior Ground margin tris: {exteriorTris} | Interior components: {groups.Count}");
            int idx = 0;
            foreach (var kv in groups.OrderByDescending(g => g.Value.Count))
            {
                idx++;
                Vector3 bMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 bMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                foreach (int t in kv.Value)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 v = tri.vertices[tri.indices[t * 3 + k]];
                        bMin = Vector3.Min(bMin, v); bMax = Vector3.Max(bMax, v);
                    }
                sb.AppendLine($"  Component #{idx}: tris={kv.Value.Count}, bounds min={bMin:F2}, max={bMax:F2}");
            }
            return groups.Count;
        }

        static float PathLength(NavMeshPath path)
        {
            if (path == null || path.corners == null || path.corners.Length < 2) return 0f;
            float total = 0f;
            for (int i = 1; i < path.corners.Length; i++) total += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return total;
        }

        static string ComputeSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
    }
}
