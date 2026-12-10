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
    /// Coordinated in-place pass on approved symmetric Arena_CrystalGarden.unity:
    /// - TASK A: Fix CoverSolid_West_South scaleY (1.800 -> 1.384) so all 4 central cover pieces match Y=[0..1.100m].
    /// - TASK B: Fix WallDress_PerimE_3 scaleY (2.000 -> 1.340) and snap all 16 perimeter/chamfer TempleWalls to exact collinear yaw angles.
    /// - TASK C: Add Z-mirrored visual-only sandstone wall dressing around BOTH North (+Z) and South (-Z) spawn terraces
    ///           (low rear StoneWall parapet topY=2.42m + Y=0..1.50 TempleWall retaining apron + side TempleWalls + cap TempleWalls + CornerOuter90 alignment),
    ///           hiding only redundant brown blockout MeshRenderers while preserving ALL structural colliders & NavMesh untouched.
    /// </summary>
    public static class CrystalGardenWallDressPass
    {
        const string TargetScenePath = "Assets/Scenes/Arena_CrystalGarden.unity";
        const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
        const string DedicatedNavMeshPath = "Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset";
        const string BlockoutNavMeshPath = "Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset";

        public static string ExecuteAndValidate()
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
            if (arenaRoot == null) throw new InvalidOperationException("SAFETY_STOP: CrystalGardenArena not found.");

            Transform batch2B = arenaRoot.transform.Find("07_Batch2B_PlayableArchitecture");
            if (batch2B == null) throw new InvalidOperationException("SAFETY_STOP: 07_Batch2B_PlayableArchitecture not found.");

            // =========================================================================
            // TASK A — ALIGN CENTRAL SOLID COVER WALLS (Y=[0.000..1.100m])
            // =========================================================================
            sb.AppendLine("=== TASK A: CENTRAL SOLID COVER ALIGNMENT ===");
            Transform coverGrp = batch2B.Find("02_SymmetricalLowCover");
            var coverSpecs = new (string parent, string child, Vector3 localPos, float yaw, Vector3 scale)[]
            {
                ("LowCover_West", "CoverSolid_West_South", new Vector3(0f, 0f, -1.32f),  90f, new Vector3(1.380f, 1.384f, 1.163f)),
                ("LowCover_West", "CoverSolid_West_North", new Vector3(0f, 0f,  1.32f),  90f, new Vector3(1.380f, 1.384f, 1.163f)),
                ("LowCover_East", "CoverSolid_East_South", new Vector3(0f, 0f, -1.32f), 270f, new Vector3(1.380f, 1.384f, 1.163f)),
                ("LowCover_East", "CoverSolid_East_North", new Vector3(0f, 0f,  1.32f), 270f, new Vector3(1.380f, 1.384f, 1.163f)),
            };
            foreach (var cs in coverSpecs)
            {
                Transform t = coverGrp.Find($"{cs.parent}/{cs.child}");
                if (t == null) throw new InvalidOperationException($"Missing {cs.parent}/{cs.child}");
                Vector3 oldScale = t.localScale;
                t.localPosition = cs.localPos;
                t.localRotation = Quaternion.Euler(0f, cs.yaw, 0f);
                t.localScale = cs.scale;
                DisableAllColliders(t.gameObject);
                var b = t.GetComponentInChildren<MeshRenderer>().bounds;
                sb.AppendLine($"  {cs.child}: scale {oldScale:F3} -> {t.localScale:F3} | worldY=[{b.min.y:F3}..{b.max.y:F3}] | size={b.size:F3}");
            }

            // =========================================================================
            // TASK B — ALIGN COURTYARD PERIMETER WALLS (topY=2.040m, EXACT COLLINEAR YAW)
            // =========================================================================
            sb.AppendLine();
            sb.AppendLine("=== TASK B: COURTYARD PERIMETER WALLS ALIGNMENT (16 SEGMENTS) ===");
            Transform perimDress = batch2B.Find("04_PerimeterWallDressing");
            float chamferAngle = Mathf.Atan2(2.30f, 6.00f) * Mathf.Rad2Deg; // 20.9735 deg
            var perimSpecs = new (string name, Vector3 pos, float yaw, Vector3 scale)[]
            {
                ("WallDress_PerimW_1",   new Vector3(-12.500f, 0f, -5.625f),  90.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_PerimW_2",   new Vector3(-12.500f, 0f, -1.875f),  90.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_PerimW_3",   new Vector3(-12.500f, 0f,  1.875f),  90.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_PerimW_4",   new Vector3(-12.500f, 0f,  5.625f),  90.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_PerimE_1",   new Vector3( 12.500f, 0f, -5.625f), 270.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_PerimE_2",   new Vector3( 12.500f, 0f, -1.875f), 270.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_PerimE_3",   new Vector3( 12.500f, 0f,  1.875f), 270.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_PerimE_4",   new Vector3( 12.500f, 0f,  5.625f), 270.000f,          new Vector3(1.920f, 1.340f, 1.420f)),
                ("WallDress_ChamferNW_1",new Vector3(-11.925f, 0f,  9.000f), 270f + chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
                ("WallDress_ChamferNW_2",new Vector3(-10.775f, 0f, 12.000f), 270f + chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
                ("WallDress_ChamferNE_1",new Vector3( 10.775f, 0f, 12.000f),  90f - chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
                ("WallDress_ChamferNE_2",new Vector3( 11.925f, 0f,  9.000f),  90f - chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
                ("WallDress_ChamferSW_1",new Vector3(-10.775f, 0f,-12.000f), 270f - chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
                ("WallDress_ChamferSW_2",new Vector3(-11.925f, 0f, -9.000f), 270f - chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
                ("WallDress_ChamferSE_1",new Vector3( 11.925f, 0f, -9.000f),  90f + chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
                ("WallDress_ChamferSE_2",new Vector3( 10.775f, 0f,-12.000f),  90f + chamferAngle, new Vector3(1.600f, 1.340f, 1.420f)),
            };
            foreach (var ps in perimSpecs)
            {
                Transform t = perimDress.Find(ps.name);
                if (t == null) throw new InvalidOperationException($"Missing {ps.name}");
                float oldYaw = t.eulerAngles.y;
                float oldSY = t.localScale.y;
                t.position = ps.pos;
                t.rotation = Quaternion.Euler(0f, ps.yaw, 0f);
                t.localScale = ps.scale;
                DisableAllColliders(t.gameObject);
                var b = t.GetComponentInChildren<MeshRenderer>().bounds;
                sb.AppendLine($"  {ps.name}: yaw {oldYaw:F1}->{ps.yaw:F2}, sY {oldSY:F3}->{ps.scale.y:F3} | worldY=[{b.min.y:F3}..{b.max.y:F3}]");
            }

            // =========================================================================
            // TASK C — MIRRORED SANDSTONE WALL DRESSING FOR NORTH & SOUTH SPAWN TERRACES
            // =========================================================================
            sb.AppendLine();
            sb.AppendLine("=== TASK C: NORTH & SOUTH SPAWN TERRACE WALL DRESSING ===");

            GameObject pfStoneWall = LoadPrefab("StoneWall");
            GameObject pfTempleWall = LoadPrefab("TempleWall");

            // Idempotently replace only our new dedicated 09_SpawnTerraceWallDressing group
            Transform terraceDressGrp = batch2B.Find("09_SpawnTerraceWallDressing");
            if (terraceDressGrp != null) UnityEngine.Object.DestroyImmediate(terraceDressGrp.gameObject);
            terraceDressGrp = new GameObject("09_SpawnTerraceWallDressing").transform;
            terraceDressGrp.SetParent(batch2B, false);

            int newInstances = 0;

            // C1. Rear Terrace Walls (North +Z & South -Z):
            //   - Upper LOW carved sandstone parapet (StoneWall, 7 segments/side, Y=1.500..2.420m -> 0.92m above terrace, keeps rear vista & TPS camera wide open!)
            //   - Lower retaining foundation apron (TempleWall, 6 segments/side, Y=0.000..1.501m facing water pool -> ZERO hollow gap below terrace!)
            float[] rearUpperXs = { -8.70f, -5.80f, -2.90f, 0.00f, 2.90f, 5.80f, 8.70f };
            float[] rearLowerXs = { -10.00f, -6.00f, -2.00f, 2.00f, 6.00f, 10.00f };

            foreach (float zSign in new[] { 1f, -1f })
            {
                string tag = zSign > 0 ? "North" : "South";
                float yaw = zSign > 0 ? 0f : 180f;

                for (int i = 0; i < rearUpperXs.Length; i++)
                {
                    PlaceVisualOnly(pfStoneWall, $"WallDress_{tag}Back_Upper_{i + 1}", terraceDressGrp,
                        new Vector3(rearUpperXs[i], 1.500f, zSign * 21.300f),
                        Quaternion.Euler(0f, yaw, 0f),
                        new Vector3(1.450f, 1.157f, 1.250f));
                    newInstances++;
                }

                for (int i = 0; i < rearLowerXs.Length; i++)
                {
                    PlaceVisualOnly(pfTempleWall, $"WallDress_{tag}Back_Base_{i + 1}", terraceDressGrp,
                        new Vector3(rearLowerXs[i], 0.000f, zSign * 21.400f),
                        Quaternion.Euler(0f, yaw, 0f),
                        new Vector3(2.000f, 0.986f, 1.110f));
                    newInstances++;
                }
            }

            // C2. Side Terrace Walls (Wall_North/South_WestSide/EastSide, 2 TempleWall segments per wall = 8 total, Y=0.000..2.501m)
            float[] sideZAbs = { 15.575f, 19.725f };
            foreach (float zSign in new[] { 1f, -1f })
            {
                string zTag = zSign > 0 ? "North" : "South";
                foreach (float xSign in new[] { -1f, 1f })
                {
                    string xTag = xSign < 0 ? "West" : "East";
                    float yaw = xSign < 0 ? 90f : 270f;
                    for (int i = 0; i < sideZAbs.Length; i++)
                    {
                        PlaceVisualOnly(pfTempleWall, $"WallDress_{zTag}{xTag}Side_{i + 1}", terraceDressGrp,
                            new Vector3(xSign * 12.500f, 0.000f, zSign * sideZAbs[i]),
                            Quaternion.Euler(0f, yaw, 0f),
                            new Vector3(2.075f, 1.643f, 1.420f));
                        newInstances++;
                    }
                }
            }

            // C3. Perimeter Caps (Perimeter_NW/NE/SW/SE_Cap, 1 TempleWall per cap = 4 total, topY=2.040m matching chamfer walls!)
            var capSpecs = new (string name, Vector3 pos, float yaw)[]
            {
                ("WallDress_PerimCap_NW", new Vector3(-11.350f, 0f,  13.500f),   0f),
                ("WallDress_PerimCap_NE", new Vector3( 11.350f, 0f,  13.500f),   0f),
                ("WallDress_PerimCap_SW", new Vector3(-11.350f, 0f, -13.500f), 180f),
                ("WallDress_PerimCap_SE", new Vector3( 11.350f, 0f, -13.500f), 180f),
            };
            foreach (var cp in capSpecs)
            {
                PlaceVisualOnly(pfTempleWall, cp.name, terraceDressGrp, cp.pos, Quaternion.Euler(0f, cp.yaw, 0f), new Vector3(1.150f, 1.340f, 1.420f));
                newInstances++;
            }

            // C4. Align existing 4 CornerOuter90_* pieces cleanly to Z=±20.450 (fuses edge-to-edge with rear StoneWall topY=2.420m & side TempleWall!)
            Transform cornerGrp = batch2B.Find("05_Corners90Deg");
            var cornerTargets = new (string name, Vector3 pos, float yaw)[]
            {
                ("CornerOuter90_NorthWest", new Vector3(-11.200f, 1.500f,  20.450f),   0f),
                ("CornerOuter90_NorthEast", new Vector3( 11.200f, 1.500f,  20.450f),  90f),
                ("CornerOuter90_SouthEast", new Vector3( 11.200f, 1.500f, -20.450f), 180f),
                ("CornerOuter90_SouthWest", new Vector3(-11.200f, 1.500f, -20.450f), 270f),
            };
            foreach (var ct in cornerTargets)
            {
                Transform c = cornerGrp.Find(ct.name);
                if (c == null) throw new InvalidOperationException($"Missing {ct.name}");
                c.position = ct.pos;
                c.rotation = Quaternion.Euler(0f, ct.yaw, 0f);
                c.localScale = new Vector3(1.050f, 0.720f, 1.050f);
                DisableAllColliders(c.gameObject);
            }

            // C5. Hide ONLY the redundant brown blockout MeshRenderers on dressed structural walls (keeping ALL structural GameObjects & Colliders active!)
            string[] visualsToHide =
            {
                "02_NorthTerrace/Wall_North_Back/Wall_North_Back_Visual",
                "02_NorthTerrace/Wall_North_WestSide/Wall_North_WestSide_Visual",
                "02_NorthTerrace/Wall_North_EastSide/Wall_North_EastSide_Visual",
                "04_SouthTerrace_FrontStairs/Wall_South_Back/Wall_South_Back_Visual",
                "04_SouthTerrace_FrontStairs/Wall_South_WestSide/Wall_South_WestSide_Visual",
                "04_SouthTerrace_FrontStairs/Wall_South_EastSide/Wall_South_EastSide_Visual",
                "05_CourtyardPerimeter/Perimeter_NW_Cap/Perimeter_NW_Cap_Visual",
                "05_CourtyardPerimeter/Perimeter_NE_Cap/Perimeter_NE_Cap_Visual",
                "05_CourtyardPerimeter/Perimeter_SW_Cap/Perimeter_SW_Cap_Visual",
                "05_CourtyardPerimeter/Perimeter_SE_Cap/Perimeter_SE_Cap_Visual",
            };
            int hiddenCount = 0;
            foreach (string relPath in visualsToHide)
            {
                Transform vt = arenaRoot.transform.Find(relPath);
                if (vt == null) throw new InvalidOperationException($"Expected structural visual not found: {relPath}");
                var mr = vt.GetComponent<MeshRenderer>();
                if (mr != null) { mr.enabled = false; hiddenCount++; }
            }

            sb.AppendLine($"Placed {newInstances} visual-only sandstone dressing instances (14 rear StoneWall upper + 12 rear TempleWall base + 8 side TempleWall + 4 cap TempleWall; ALL colliders disabled).");
            sb.AppendLine($"Aligned 4 CornerOuter90_* to Z=±20.450 (topY=2.425m); hid {hiddenCount} redundant brown blockout MeshRenderers (structural colliders preserved 100%).");

            Physics.SyncTransforms();

            // =========================================================================
            // FULL VALIDATION SUITE (COVER RAYCASTS, AI SIGHTLINES, 4 STAIRS, 7 SPAWNS,
            // TPS CAMERA CLEARANCE, READ-ONLY NAVMESH T1..T22 + SYMMETRY)
            // =========================================================================
            sb.AppendLine();
            sb.AppendLine("=== VALIDATION 1: COVER COLLISION, RAYCASTS & DRESSING COLLIDER HYGIENE ===");
            bool coverOk = RunCoverAndColliderQA(coverGrp, batch2B, terraceDressGrp, sb);

            sb.AppendLine();
            sb.AppendLine("=== VALIDATION 2: 4 STAIRS, 7 SPAWNS & REAR SIGHTLINE / TPS CAMERA ===");
            bool stairsSpawnsOk = RunStairSpawnAndRearQA(scene, arenaRoot, terraceDressGrp, sb);

            sb.AppendLine();
            sb.AppendLine("=== VALIDATION 3: READ-ONLY NAVMESH (T1..T22 + 6 SYMMETRY PAIRS, NO REBAKE) ===");
            bool navOk = RunReadOnlyNavMeshAndSymmetryQA(scene, sb);

            string blockoutHashAfter = File.Exists(blockoutNavFull) ? ComputeSha256(blockoutNavFull) : "MISSING";
            string dedicatedHashAfter = File.Exists(dedicatedNavFull) ? ComputeSha256(dedicatedNavFull) : "MISSING";
            bool navFilesUntouched = (blockoutHashBefore == blockoutHashAfter) && (dedicatedHashBefore == dedicatedHashAfter);
            sb.AppendLine($"NavMesh SHA-256 unchanged: CrystalGarden={dedicatedHashBefore == dedicatedHashAfter}, Arena_Blockout_V2={blockoutHashBefore == blockoutHashAfter}");

            // Active triangle total
            long activeTris = 0;
            foreach (var mf in arenaRoot.GetComponentsInChildren<MeshFilter>(false))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh == null || mr == null || !mr.enabled) continue;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) activeTris += mf.sharedMesh.GetIndexCount(s) / 3;
            }
            sb.AppendLine($"Active visible CrystalGardenArena triangles: {activeTris:N0}");

            bool overallPass = coverOk && stairsSpawnsOk && navOk && navFilesUntouched;
            sb.AppendLine();
            sb.AppendLine($"OVERALL_WALL_DRESS_VERDICT: {(overallPass ? "CLEAN_PASS" : "NEEDS_ATTENTION")}");

            if (overallPass)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                sb.AppendLine($"Saved scene '{TargetScenePath}': {saved}, isDirty={scene.isDirty}");
            }

            return sb.ToString();
        }

        static bool RunCoverAndColliderQA(Transform coverGrp, Transform batch2B, Transform terraceDressGrp, StringBuilder sb)
        {
            bool ok = true;
            var westCol = coverGrp.Find("LowCover_West").GetComponent<BoxCollider>();
            var eastCol = coverGrp.Find("LowCover_East").GetComponent<BoxCollider>();

            foreach (var col in new[] { westCol, eastCol })
            {
                int enAll = col.transform.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
                int enCh = col.transform.GetComponentsInChildren<Collider>(true).Count(c => c.enabled && c != col);
                bool hOk = enAll == 1 && enCh == 0 && col.size == new Vector3(0.46f, 1.10f, 5.40f) && !col.isTrigger && col.gameObject.layer == 0;
                if (!hOk) ok = false;
                sb.AppendLine($"  [{(hOk ? "PASS" : "FAIL")}] {col.name} collider hygiene: enabledTotal={enAll}, enabledChildren={enCh}, size={col.size:F2}");
            }

            // Verify ZERO enabled colliders on ALL dressing groups (03, 04, 05, 09)
            string[] zeroColGroups = { "03_TerraceParapetDressing", "04_PerimeterWallDressing", "05_Corners90Deg", "09_SpawnTerraceWallDressing" };
            foreach (string gname in zeroColGroups)
            {
                var g = batch2B.Find(gname);
                int activeCols = g != null ? g.GetComponentsInChildren<Collider>(true).Count(c => c.enabled) : -1;
                if (activeCols != 0) ok = false;
                sb.AppendLine($"  [{(activeCols == 0 ? "PASS" : "FAIL")}] {gname} enabled colliders={activeCols} (expected 0)");
            }

            // Horizontal projectile / PlayerShooting raycasts (~(1<<2)) at Y=0.55 & Y=0.95, Z=-2/0/+2
            int aimMask = ~(1 << 2);
            int projHits = 0, aiBlocks = 0, overClear = 0, laneClear = 0;
            float[] zs = { -2.0f, 0.0f, 2.0f };
            foreach (float z in zs)
            {
                foreach (float y in new[] { 0.55f, 0.95f })
                {
                    if (Physics.Raycast(new Vector3(-10.5f, y, z), Vector3.right, out RaycastHit hw, 5.8f, aimMask, QueryTriggerInteraction.Ignore) && hw.collider == westCol) projHits++; else ok = false;
                    if (Physics.Raycast(new Vector3( 10.5f, y, z), Vector3.left,  out RaycastHit he, 5.8f, aimMask, QueryTriggerInteraction.Ignore) && he.collider == eastCol) projHits++; else ok = false;
                }
                if (Physics.RaycastAll(new Vector3(-10.5f, 0.90f, z), Vector3.right, 5.8f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == westCol)) aiBlocks++; else ok = false;
                if (Physics.RaycastAll(new Vector3( 10.5f, 0.90f, z), Vector3.left,  5.8f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == eastCol)) aiBlocks++; else ok = false;
                if (!Physics.RaycastAll(new Vector3(-10.5f, 1.35f, z), Vector3.right, 5.8f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == westCol)) overClear++; else ok = false;
                if (!Physics.RaycastAll(new Vector3( 10.5f, 1.35f, z), Vector3.left,  5.8f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider == eastCol)) overClear++; else ok = false;
            }
            foreach (float lx in new[] { -9.9f, -5.4f, 5.4f, 9.9f })
                foreach (float ly in new[] { 0.55f, 0.90f, 1.35f })
                    if (!Physics.Raycast(new Vector3(lx, ly, -5f), Vector3.forward, 10f, ~0, QueryTriggerInteraction.Ignore)) laneClear++; else ok = false;

            sb.AppendLine($"  [{(projHits == 12 ? "PASS" : "FAIL")}] Projectile/PlayerShooting cover block rays: {projHits}/12");
            sb.AppendLine($"  [{(aiBlocks == 6 ? "PASS" : "FAIL")}] EnemyAI muzzle/torso sightline block rays: {aiBlocks}/6");
            sb.AppendLine($"  [{(overClear == 6 ? "PASS" : "FAIL")}] Over-cover (Y=1.35m) sightline clearance: {overClear}/6");
            sb.AppendLine($"  [{(laneClear == 12 ? "PASS" : "FAIL")}] Flanking lane clearance (X=±5.40/±9.90): {laneClear}/12");
            return ok;
        }

        static bool RunStairSpawnAndRearQA(Scene scene, GameObject arenaRoot, Transform terraceDressGrp, StringBuilder sb)
        {
            bool ok = true;
            // 4 stair sweeps
            string[] stairPaths =
            {
                "03_BackStairs/BackStair_NW",
                "03_BackStairs/BackStair_NE",
                "04_SouthTerrace_FrontStairs/FrontStair_SW",
                "04_SouthTerrace_FrontStairs/FrontStair_SE",
            };
            foreach (string sp in stairPaths)
            {
                var st = arenaRoot.transform.Find(sp);
                var ramp = st.Find($"{st.name}_CollisionRamp");
                var bc = ramp.GetComponent<BoxCollider>();
                Vector3 probeCenter = ramp.TransformPoint(new Vector3(0f, 1.20f, 0f));
                Vector3 halfExt = new Vector3((bc.size.x * 0.5f) - 0.08f, 0.75f, (bc.size.z * 0.5f) - 0.08f);
                var blockers = Physics.OverlapBox(probeCenter, halfExt, ramp.rotation, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => c.transform.IsChildOf(arenaRoot.transform) && c != bc).ToArray();
                if (blockers.Length > 0) ok = false;
                sb.AppendLine($"  [{(blockers.Length == 0 ? "PASS" : "FAIL")}] Stair corridor {st.name}: blockers={blockers.Length}");
            }

            // 7 spawns
            string[] chars = { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" };
            int spOk = 0;
            foreach (string cn in chars)
            {
                var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == cn);
                if (go == null) { ok = false; continue; }
                Vector3 pos = go.transform.position;
                bool hit = Physics.Raycast(pos + Vector3.up * 0.2f, Vector3.down, out RaycastHit h, 5f, ~0, QueryTriggerInteraction.Ignore);
                bool gOk = hit && Mathf.Abs(h.point.y - 1.50f) <= 0.02f;
                bool navHit = NavMesh.SamplePosition(new Vector3(pos.x, 1.50f, pos.z), out NavMeshHit nh, 0.75f, NavMesh.AllAreas) && Mathf.Abs(nh.position.y - 1.50f) <= 0.12f;
                int ov = Physics.OverlapCapsule(new Vector3(pos.x, 2.05f, pos.z), new Vector3(pos.x, 3.00f, pos.z), 0.48f, ~0, QueryTriggerInteraction.Ignore)
                    .Count(c => !c.transform.IsChildOf(go.transform) && c.transform != go.transform
                        && c.GetComponentInParent<CharacterController>() == null && c.GetComponentInParent<NavMeshAgent>() == null);
                if (gOk && navHit && ov == 0) spOk++; else ok = false;
            }
            sb.AppendLine($"  [{(spOk == 7 ? "PASS" : "FAIL")}] Spawns grounded on Y=1.50, on NavMesh & 0 overlaps: {spOk}/7");

            // Rear parapet max height & TPS camera |Z| >= 21.00 clearance
            float maxRearTopY = 0f;
            float minRearAbsZ = 999f;
            foreach (Transform ch in terraceDressGrp)
            {
                if (!ch.name.Contains("Back_Upper")) continue;
                var b = ch.GetComponentInChildren<MeshRenderer>().bounds;
                maxRearTopY = Mathf.Max(maxRearTopY, b.max.y);
                float innerZ = Mathf.Min(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
                minRearAbsZ = Mathf.Min(minRearAbsZ, innerZ);
            }
            bool rearLowOk = maxRearTopY <= 2.50f && minRearAbsZ >= 21.00f;
            if (!rearLowOk) ok = false;
            sb.AppendLine($"  [{(rearLowOk ? "PASS" : "FAIL")}] Rear wall dressing low vista & TPS camera room: maxTopY={maxRearTopY:F3}m (<=2.50), minInner|Z|={minRearAbsZ:F3}m (>=21.00)");

            // Verify invisible containment colliders still enabled at Y=0..4.00
            var nCol = arenaRoot.transform.Find("02_NorthTerrace/Wall_North_Back/Wall_North_Back_Collider").GetComponent<BoxCollider>();
            var sCol = arenaRoot.transform.Find("04_SouthTerrace_FrontStairs/Wall_South_Back/Wall_South_Back_Collider").GetComponent<BoxCollider>();
            bool containOk = nCol.enabled && sCol.enabled && nCol.bounds.max.y >= 3.99f && sCol.bounds.max.y >= 3.99f;
            if (!containOk) ok = false;
            sb.AppendLine($"  [{(containOk ? "PASS" : "FAIL")}] Rear invisible containment colliders preserved: NorthMaxY={nCol.bounds.max.y:F2}m, SouthMaxY={sCol.bounds.max.y:F2}m");

            return ok;
        }

        static bool RunReadOnlyNavMeshAndSymmetryQA(Scene scene, StringBuilder sb)
        {
            var groundGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Ground");
            var surface = groundGo.GetComponent<NavMeshSurface>();
            bool boundOk = AssetDatabase.GetAssetPath(surface.navMeshData) == DedicatedNavMeshPath;

            float plinthY = 0.26f;
            var tests = new (string id, Vector3 a, Vector3 b, bool exp, float minL, float maxL)[]
            {
                ("T1",  new Vector3(-5.67f,0,  9.58f), new Vector3(-8.03f,1.5f, 14.66f), true,  5.0f,  7.5f),
                ("T2",  new Vector3( 5.67f,0,  9.58f), new Vector3( 8.03f,1.5f, 14.66f), true,  5.0f,  7.5f),
                ("T3",  new Vector3(-5.67f,0, -9.58f), new Vector3(-8.03f,1.5f,-14.66f), true,  5.0f,  7.5f),
                ("T4",  new Vector3( 5.67f,0, -9.58f), new Vector3( 8.03f,1.5f,-14.66f), true,  5.0f,  7.5f),
                ("T5",  new Vector3( 0,1.5f, -17f),    new Vector3( 0,plinthY, -1.95f),  true, 12.0f, 26.0f),
                ("T6",  new Vector3( 0,1.5f,  17f),    new Vector3( 0,plinthY,  1.95f),  true, 12.0f, 26.0f),
                ("T7",  new Vector3(-7,1.5f, -17f),    new Vector3( 0,plinthY, -1.95f),  true, 12.0f, 24.0f),
                ("T8",  new Vector3(-7,1.5f,  17f),    new Vector3( 0,plinthY,  1.95f),  true, 12.0f, 24.0f),
                ("T9",  new Vector3( 7,1.5f, -17f),    new Vector3( 0,plinthY, -1.95f),  true, 12.0f, 24.0f),
                ("T10", new Vector3( 7,1.5f,  17f),    new Vector3( 0,plinthY,  1.95f),  true, 12.0f, 24.0f),
                ("T11", new Vector3( 0,1.5f,  12.9f),  new Vector3( 0,0,        10.5f),  true, 12.0f, 24.0f),
                ("T12", new Vector3( 0,1.5f, -12.9f),  new Vector3( 0,0,       -10.5f),  true, 12.0f, 24.0f),
                ("T13", new Vector3( 0,1.5f, -17f),    new Vector3( 0,1.5f,     17f),    true, 30.0f, 52.0f),
                ("T14", new Vector3(-5.4f,0,   0f),    new Vector3( 5.4f,0,      0f),    true, 10.0f, 15.0f),
                ("T15", new Vector3(-5.4f,0,  -5f),    new Vector3(-5.4f,0,      5f),    true,  9.5f, 12.5f),
                ("T16", new Vector3(-9.9f,0,  -5f),    new Vector3(-9.9f,0,      5f),    true,  9.5f, 12.5f),
                ("T17", new Vector3( 5.4f,0,  -5f),    new Vector3( 5.4f,0,      5f),    true,  9.5f, 12.5f),
                ("T18", new Vector3( 9.9f,0,  -5f),    new Vector3( 9.9f,0,      5f),    true,  9.5f, 12.5f),
                ("T19", new Vector3( 0,plinthY, 2.4f), new Vector3( 0,plinthY, -2.4f),   true,  4.9f,  9.5f),
                ("T20", new Vector3(-2.4f,plinthY,0f), new Vector3( 2.4f,plinthY, 0f),   true,  4.9f,  9.5f),
                ("T21", new Vector3( 0,plinthY,-1.95f),new Vector3(16,0,0),              false, 0.0f, 99.0f),
                ("T22", new Vector3( 0,1.5f, -17f),    new Vector3( 0,0,-23f),           false, 0.0f, 99.0f),
            };
            var lens = new Dictionary<string, float>();
            int pass = 0;
            foreach (var t in tests)
            {
                bool sOk = NavMesh.SamplePosition(t.a, out NavMeshHit sh, 1.0f, NavMesh.AllAreas);
                bool eOk = NavMesh.SamplePosition(t.b, out NavMeshHit eh, 1.0f, NavMesh.AllAreas);
                var p = new NavMeshPath();
                bool calc = sOk && eOk && NavMesh.CalculatePath(sh.position, eh.position, NavMesh.AllAreas, p);
                float len = PathLength(p);
                lens[t.id] = len;
                bool complete = calc && p.status == NavMeshPathStatus.PathComplete;
                bool ok = t.exp ? (complete && len >= t.minL && len <= t.maxL) : !complete;
                if (ok) pass++; else sb.AppendLine($"    FAIL {t.id}: status={p.status}, len={len:F2}");
            }
            bool symOk = Mathf.Abs(lens["T5"] - lens["T6"]) <= 0.50f
                      && Mathf.Abs(lens["T7"] - lens["T8"]) <= 0.50f
                      && Mathf.Abs(lens["T9"] - lens["T10"]) <= 0.50f
                      && Mathf.Abs(lens["T11"] - lens["T12"]) <= 0.50f
                      && Mathf.Abs(lens["T1"] - lens["T3"]) <= 0.50f
                      && Mathf.Abs(lens["T2"] - lens["T4"]) <= 0.50f;
            sb.AppendLine($"  Bound NavMesh={boundOk} | Routes={pass}/{tests.Length} PASSED | 6/6 Blue-Red Symmetry={symOk}");
            return boundOk && pass == tests.Length && symOk;
        }

        static GameObject PlaceVisualOnly(GameObject prefab, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            inst.name = name;
            inst.transform.SetPositionAndRotation(pos, rot);
            inst.transform.localScale = scale;
            DisableAllColliders(inst);
            return inst;
        }

        static void DisableAllColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        }

        static GameObject LoadPrefab(string name)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) throw new FileNotFoundException($"Missing prefab: {path}");
            return pf;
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
