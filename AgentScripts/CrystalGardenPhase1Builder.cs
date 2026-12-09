using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PrettyBattle.AgentTools
{
    /// <summary>
    /// Phase 1 structural blockout builder for Arena_CrystalGarden (lives outside Assets/ under AgentScripts/).
    /// Builds clean sandstone structural blockout + smooth collision ramps under CrystalGardenArena root,
    /// verifies seams, clearance, and bounds BEFORE non-destructively disabling old conflicting blockout.
    /// </summary>
    public static class CrystalGardenPhase1Builder
    {
        const string TargetScenePath = "Assets/Scenes/Arena_CrystalGarden.unity";
        const string RootName = "CrystalGardenArena";
        const string MaterialDir = "Assets/Art/Environment/CrystalGarden/Materials";

        const float TerraceY = 1.50f;
        const float RampRun = 3.50f;
        const float RampThickness = 0.40f;
        const int VisualStepCount = 10;

        public static string BuildPhase1()
        {
            var sb = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != TargetScenePath)
            {
                throw new InvalidOperationException($"SAFETY_STOP: Expected active scene '{TargetScenePath}', got '{scene.path}'.");
            }
            if (Application.isPlaying)
            {
                throw new InvalidOperationException("SAFETY_STOP: Cannot build in Play Mode.");
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null || !urpLit.isSupported)
            {
                throw new InvalidOperationException("SAFETY_STOP: URP/Lit shader unavailable.");
            }

            // 1. Create/load minimal URP/Lit structural blockout materials
            Material matFloor = EnsureMaterial($"{MaterialDir}/M_CG_Blockout_Floor.mat", urpLit, new Color(0.79f, 0.69f, 0.53f, 1f), 0.22f);
            Material matTerrace = EnsureMaterial($"{MaterialDir}/M_CG_Blockout_Terrace.mat", urpLit, new Color(0.84f, 0.74f, 0.58f, 1f), 0.24f);
            Material matWall = EnsureMaterial($"{MaterialDir}/M_CG_Blockout_Wall.mat", urpLit, new Color(0.72f, 0.59f, 0.42f, 1f), 0.18f);
            Material matStair = EnsureMaterial($"{MaterialDir}/M_CG_Blockout_Stair.mat", urpLit, new Color(0.77f, 0.66f, 0.51f, 1f), 0.22f);
            Material matPlinth = EnsureMaterial($"{MaterialDir}/M_CG_Blockout_Plinth.mat", urpLit, new Color(0.68f, 0.74f, 0.79f, 1f), 0.32f);

            // 2. Replace only our own CrystalGardenArena root if rebuilding
            GameObject existingRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existingRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(existingRoot);
            }

            GameObject arenaRoot = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(arenaRoot, scene);

            Transform grpFloor = CreateGroup("01_CourtyardFloor", arenaRoot.transform);
            Transform grpNorth = CreateGroup("02_NorthTerrace", arenaRoot.transform);
            Transform grpBackStairs = CreateGroup("03_BackStairs", arenaRoot.transform);
            Transform grpSouth = CreateGroup("04_SouthTerrace_FrontStair", arenaRoot.transform);
            Transform grpPerimeter = CreateGroup("05_CourtyardPerimeter", arenaRoot.transform);

            // --- 01. COURTYARD FLOOR VISUAL + CENTRAL LOW CIRCULAR PLINTH ---
            // Keep Ground's MeshCollider as the single Y=0.00 physics surface; visual sandstone overlay has NO collider.
            var visualFloor = CreateBox("Courtyard_VisualSandstoneFloor", grpFloor,
                new Vector3(0f, 0.002f, 0f), new Vector3(26.0f, 0.004f, 27.0f), Quaternion.identity,
                matFloor, withCollider: false, layer: 2); // Ignore Raycast for thin visual sheet

            // Central low circular plinth: diameter 6.80m, height 0.20m (walkable within stepOffset=0.30 & climb=0.75)
            GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name = "Center_CircularPlinth";
            plinth.transform.SetParent(grpFloor, false);
            plinth.transform.position = new Vector3(0f, 0.10f, 0f);
            plinth.transform.localScale = new Vector3(6.80f, 0.10f, 6.80f);
            plinth.GetComponent<MeshRenderer>().sharedMaterial = matPlinth;
            // CRITICAL: Replace Unity's default CapsuleCollider on Cylinder with flat MeshCollider!
            var badCap = plinth.GetComponent<CapsuleCollider>();
            if (badCap != null) UnityEngine.Object.DestroyImmediate(badCap);
            var plinthMeshCol = plinth.AddComponent<MeshCollider>();
            plinthMeshCol.convex = false;
            sb.AppendLine($"Built Center_CircularPlinth: dia=6.80m, topY=0.200m, collider=MeshCollider");

            // --- 02. RAISED NORTH TERRACE (RED TEAM, TOP Y = +1.50m) ---
            CreateBox("Terrace_North_Main", grpNorth,
                new Vector3(0f, TerraceY * 0.5f, 17.25f), new Vector3(24.0f, TerraceY, 7.50f), Quaternion.identity,
                matTerrace, withCollider: true);

            // Center protruding balcony overlooking courtyard (matches overhead reference)
            CreateBox("Terrace_North_CenterBalcony", grpNorth,
                new Vector3(0f, TerraceY * 0.5f, 12.75f), new Vector3(8.40f, TerraceY, 1.50f), Quaternion.identity,
                matTerrace, withCollider: true);

            // Low parapet along center balcony rim only (leaves both rear stair openings wide open!)
            CreateBox("Parapet_North_CenterBalcony", grpNorth,
                new Vector3(0f, TerraceY + 0.50f, 12.25f), new Vector3(8.00f, 1.00f, 0.50f), Quaternion.identity,
                matWall, withCollider: true);

            // North terrace outer containment walls (back + west/east sides, 2.5m above terrace = Y 0..4.0)
            CreateBox("Wall_North_Back", grpNorth,
                new Vector3(0f, 2.00f, 21.50f), new Vector3(26.0f, 4.00f, 1.00f), Quaternion.identity,
                matWall, withCollider: true);
            CreateBox("Wall_North_WestSide", grpNorth,
                new Vector3(-12.50f, 2.00f, 17.25f), new Vector3(1.00f, 4.00f, 7.50f), Quaternion.identity,
                matWall, withCollider: true);
            CreateBox("Wall_North_EastSide", grpNorth,
                new Vector3(12.50f, 2.00f, 17.25f), new Vector3(1.00f, 4.00f, 7.50f), Quaternion.identity,
                matWall, withCollider: true);

            // --- 03. TWO MIRRORED BACK STAIR ACCESS ROUTES (NW & NE, ANGLED 25 DEG) ---
            // Each angled staircase climbs seamlessly from courtyard (Y=0) to a matching flush landing wedge (Y=1.50)
            BuildStairAssembly("BackStair_NW", grpBackStairs,
                topMidpoint: new Vector3(-7.40f, TerraceY, 13.30f),
                climbYawDegrees: -25f, // climbs toward (-sin25, +cos25) = NW
                clearWidth: 3.60f,
                run: RampRun,
                rise: TerraceY,
                matStair: matStair,
                matWall: matWall,
                addFlushTopLanding: true,
                matLanding: matTerrace,
                sb: sb);

            BuildStairAssembly("BackStair_NE", grpBackStairs,
                topMidpoint: new Vector3(7.40f, TerraceY, 13.30f),
                climbYawDegrees: 25f, // climbs toward (+sin25, +cos25) = NE
                clearWidth: 3.60f,
                run: RampRun,
                rise: TerraceY,
                matStair: matStair,
                matWall: matWall,
                addFlushTopLanding: true,
                matLanding: matTerrace,
                sb: sb);

            // --- 04. RAISED SOUTH ENTRANCE TERRACE (BLUE TEAM, TOP Y = +1.50m) + ONE WIDE FRONT STAIRCASE ---
            CreateBox("Terrace_South_Main", grpSouth,
                new Vector3(0f, TerraceY * 0.5f, -17.25f), new Vector3(24.0f, TerraceY, 7.50f), Quaternion.identity,
                matTerrace, withCollider: true);

            // Continuous 7.00m wide front staircase descending from Z=-13.50 (Y=1.50) into courtyard Z=-10.00 (Y=0.00)
            // Climb direction is -Z (yaw = 180 deg)
            BuildStairAssembly("FrontStair_Main", grpSouth,
                topMidpoint: new Vector3(0f, TerraceY, -13.50f),
                climbYawDegrees: 180f,
                clearWidth: 7.00f,
                run: RampRun,
                rise: TerraceY,
                matStair: matStair,
                matWall: matWall,
                addFlushTopLanding: false,
                matLanding: matTerrace,
                sb: sb);

            // South terrace front wing parapets flanking the 7.00m stair opening (outside side parapets at X=+-4.10)
            CreateBox("Parapet_South_WestWing", grpSouth,
                new Vector3(-8.05f, TerraceY + 0.50f, -13.25f), new Vector3(7.90f, 1.00f, 0.50f), Quaternion.identity,
                matWall, withCollider: true);
            CreateBox("Parapet_South_EastWing", grpSouth,
                new Vector3(8.05f, TerraceY + 0.50f, -13.25f), new Vector3(7.90f, 1.00f, 0.50f), Quaternion.identity,
                matWall, withCollider: true);

            // South terrace outer containment walls (back wall at Z=-21.50 gives 4.0m behind Player at Z=-17)
            CreateBox("Wall_South_Back", grpSouth,
                new Vector3(0f, 2.00f, -21.50f), new Vector3(26.0f, 4.00f, 1.00f), Quaternion.identity,
                matWall, withCollider: true);
            CreateBox("Wall_South_WestSide", grpSouth,
                new Vector3(-12.50f, 2.00f, -17.25f), new Vector3(1.00f, 4.00f, 7.50f), Quaternion.identity,
                matWall, withCollider: true);
            CreateBox("Wall_South_EastSide", grpSouth,
                new Vector3(12.50f, 2.00f, -17.25f), new Vector3(1.00f, 4.00f, 7.50f), Quaternion.identity,
                matWall, withCollider: true);

            // --- 05. CHAMFERED HEXAGONAL COURTYARD PERIMETER WALLS ---
            // Visual sandstone parapet height = 2.0m, with invisible containment collider up to 3.5m so players stay inside courtyard.
            // West & East straight flanks (X = +-12.5, Z = -7.5 .. +7.5)
            BuildPerimeterWall("Perimeter_West", grpPerimeter, new Vector3(-12.50f, 0f, -7.50f), new Vector3(-12.50f, 0f, 7.50f), 1.00f, 2.00f, 3.50f, matWall);
            BuildPerimeterWall("Perimeter_East", grpPerimeter, new Vector3(12.50f, 0f, -7.50f), new Vector3(12.50f, 0f, 7.50f), 1.00f, 2.00f, 3.50f, matWall);

            // NW & NE chamfered courtyard walls (connect +-12.5, +7.5 to +-10.2, +13.5 cleanly OUTSIDE BackStair_NW/NE!)
            BuildPerimeterWall("Perimeter_NW_Chamfer", grpPerimeter, new Vector3(-12.50f, 0f, 7.50f), new Vector3(-10.20f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matWall);
            BuildPerimeterWall("Perimeter_NE_Chamfer", grpPerimeter, new Vector3(12.50f, 0f, 7.50f), new Vector3(10.20f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matWall);
            // Corner seals connecting chamfer top to North terrace outer walls
            BuildPerimeterWall("Perimeter_NW_Cap", grpPerimeter, new Vector3(-12.50f, 0f, 13.50f), new Vector3(-10.20f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matWall);
            BuildPerimeterWall("Perimeter_NE_Cap", grpPerimeter, new Vector3(10.20f, 0f, 13.50f), new Vector3(12.50f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matWall);

            // SW & SE chamfered courtyard walls (frame the front corner waterfall notches from +-12.5, -7.5 to +-8.5, -13.5)
            BuildPerimeterWall("Perimeter_SW_Chamfer", grpPerimeter, new Vector3(-12.50f, 0f, -7.50f), new Vector3(-8.50f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matWall);
            BuildPerimeterWall("Perimeter_SE_Chamfer", grpPerimeter, new Vector3(12.50f, 0f, -7.50f), new Vector3(8.50f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matWall);
            // Corner seals connecting SW/SE chamfer to South terrace outer walls
            BuildPerimeterWall("Perimeter_SW_Cap", grpPerimeter, new Vector3(-12.50f, 0f, -13.50f), new Vector3(-8.50f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matWall);
            BuildPerimeterWall("Perimeter_SE_Cap", grpPerimeter, new Vector3(8.50f, 0f, -13.50f), new Vector3(12.50f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matWall);

            Physics.SyncTransforms();

            // --- 06. VERIFY REPLACEMENT COLLISION & SEAMS BEFORE DISABLING OLD BLOCKOUT ---
            sb.AppendLine();
            sb.AppendLine("=== PRE-CLEANUP SAFETY VERIFICATION ===");
            VerifyStairRouteClear(grpBackStairs.Find("BackStair_NW"), arenaRoot.transform, sb);
            VerifyStairRouteClear(grpBackStairs.Find("BackStair_NE"), arenaRoot.transform, sb);
            VerifyStairRouteClear(grpSouth.Find("FrontStair_Main"), arenaRoot.transform, sb);

            // --- 07. NON-DESTRUCTIVELY DISABLE OLD CONFLICTING BLOCKOUT & BURIED TORCH_TEST ---
            GameObject oldLayout = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "ArenaLayout_V2");
            if (oldLayout != null && oldLayout.activeSelf)
            {
                oldLayout.SetActive(false);
                sb.AppendLine("Non-destructively disabled old blockout: ArenaLayout_V2 (preserved intact, not deleted).");
            }

            GameObject torchTest = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Torch_Test");
            if (torchTest != null && torchTest.activeSelf)
            {
                torchTest.SetActive(false);
                sb.AppendLine("Non-destructively disabled buried test prop: Torch_Test (was at (1.34, 0, -17.06) inside South Terrace near Blue spawn).");
            }

            // --- 08. SEAT CHARACTERS SAFELY ON RAISED TERRACES (ONLY Y ADJUSTED; X/Z UNTOUCHED) ---
            SeatCharacter(scene, "Player", 2.58f, sb);
            SeatCharacter(scene, "Player_Lumi", 2.58f, sb);
            SeatCharacter(scene, "FriendlyBot1", 2.50f, sb);
            SeatCharacter(scene, "FriendlyBot2", 2.50f, sb);
            SeatCharacter(scene, "EnemyBot1", 2.50f, sb);
            SeatCharacter(scene, "EnemyBot2", 2.50f, sb);
            SeatCharacter(scene, "EnemyBot3", 2.50f, sb);

            Physics.SyncTransforms();

            // --- 09. POST-SEATING SPAWN CLEARANCE & GROUNDING VERIFICATION ---
            sb.AppendLine();
            sb.AppendLine("=== POST-SEATING SPAWN & GROUNDING CHECK ===");
            string[] allChars = { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" };
            foreach (string cn in allChars)
            {
                var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == cn);
                if (go == null) { sb.AppendLine($"  WARNING: {cn} not found!"); continue; }
                Vector3 pos = go.transform.position;
                // Raycast downward from character center to verify terrace surface at Y=1.50
                bool hitGround = Physics.Raycast(pos + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore);
                // Check for solid environment/world collider overlap at waist height (ignoring sibling alternate hero Player/Player_Lumi at same spawn spot)
                Collider[] overlaps = Physics.OverlapCapsule(
                    new Vector3(pos.x, TerraceY + 0.55f, pos.z),
                    new Vector3(pos.x, TerraceY + 1.50f, pos.z),
                    0.48f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => !c.transform.IsChildOf(go.transform) && c.transform != go.transform
                        && c.GetComponentInParent<CharacterController>() == null
                        && c.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() == null)
                    .ToArray();
                sb.AppendLine($"  {cn} (active={go.activeSelf}): pos={pos:F2} | floorHit={(hitGround ? $"{hit.collider.name} @ Y={hit.point.y:F3}" : "NONE")} | bodyOverlaps={overlaps.Length} [{string.Join(",", overlaps.Select(o => o.name))}]");
                if (!hitGround || Mathf.Abs(hit.point.y - TerraceY) > 0.02f)
                {
                    throw new InvalidOperationException($"SAFETY_STOP: {cn} is not grounded on Y={TerraceY} terrace (hit={(hitGround ? hit.point.y.ToString("F3") : "NONE")}).");
                }
                if (overlaps.Length > 0)
                {
                    throw new InvalidOperationException($"SAFETY_STOP: {cn} body overlaps collider(s): {string.Join(", ", overlaps.Select(o => o.name))}.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            bool savedScene = EditorSceneManager.SaveScene(scene);
            sb.AppendLine();
            sb.AppendLine($"Scene saved ({TargetScenePath}): {savedScene}, isDirty={scene.isDirty}");

            return sb.ToString();
        }

        static void BuildStairAssembly(
            string name,
            Transform parent,
            Vector3 topMidpoint,
            float climbYawDegrees,
            float clearWidth,
            float run,
            float rise,
            Material matStair,
            Material matWall,
            bool addFlushTopLanding,
            Material matLanding,
            StringBuilder sb)
        {
            GameObject stairRoot = new GameObject(name);
            stairRoot.transform.SetParent(parent, false);
            Quaternion yawRot = Quaternion.Euler(0f, climbYawDegrees, 0f);
            // Local +Z points UP the staircase toward topMidpoint; local origin is bottom midpoint at Y=0
            Vector3 climbDir = yawRot * Vector3.forward;
            Vector3 bottomMidpoint = new Vector3(topMidpoint.x, 0f, topMidpoint.z) - climbDir * run;
            stairRoot.transform.position = bottomMidpoint;
            stairRoot.transform.rotation = yawRot;

            // 1. Exact smooth hidden collision ramp (top surface passes through local (0,0,0) and (0,rise,run))
            float rampLength = Mathf.Sqrt(run * run + rise * rise);
            float pitchRad = Mathf.Atan2(rise, run);
            float pitchDeg = pitchRad * Mathf.Rad2Deg;

            GameObject rampCol = new GameObject($"{name}_CollisionRamp");
            rampCol.transform.SetParent(stairRoot.transform, false);
            float centerY = (rise * 0.5f) - (RampThickness * 0.5f) * Mathf.Cos(pitchRad);
            float centerZ = (run * 0.5f) + (RampThickness * 0.5f) * Mathf.Sin(pitchRad);
            rampCol.transform.localPosition = new Vector3(0f, centerY, centerZ);
            // Pitch -pitchDeg around local X tilts +Z upward toward +Y!
            rampCol.transform.localRotation = Quaternion.Euler(-pitchDeg, 0f, 0f);
            var bc = rampCol.AddComponent<BoxCollider>();
            bc.size = new Vector3(clearWidth, RampThickness, rampLength);
            bc.isTrigger = false;

            // 2. Visual structural sandstone steps (collider-free! Smooth collision comes strictly from rampCol)
            Transform stepsGroup = CreateGroup($"{name}_VisualSteps", stairRoot.transform);
            float stepRise = rise / VisualStepCount;
            float stepDepth = run / VisualStepCount;
            for (int i = 0; i < VisualStepCount; i++)
            {
                float stepTopY = (i + 1) * stepRise;
                float stepZ = (i + 0.5f) * stepDepth;
                CreateBox($"Step_{i + 1:00}", stepsGroup,
                    new Vector3(0f, stepTopY * 0.5f, stepZ),
                    new Vector3(clearWidth, stepTopY, stepDepth + 0.02f),
                    Quaternion.identity, matStair, withCollider: false, useLocal: true);
            }

            // 3. Side parapets cleanly OUTSIDE the clear walkable width
            float parapetW = 0.50f;
            float parapetX = (clearWidth * 0.5f) + (parapetW * 0.5f);
            float parapetHeight = rise + 0.65f;
            CreateBox($"{name}_Parapet_Left", stairRoot.transform,
                new Vector3(-parapetX, parapetHeight * 0.5f, run * 0.5f),
                new Vector3(parapetW, parapetHeight, run + 0.20f),
                Quaternion.identity, matWall, withCollider: true, useLocal: true);
            CreateBox($"{name}_Parapet_Right", stairRoot.transform,
                new Vector3(parapetX, parapetHeight * 0.5f, run * 0.5f),
                new Vector3(parapetW, parapetHeight, run + 0.20f),
                Quaternion.identity, matWall, withCollider: true, useLocal: true);

            // 4. Optional flush landing wedge behind angled staircase top so there is ZERO corner seam gap
            if (addFlushTopLanding)
            {
                float landingDepth = 3.00f;
                CreateBox($"{name}_FlushTopLanding", stairRoot.transform,
                    new Vector3(0f, rise * 0.5f, run + landingDepth * 0.5f),
                    new Vector3(clearWidth + parapetW * 2f, rise, landingDepth),
                    Quaternion.identity, matLanding, withCollider: true, useLocal: true);
            }

            // Verify ramp top & bottom seam points in world space
            Vector3 rampTopWorld = rampCol.transform.TransformPoint(new Vector3(0f, RampThickness * 0.5f, rampLength * 0.5f));
            Vector3 rampBotWorld = rampCol.transform.TransformPoint(new Vector3(0f, RampThickness * 0.5f, -rampLength * 0.5f));
            sb.AppendLine($"Built {name}: width={clearWidth:F2}m, run={run:F2}m, rise={rise:F2}m, slope={pitchDeg:F1}deg | botSeam={rampBotWorld:F3} -> topSeam={rampTopWorld:F3}");

            if (Mathf.Abs(rampBotWorld.y) > 0.005f || Mathf.Abs(rampTopWorld.y - rise) > 0.005f)
            {
                throw new InvalidOperationException($"SAFETY_STOP: {name} seam precision failed (botY={rampBotWorld.y:F4}, topY={rampTopWorld.y:F4}).");
            }
        }

        static void VerifyStairRouteClear(Transform stairRoot, Transform arenaRoot, StringBuilder sb)
        {
            if (stairRoot == null) throw new InvalidOperationException("SAFETY_STOP: Missing stair root during verification.");
            var ramp = stairRoot.Find($"{stairRoot.name}_CollisionRamp");
            var bc = ramp.GetComponent<BoxCollider>();
            // Sweep along the ramp center 1.0m above the ramp surface (character torso height) to prove no blocking collider crosses the stair!
            Vector3 probeCenter = ramp.TransformPoint(new Vector3(0f, (RampThickness * 0.5f) + 1.00f, 0f));
            Vector3 halfExtents = new Vector3((bc.size.x * 0.5f) - 0.08f, 0.75f, (bc.size.z * 0.5f) - 0.08f);
            Collider[] blockers = Physics.OverlapBox(probeCenter, halfExtents, ramp.rotation, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => c.transform.IsChildOf(arenaRoot) && c != bc)
                .ToArray();
            sb.AppendLine($"  StairClearance {stairRoot.name}: blockersInCorridor={blockers.Length} [{string.Join(", ", blockers.Select(b => b.name))}]");
            if (blockers.Length > 0)
            {
                throw new InvalidOperationException($"SAFETY_STOP: Stair {stairRoot.name} corridor blocked by: {string.Join(", ", blockers.Select(b => b.name))}");
            }
        }

        static void BuildPerimeterWall(string name, Transform parent, Vector3 p0, Vector3 p1, float thickness, float visualHeight, float colliderHeight, Material matWall)
        {
            Vector3 delta = p1 - p0;
            float len = delta.magnitude;
            Vector3 mid = (p0 + p1) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            GameObject wallGroup = new GameObject(name);
            wallGroup.transform.SetParent(parent, false);
            wallGroup.transform.position = mid;
            wallGroup.transform.rotation = rot;

            // Visual sandstone parapet
            CreateBox($"{name}_Visual", wallGroup.transform,
                new Vector3(0f, visualHeight * 0.5f, 0f),
                new Vector3(thickness, visualHeight, len + 0.30f),
                Quaternion.identity, matWall, withCollider: false, useLocal: true);

            // Containment collider (slightly taller invisible top to prevent jump-outs)
            GameObject colObj = new GameObject($"{name}_Collider");
            colObj.transform.SetParent(wallGroup.transform, false);
            colObj.transform.localPosition = new Vector3(0f, colliderHeight * 0.5f, 0f);
            var bc = colObj.AddComponent<BoxCollider>();
            bc.size = new Vector3(thickness, colliderHeight, len + 0.30f);
            bc.isTrigger = false;
        }

        static void SeatCharacter(Scene scene, string name, float targetY, StringBuilder sb)
        {
            var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
            if (go == null)
            {
                sb.AppendLine($"  NOTE: Character '{name}' not found in scene.");
                return;
            }
            Vector3 oldPos = go.transform.position;
            go.transform.position = new Vector3(oldPos.x, targetY, oldPos.z);
            sb.AppendLine($"Seated {name}: {oldPos:F2} -> {go.transform.position:F2}");
        }

        static Transform CreateGroup(string name, Transform parent)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            return g.transform;
        }

        static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool withCollider, int layer = 0, bool useLocal = false)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = layer;
            box.transform.SetParent(parent, false);
            if (useLocal)
            {
                box.transform.localPosition = pos;
                box.transform.localRotation = rot;
            }
            else
            {
                box.transform.position = pos;
                box.transform.rotation = rot;
            }
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!withCollider)
            {
                var c = box.GetComponent<BoxCollider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            return box;
        }

        static Material EnsureMaterial(string assetPath, Shader shader, Color baseColor, float smoothness)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string dir = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            Directory.CreateDirectory(Path.Combine(projectRoot, dir.Replace('/', Path.DirectorySeparatorChar)));

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
