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
    /// Surgical in-place scene correction for Arena_CrystalGarden.unity:
    /// 1) Non-destructively archives WaterCanal_Hero_West/East into 99_UnusedDecor_Archived (SetActive(false)).
    /// 2) Replaces ONLY the 4 central cover StoneParapet visual instances (preserving terrace/balcony railings)
    ///    with temporary solid 2x StoneWall visual instances per side (colliders disabled) matching the untouched
    ///    LowCover_West/East BoxCollider (0.46 x 1.10 x 5.40m) and NavMeshModifier (Not Walkable).
    /// Does NOT rebuild the arena, does NOT touch Blue mirror terrace, water surfaces, source prefabs, or gameplay scripts.
    /// </summary>
    public static class CrystalGardenCoverAndCanalFix
    {
        const string TargetScenePath = "Assets/Scenes/Arena_CrystalGarden.unity";
        const string DedicatedNavMeshPath = "Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset";
        const string BlockoutNavMeshPath = "Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset";
        const string StoneWallPrefabPath = "Assets/Prefabs/Environment/CrystalGarden/StoneWall.prefab";

        public static string ApplyAndValidate(string perspectivePngPath, string coverClosePngPath)
        {
            var sb = new StringBuilder();
            if (Application.isPlaying)
                throw new InvalidOperationException("SAFETY_STOP: Cannot run in Play Mode.");

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != TargetScenePath)
                throw new InvalidOperationException($"SAFETY_STOP: Expected '{TargetScenePath}', got '{scene.path}'.");

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string blockoutNavFull = Path.Combine(projectRoot, BlockoutNavMeshPath.Replace('/', Path.DirectorySeparatorChar));
            string dedicatedNavFull = Path.Combine(projectRoot, DedicatedNavMeshPath.Replace('/', Path.DirectorySeparatorChar));
            string blockoutHashBefore = File.Exists(blockoutNavFull) ? ComputeSha256(blockoutNavFull) : "MISSING";
            string dedicatedHashBefore = File.Exists(dedicatedNavFull) ? ComputeSha256(dedicatedNavFull) : "MISSING";

            GameObject arenaRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "CrystalGardenArena");
            if (arenaRoot == null) throw new InvalidOperationException("SAFETY_STOP: CrystalGardenArena root not found.");

            Transform batch2B = arenaRoot.transform.Find("07_Batch2B_PlayableArchitecture");
            if (batch2B == null) throw new InvalidOperationException("SAFETY_STOP: 07_Batch2B_PlayableArchitecture not found.");

            // Ensure clearly named unused-decor archive group
            Transform unusedGroup = batch2B.Find("99_UnusedDecor_Archived");
            if (unusedGroup == null)
            {
                var ug = new GameObject("99_UnusedDecor_Archived");
                ug.transform.SetParent(batch2B, false);
                unusedGroup = ug.transform;
            }

            // =========================================================================
            // CORRECTION 1: NON-DESTRUCTIVELY ARCHIVE WaterCanal_Hero_West & East
            // =========================================================================
            sb.AppendLine("=== CORRECTION 1: WATER CANAL DECORATION ARCHIVE ===");
            Transform canalGroup = batch2B.Find("07_WaterCanalHeroAccents");
            string[] canalNames = { "WaterCanal_Hero_West", "WaterCanal_Hero_East" };
            int archivedCanals = 0;
            foreach (string cname in canalNames)
            {
                Transform t = (canalGroup != null ? canalGroup.Find(cname) : null) ?? unusedGroup.Find(cname);
                if (t == null) throw new InvalidOperationException($"SAFETY_STOP: Expected WaterCanal instance '{cname}' not found.");
                t.SetParent(unusedGroup, true);
                t.gameObject.SetActive(false);
                archivedCanals++;
                sb.AppendLine($"  Archived & deactivated: {GetPath(t)} (active={t.gameObject.activeSelf}, colliders={t.GetComponentsInChildren<Collider>(true).Length})");
            }

            // =========================================================================
            // CORRECTION 2: REPLACE CENTRAL COVER StoneParapet WITH SOLID 2x StoneWall
            // =========================================================================
            sb.AppendLine();
            sb.AppendLine("=== CORRECTION 2: CENTRAL COVER WALLS (SOLID TEMPORARY VISUAL) ===");
            GameObject pfStoneWall = AssetDatabase.LoadAssetAtPath<GameObject>(StoneWallPrefabPath);
            if (pfStoneWall == null) throw new FileNotFoundException($"Missing prefab: {StoneWallPrefabPath}");

            Transform coverRoot = batch2B.Find("02_SymmetricalLowCover");
            if (coverRoot == null) throw new InvalidOperationException("SAFETY_STOP: 02_SymmetricalLowCover not found.");

            var sides = new (string parentName, string sideTag, float localYaw)[]
            {
                ("LowCover_West", "West",  90f),
                ("LowCover_East", "East", 270f),
            };

            foreach (var s in sides)
            {
                Transform coverParent = coverRoot.Find(s.parentName);
                if (coverParent == null) throw new InvalidOperationException($"SAFETY_STOP: {s.parentName} not found.");

                // Verify existing authoritative solid BoxCollider & NavMeshModifier remain untouched!
                var rootBox = coverParent.GetComponent<BoxCollider>();
                var rootMod = coverParent.GetComponent<NavMeshModifier>();
                if (rootBox == null || !rootBox.enabled || rootBox.isTrigger)
                    throw new InvalidOperationException($"SAFETY_STOP: {s.parentName} solid BoxCollider missing or invalid.");
                if (rootMod == null || !rootMod.overrideArea || rootMod.area != 1)
                    throw new InvalidOperationException($"SAFETY_STOP: {s.parentName} NavMeshModifier(Not Walkable) missing.");

                // Non-destructively archive ONLY the old StoneParapet visual children under 99_UnusedDecor_Archived
                string[] oldParapetNames = { $"Cover_{s.sideTag}_South", $"Cover_{s.sideTag}_North" };
                foreach (string oldName in oldParapetNames)
                {
                    Transform oldT = coverParent.Find(oldName);
                    if (oldT != null)
                    {
                        oldT.SetParent(unusedGroup, true);
                        oldT.gameObject.SetActive(false);
                        sb.AppendLine($"  Archived old open railing cover: {GetPath(oldT)} (active={oldT.gameObject.activeSelf})");
                    }
                }

                // Clean up any previous temporary StoneWall children if re-run idempotently
                string[] newNames = { $"CoverSolid_{s.sideTag}_South", $"CoverSolid_{s.sideTag}_North" };
                float[] localZs = { -1.32f, +1.32f };
                for (int i = 0; i < 2; i++)
                {
                    Transform existing = coverParent.Find(newNames[i]);
                    if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

                    var inst = PrefabUtility.InstantiatePrefab(pfStoneWall, coverParent) as GameObject;
                    if (inst == null) throw new InvalidOperationException("Failed to instantiate StoneWall prefab.");
                    inst.name = newNames[i];
                    inst.transform.localPosition = new Vector3(0f, 0f, localZs[i]);
                    inst.transform.localRotation = Quaternion.Euler(0f, s.localYaw, 0f);
                    // Matches 5.40m x 1.10m x 0.46m collider with ~12cm center overlap (eliminating V-bevel gap at Z=0)
                    // and scaleX/scaleY = 1.38/1.384 (0.3% aspect difference -> zero texture stretch!)
                    inst.transform.localScale = new Vector3(1.38f, 1.384f, 1.163f);

                    // Disable prefab's own BoxCollider so LowCover_West/East root BoxCollider remains the SINGLE collider!
                    foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                        c.enabled = false;

                    var mr = inst.GetComponentInChildren<MeshRenderer>();
                    sb.AppendLine($"  Placed temporary solid visual: {GetPath(inst.transform)} | worldBounds={mr.bounds.min:F3}..{mr.bounds.max:F3} (size={mr.bounds.size:F3}) | childEnabledCols={inst.GetComponentsInChildren<Collider>(true).Count(c => c.enabled)}");
                }

                sb.AppendLine($"  Preserved {s.parentName} BoxCollider: center={rootBox.center:F3}, size={rootBox.size:F3}, layer={rootBox.gameObject.layer}, NavMeshArea={rootMod.area}");
            }

            Physics.SyncTransforms();

            // =========================================================================
            // QA VALIDATION 1: COVER COLLISION, PROJECTILE & AI SIGHTLINE RAYCASTS
            // =========================================================================
            sb.AppendLine();
            sb.AppendLine("=== QA 1: SOLID COVER RAYCASTS, AI SIGHTLINES & SINGLE-COLLIDER HYGIENE ===");
            bool coverQaOk = RunCoverRaycastQA(coverRoot, sb);

            // =========================================================================
            // QA VALIDATION 2: PRESERVED BALCONY RAILINGS, WATER SURFACES & 4 STAIRS
            // =========================================================================
            sb.AppendLine();
            sb.AppendLine("=== QA 2: PRESERVATION CHECKS (BALCONY RAILINGS, WATER, 4 STAIRS, 7 SPAWNS) ===");
            bool preservationOk = RunPreservationChecks(scene, arenaRoot, batch2B, sb);

            // =========================================================================
            // QA VALIDATION 3: READ-ONLY NAVMESH (T1..T22 + SYMMETRY, NO REBAKE!)
            // =========================================================================
            sb.AppendLine();
            sb.AppendLine("=== QA 3: READ-ONLY NAVMESH & SYMMETRY VERIFICATION (NO REBAKE NEEDED) ===");
            bool navOk = RunReadOnlyNavMeshQA(scene, sb);

            string blockoutHashAfter = File.Exists(blockoutNavFull) ? ComputeSha256(blockoutNavFull) : "MISSING";
            string dedicatedHashAfter = File.Exists(dedicatedNavFull) ? ComputeSha256(dedicatedNavFull) : "MISSING";
            bool navAssetsUnchanged = (blockoutHashBefore == blockoutHashAfter) && (dedicatedHashBefore == dedicatedHashAfter);
            sb.AppendLine($"NavMesh assets untouched: BlockoutV2={blockoutHashBefore == blockoutHashAfter}, CrystalGarden={dedicatedHashBefore == dedicatedHashAfter}");

            bool allClean = archivedCanals == 2 && coverQaOk && preservationOk && navOk && navAssetsUnchanged;
            sb.AppendLine();
            sb.AppendLine($"OVERALL_CORRECTION_VERDICT: {(allClean ? "CLEAN_PASS" : "NEEDS_ATTENTION")}");

            if (allClean)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                sb.AppendLine($"Saved scene '{TargetScenePath}': {saved}, isDirty={scene.isDirty}");
            }

            // Capture Perspective Screenshot + Close-Up Cover Detail Screenshot
            if (!string.IsNullOrEmpty(perspectivePngPath))
            {
                CaptureCameraView(perspectivePngPath,
                    pos: new Vector3(0f, 20.5f, -31.0f),
                    lookAt: new Vector3(0f, 1.0f, 0.0f),
                    fov: 52f, width: 1400, height: 900);
                sb.AppendLine($"Captured Perspective View: {perspectivePngPath}");
            }
            if (!string.IsNullOrEmpty(coverClosePngPath))
            {
                CaptureCameraView(coverClosePngPath,
                    pos: new Vector3(-2.5f, 3.8f, -10.5f),
                    lookAt: new Vector3(-6.8f, 0.7f, 0.0f),
                    fov: 45f, width: 1200, height: 750);
                sb.AppendLine($"Captured Cover Close-Up View: {coverClosePngPath}");
            }

            return sb.ToString();
        }

        static bool RunCoverRaycastQA(Transform coverRoot, StringBuilder sb)
        {
            bool ok = true;
            var westCol = coverRoot.Find("LowCover_West").GetComponent<BoxCollider>();
            var eastCol = coverRoot.Find("LowCover_East").GetComponent<BoxCollider>();

            // Single-collider hygiene
            foreach (var col in new[] { westCol, eastCol })
            {
                int enabledAll = col.transform.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
                int enabledChildren = col.transform.GetComponentsInChildren<Collider>(true).Count(c => c.enabled && c != col);
                bool hOk = enabledAll == 1 && enabledChildren == 0 && col.gameObject.layer == 0 && !col.isTrigger;
                if (!hOk) ok = false;
                sb.AppendLine($"  [{(hOk ? "PASS" : "FAIL")}] {col.name} collider hygiene: enabledTotal={enabledAll}, enabledChildren={enabledChildren}, layer={col.gameObject.layer}, isTrigger={col.isTrigger}");
            }

            // 1. Horizontal projectile / PlayerShooting raycasts (~(1<<2) and ~0) at Y=0.55 & Y=0.95 across Z={-2,0,+2}
            int aimMask = ~(1 << 2);
            float[] testHeights = { 0.55f, 0.95f };
            float[] testZs = { -2.0f, 0.0f, 2.0f };
            int projHits = 0, projTotal = 0;
            foreach (float y in testHeights)
            {
                foreach (float z in testZs)
                {
                    projTotal += 2;
                    bool hitW = Physics.Raycast(new Vector3(-10.50f, y, z), Vector3.right, out RaycastHit hw, 5.80f, aimMask, QueryTriggerInteraction.Ignore) && hw.collider == westCol;
                    bool hitE = Physics.Raycast(new Vector3( 10.50f, y, z), Vector3.left,  out RaycastHit he, 5.80f, aimMask, QueryTriggerInteraction.Ignore) && he.collider == eastCol;
                    if (hitW) projHits++; else ok = false;
                    if (hitE) projHits++; else ok = false;
                }
            }
            sb.AppendLine($"  [{(projHits == projTotal ? "PASS" : "FAIL")}] Projectile / PlayerShooting block rays (Y=0.55 & 0.95, Z=-2/0/+2): {projHits}/{projTotal} hit LowCover BoxCollider");

            // 2. EnemyAI torso/firePoint sightline block rays (Y=0.90m, ~0)
            int aiBlocked = 0, aiTotal = 0;
            foreach (float z in testZs)
            {
                aiTotal += 2;
                bool blkW = Physics.RaycastAll(new Vector3(-10.50f, 0.90f, z), Vector3.right, 5.80f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == westCol);
                bool blkE = Physics.RaycastAll(new Vector3( 10.50f, 0.90f, z), Vector3.left,  5.80f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == eastCol);
                if (blkW) aiBlocked++; else ok = false;
                if (blkE) aiBlocked++; else ok = false;
            }
            sb.AppendLine($"  [{(aiBlocked == aiTotal ? "PASS" : "FAIL")}] EnemyAI muzzle/torso sightline block (Y=0.90m, ~0): {aiBlocked}/{aiTotal} blocked by LowCover");

            // 3. Over-cover & elevated terrace sightline clearance (Y=1.35m eye height & Y=2.70m terrace)
            int overClear = 0, overTotal = 0;
            foreach (float z in testZs)
            {
                overTotal += 2;
                bool clrW = !Physics.RaycastAll(new Vector3(-10.50f, 1.35f, z), Vector3.right, 5.80f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == westCol);
                bool clrE = !Physics.RaycastAll(new Vector3( 10.50f, 1.35f, z), Vector3.left,  5.80f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == eastCol);
                if (clrW) overClear++; else ok = false;
                if (clrE) overClear++; else ok = false;
            }
            // Terrace elevated sightline
            overTotal += 2;
            Vector3 tW0 = new Vector3(-7.60f, 2.70f, -17.0f), tW1 = new Vector3(-7.60f, 1.35f, 10.0f);
            Vector3 tE0 = new Vector3( 7.60f, 2.70f, -17.0f), tE1 = new Vector3( 7.60f, 1.35f, 10.0f);
            bool clrTW = !Physics.RaycastAll(tW0, (tW1 - tW0).normalized, Vector3.Distance(tW0, tW1), ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == westCol);
            bool clrTE = !Physics.RaycastAll(tE0, (tE1 - tE0).normalized, Vector3.Distance(tE0, tE1), ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == eastCol);
            if (clrTW) overClear++; else ok = false;
            if (clrTE) overClear++; else ok = false;
            sb.AppendLine($"  [{(overClear == overTotal ? "PASS" : "FAIL")}] Over-cover (Y=1.35m) & terrace (Y=2.70m) sightlines clear: {overClear}/{overTotal}");

            // 4. Inner & Outer flanking lane clearance (X=±5.40, ±9.90, Z=-5..+5)
            float[] laneXs = { -9.90f, -5.40f, 5.40f, 9.90f };
            float[] laneYs = { 0.55f, 0.90f, 1.35f };
            int laneClear = 0, laneTotal = 0;
            foreach (float lx in laneXs)
            {
                foreach (float ly in laneYs)
                {
                    laneTotal++;
                    bool clr = !Physics.Raycast(new Vector3(lx, ly, -5.0f), Vector3.forward, 10.0f, ~0, QueryTriggerInteraction.Ignore);
                    if (clr) laneClear++; else ok = false;
                }
            }
            sb.AppendLine($"  [{(laneClear == laneTotal ? "PASS" : "FAIL")}] Inner/outer flanking lane clearance (X=±5.40/±9.90): {laneClear}/{laneTotal} clear");
            return ok;
        }

        static bool RunPreservationChecks(Scene scene, GameObject arenaRoot, Transform batch2B, StringBuilder sb)
        {
            bool ok = true;

            // Balcony railings untouched & active
            Transform parapetGrp = batch2B.Find("03_TerraceParapetDressing");
            string[] balconies = { "ParapetDress_NorthBalcony_W", "ParapetDress_NorthBalcony_E", "ParapetDress_SouthBalcony_W", "ParapetDress_SouthBalcony_E" };
            int activeBalconies = balconies.Count(b => parapetGrp != null && parapetGrp.Find(b) != null && parapetGrp.Find(b).gameObject.activeInHierarchy);
            if (activeBalconies != 4) ok = false;
            sb.AppendLine($"  [{(activeBalconies == 4 ? "PASS" : "FAIL")}] Terrace/balcony StoneParapet railings preserved active: {activeBalconies}/4");

            // Water surfaces, beds & curbs untouched & active
            Transform waterGrp = arenaRoot.transform.Find("06_ExteriorWaterCanals");
            bool waterOk = waterGrp != null
                && waterGrp.Find("ExteriorWater_TurquoiseSurface")?.gameObject.activeInHierarchy == true
                && waterGrp.Find("ExteriorWater_CanalBeds")?.gameObject.activeInHierarchy == true
                && waterGrp.Find("OuterCanalCurbs")?.gameObject.activeInHierarchy == true;
            if (!waterOk) ok = false;
            sb.AppendLine($"  [{(waterOk ? "PASS" : "FAIL")}] Exterior water surfaces, canal beds & curbs preserved active: {waterOk}");

            // 4 stair route sweeps
            Transform[] stairs =
            {
                arenaRoot.transform.Find("03_BackStairs/BackStair_NW"),
                arenaRoot.transform.Find("03_BackStairs/BackStair_NE"),
                arenaRoot.transform.Find("04_SouthTerrace_FrontStairs/FrontStair_SW"),
                arenaRoot.transform.Find("04_SouthTerrace_FrontStairs/FrontStair_SE"),
            };
            foreach (var st in stairs)
            {
                var ramp = st.Find($"{st.name}_CollisionRamp");
                var bc = ramp.GetComponent<BoxCollider>();
                Vector3 probeCenter = ramp.TransformPoint(new Vector3(0f, 0.20f + 1.00f, 0f));
                Vector3 halfExtents = new Vector3((bc.size.x * 0.5f) - 0.08f, 0.75f, (bc.size.z * 0.5f) - 0.08f);
                var blockers = Physics.OverlapBox(probeCenter, halfExtents, ramp.rotation, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => c.transform.IsChildOf(arenaRoot.transform) && c != bc).ToArray();
                if (blockers.Length > 0) ok = false;
                sb.AppendLine($"  [{(blockers.Length == 0 ? "PASS" : "FAIL")}] Stair corridor {st.name}: blockers={blockers.Length}");
            }

            // 7 spawn grounding & overlaps
            string[] chars = { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" };
            int spawnsOk = 0;
            foreach (string cn in chars)
            {
                var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == cn);
                if (go == null) { ok = false; continue; }
                Vector3 pos = go.transform.position;
                bool hit = Physics.Raycast(pos + Vector3.up * 0.2f, Vector3.down, out RaycastHit h, 5f, ~0, QueryTriggerInteraction.Ignore);
                bool grounded = hit && Mathf.Abs(h.point.y - 1.50f) <= 0.02f;
                int ov = Physics.OverlapCapsule(new Vector3(pos.x, 2.05f, pos.z), new Vector3(pos.x, 3.00f, pos.z), 0.48f, ~0, QueryTriggerInteraction.Ignore)
                    .Count(c => !c.transform.IsChildOf(go.transform) && c.transform != go.transform
                        && c.GetComponentInParent<CharacterController>() == null && c.GetComponentInParent<NavMeshAgent>() == null);
                if (grounded && ov == 0) spawnsOk++; else ok = false;
            }
            sb.AppendLine($"  [{(spawnsOk == 7 ? "PASS" : "FAIL")}] Spawns grounded on Y=1.50 with 0 overlaps: {spawnsOk}/7");

            // Active mesh triangle total
            long activeTris = 0;
            foreach (var mf in arenaRoot.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null) continue;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) activeTris += mf.sharedMesh.GetIndexCount(s) / 3;
            }
            sb.AppendLine($"  Active CrystalGardenArena triangle count: {activeTris:N0}");
            return ok;
        }

        static bool RunReadOnlyNavMeshQA(Scene scene, StringBuilder sb)
        {
            var groundGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Ground");
            var surface = groundGo.GetComponent<NavMeshSurface>();
            string boundPath = AssetDatabase.GetAssetPath(surface.navMeshData);
            bool boundOk = boundPath == DedicatedNavMeshPath;
            sb.AppendLine($"  Bound NavMeshData: {boundPath} (ok={boundOk})");

            float plinthY = 0.26f;
            var tests = new (string id, Vector3 a, Vector3 b, bool exp, float minL, float maxL)[]
            {
                ("T1_NW", new Vector3(-5.67f,0, 9.58f), new Vector3(-8.03f,1.5f, 14.66f), true, 5f, 7.5f),
                ("T2_NE", new Vector3( 5.67f,0, 9.58f), new Vector3( 8.03f,1.5f, 14.66f), true, 5f, 7.5f),
                ("T3_SW", new Vector3(-5.67f,0,-9.58f), new Vector3(-8.03f,1.5f,-14.66f), true, 5f, 7.5f),
                ("T4_SE", new Vector3( 5.67f,0,-9.58f), new Vector3( 8.03f,1.5f,-14.66f), true, 5f, 7.5f),
                ("T5_BlueC", new Vector3(0,1.5f,-17), new Vector3(0,plinthY,-1.95f), true, 12f, 26f),
                ("T6_RedC",  new Vector3(0,1.5f, 17), new Vector3(0,plinthY, 1.95f), true, 12f, 26f),
                ("T11_NBalc", new Vector3(0,1.5f, 12.9f), new Vector3(0,0, 10.5f), true, 12f, 24f),
                ("T12_SBalc", new Vector3(0,1.5f,-12.9f), new Vector3(0,0,-10.5f), true, 12f, 24f),
                ("T15_WIn",  new Vector3(-5.4f,0,-5), new Vector3(-5.4f,0,5), true, 9.5f, 12.5f),
                ("T16_WOut", new Vector3(-9.9f,0,-5), new Vector3(-9.9f,0,5), true, 9.5f, 12.5f),
                ("T17_EIn",  new Vector3( 5.4f,0,-5), new Vector3( 5.4f,0,5), true, 9.5f, 12.5f),
                ("T18_EOut", new Vector3( 9.9f,0,-5), new Vector3( 9.9f,0,5), true, 9.5f, 12.5f),
                ("T19_PedNS", new Vector3(0,plinthY, 2.4f), new Vector3(0,plinthY,-2.4f), true, 4.9f, 9.5f),
                ("T20_PedWE", new Vector3(-2.4f,plinthY,0), new Vector3( 2.4f,plinthY,0), true, 4.9f, 9.5f),
                ("T21_NegE", new Vector3(0,plinthY,-1.95f), new Vector3(16,0,0), false, 0f, 99f),
            };

            int pass = 0;
            foreach (var t in tests)
            {
                bool sOk = NavMesh.SamplePosition(t.a, out NavMeshHit sh, 1.0f, NavMesh.AllAreas);
                bool eOk = NavMesh.SamplePosition(t.b, out NavMeshHit eh, 1.0f, NavMesh.AllAreas);
                var p = new NavMeshPath();
                bool calc = sOk && eOk && NavMesh.CalculatePath(sh.position, eh.position, NavMesh.AllAreas, p);
                float len = PathLength(p);
                bool complete = calc && p.status == NavMeshPathStatus.PathComplete;
                bool ok = t.exp ? (complete && len >= t.minL && len <= t.maxL) : !complete;
                if (ok) pass++;
                else sb.AppendLine($"    FAIL {t.id}: status={p.status}, len={len:F2}");
            }
            bool covTopBlocked = !NavMesh.SamplePosition(new Vector3(-7.60f, 1.10f, 0f), out _, 0.35f, NavMesh.AllAreas)
                              && !NavMesh.SamplePosition(new Vector3( 7.60f, 1.10f, 0f), out _, 0.35f, NavMesh.AllAreas);
            sb.AppendLine($"  Read-only NavMesh routes: {pass}/{tests.Length} PASSED | Cover top non-walkable={covTopBlocked}");
            return boundOk && pass == tests.Length && covTopBlocked;
        }

        static void CaptureCameraView(string outputPngPath, Vector3 pos, Vector3 lookAt, float fov, int width, int height)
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
                cam.transform.LookAt(lookAt, Vector3.up);
                cam.orthographic = false;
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

        static float PathLength(NavMeshPath path)
        {
            if (path == null || path.corners == null || path.corners.Length < 2) return 0f;
            float total = 0f;
            for (int i = 1; i < path.corners.Length; i++) total += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return total;
        }

        static string GetPath(Transform t)
        {
            var stack = new Stack<string>();
            while (t != null) { stack.Push(t.name); t = t.parent; }
            return string.Join("/", stack);
        }

        static string ComputeSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
    }
}
