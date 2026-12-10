using System;
using System.Collections.Generic;
using System.IO;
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
    /// CrystalGarden Batch 2A (structure, chamfered tiled sandstone courtyard, refined 2-tier plinth,
    /// open rear sightline, exterior water channels & turquoise water) + Batch 2B (playable architecture
    /// using our 15 imported environment prefabs) builder. Lives outside Assets/ under AgentScripts/.
    /// Does NOT touch Arena_Blockout_V2, gameplay scripts, MatchManager, or source prefab assets.
    /// </summary>
    public static class CrystalGardenBatch2ABBuilder
    {
        const string TargetScenePath = "Assets/Scenes/Arena_CrystalGarden.unity";
        const string RootName = "CrystalGardenArena";
        const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
        const string ArtDir = "Assets/Art/Environment/CrystalGarden";
        const string MaterialDir = ArtDir + "/Materials";
        const string TextureDir = ArtDir + "/Textures";
        const string MeshDir = ArtDir + "/Meshes";

        const float TerraceY = 1.50f;
        const float RampRun = 3.50f;
        const float RampThickness = 0.40f;
        const int VisualStepCount = 12;

        // Shared water elevations (strictly outside 05_CourtyardPerimeter)
        const float WaterSurfaceY = -0.25f;
        const float CanalBedTopY = -0.90f;
        const float CanalBedBottomY = -1.10f;
        const float OuterCurbTopY = 0.55f;

        public static string BuildBatch2AB()
        {
            var sb = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != TargetScenePath)
                throw new InvalidOperationException($"SAFETY_STOP: Expected active scene '{TargetScenePath}', got '{scene.path}'.");
            if (Application.isPlaying)
                throw new InvalidOperationException("SAFETY_STOP: Cannot build in Play Mode.");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null || !urpLit.isSupported)
                throw new InvalidOperationException("SAFETY_STOP: URP/Lit shader unavailable.");

            // 1. Ensure procedural seamless warm sandstone flagstone textures & URP materials
            EnsureDirectory(MaterialDir);
            EnsureDirectory(TextureDir);
            EnsureDirectory(MeshDir);

            string albedoTexPath = $"{TextureDir}/T_CG_Sandstone_Flagstone_D.png";
            string normalTexPath = $"{TextureDir}/T_CG_Sandstone_Flagstone_N.png";
            GenerateSeamlessSandstoneTextures(albedoTexPath, normalTexPath);

            Texture2D texAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoTexPath);
            Texture2D texNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalTexPath);
            if (texAlbedo == null || texNormal == null)
                throw new InvalidOperationException("SAFETY_STOP: Failed to load generated sandstone textures.");

            Material matFloor = EnsureTexturedStoneMaterial($"{MaterialDir}/M_CG_Sandstone_Floor.mat", urpLit, texAlbedo, texNormal,
                new Color(1.00f, 0.96f, 0.88f, 1f), smoothness: 0.22f, bumpScale: 0.72f, tiling: new Vector2(1f, 1f));
            Material matTerrace = EnsureTexturedStoneMaterial($"{MaterialDir}/M_CG_Sandstone_Terrace.mat", urpLit, texAlbedo, texNormal,
                new Color(1.00f, 0.98f, 0.91f, 1f), smoothness: 0.24f, bumpScale: 0.65f, tiling: new Vector2(1f, 1f));
            Material matTrim = EnsureTexturedStoneMaterial($"{MaterialDir}/M_CG_Sandstone_Trim.mat", urpLit, texAlbedo, texNormal,
                new Color(0.96f, 0.89f, 0.77f, 1f), smoothness: 0.20f, bumpScale: 0.78f, tiling: new Vector2(1f, 1f));
            Material matPlinth = EnsureTexturedStoneMaterial($"{MaterialDir}/M_CG_Sandstone_Plinth.mat", urpLit, texAlbedo, texNormal,
                new Color(0.98f, 0.94f, 0.85f, 1f), smoothness: 0.26f, bumpScale: 0.55f, tiling: new Vector2(1.4f, 1.4f));
            Material matPlinthInner = EnsureTexturedStoneMaterial($"{MaterialDir}/M_CG_Sandstone_PlinthInner.mat", urpLit, texAlbedo, texNormal,
                new Color(0.84f, 0.88f, 0.90f, 1f), smoothness: 0.34f, bumpScale: 0.45f, tiling: new Vector2(1.2f, 1.2f));
            Material matCanalBed = EnsureFlatStoneMaterial($"{MaterialDir}/M_CG_CanalBed.mat", urpLit,
                new Color(0.06f, 0.28f, 0.36f, 1f), smoothness: 0.25f);
            Material matWater = EnsureTurquoiseWaterMaterial($"{MaterialDir}/M_CG_Water_Turquoise.mat", urpLit, sb);

            // 2. Replace ONLY our own CrystalGardenArena root (clean deterministic rebuild)
            GameObject existingRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (existingRoot != null)
                UnityEngine.Object.DestroyImmediate(existingRoot);

            GameObject arenaRoot = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(arenaRoot, scene);

            Transform grpFloor = CreateGroup("01_CourtyardFloor", arenaRoot.transform);
            Transform grpNorth = CreateGroup("02_NorthTerrace", arenaRoot.transform);
            Transform grpBackStairs = CreateGroup("03_BackStairs", arenaRoot.transform);
            Transform grpSouth = CreateGroup("04_SouthTerrace_FrontStairs", arenaRoot.transform);
            Transform grpPerimeter = CreateGroup("05_CourtyardPerimeter", arenaRoot.transform);
            Transform grpWater = CreateGroup("06_ExteriorWaterCanals", arenaRoot.transform);
            Transform grpBatch2B = CreateGroup("07_Batch2B_PlayableArchitecture", arenaRoot.transform);

            // =========================================================================
            // BATCH 2A — STRUCTURE, CHAMFERED COURTYARD FLOOR, 2-TIER PLINTH & WATER
            // =========================================================================

            // Disable ONLY Ground's MeshRenderer so sunken exterior canals (Y=-0.25 / -0.90) are visible;
            // Ground's MeshCollider remains ENABLED and UNTOUCHED as the single continuous Y=0.00 physics floor!
            GameObject groundGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Ground");
            if (groundGo == null)
                throw new InvalidOperationException("SAFETY_STOP: Ground object not found.");
            var groundMr = groundGo.GetComponent<MeshRenderer>();
            if (groundMr != null) groundMr.enabled = false;
            var groundCol = groundGo.GetComponent<MeshCollider>();
            if (groundCol == null || !groundCol.enabled)
                throw new InvalidOperationException("SAFETY_STOP: Ground MeshCollider is missing or disabled!");
            sb.AppendLine("Ground: MeshCollider preserved ENABLED (Y=0.00), MeshRenderer disabled for exterior water canal visibility.");

            // --- 01. CHAMFERED OCTAGONAL COURTYARD FLOOR + REFINED 2-TIER CIRCULAR PLINTH ---
            Mesh octagonMesh = CreateAndSaveOctagonMesh($"{MeshDir}/Mesh_CG_CourtyardOctagon.asset", uvScale: 0.28f);
            GameObject octFloor = new GameObject("Courtyard_OctagonalFloor");
            octFloor.layer = 2; // Ignore Raycast for visual sheet
            octFloor.transform.SetParent(grpFloor, false);
            octFloor.transform.position = new Vector3(0f, 0.005f, 0f);
            octFloor.AddComponent<MeshFilter>().sharedMesh = octagonMesh;
            octFloor.AddComponent<MeshRenderer>().sharedMaterial = matFloor;
            // NO collider on visual floor sheet
            sb.AppendLine("Built Courtyard_OctagonalFloor (9-vert convex octagon, world-space tiling UVs, collider=None).");

            // Tier 1 Outer Circular Plinth: dia 7.20m (r=3.60m), Y=[0.00..0.12m]
            GameObject plinthT1 = CreateCylinderPlinth("Center_Plinth_Tier1_Outer", grpFloor,
                diameter: 7.20f, bottomY: 0.00f, topY: 0.12f, mat: matPlinth, segments: 48,
                meshAssetPath: $"{MeshDir}/Mesh_CG_PlinthTier1.asset");
            // Tier 2 Inner Circular Plinth: dia 4.40m (r=2.20m), Y=[0.10..0.26m] (2cm overlap into Tier1 prevents NavMesh seam)
            GameObject plinthT2 = CreateCylinderPlinth("Center_Plinth_Tier2_Inner", grpFloor,
                diameter: 4.40f, bottomY: 0.10f, topY: 0.26f, mat: matPlinthInner, segments: 48,
                meshAssetPath: $"{MeshDir}/Mesh_CG_PlinthTier2.asset");
            sb.AppendLine("Built 2-tier Center Plinth: Tier1 dia=7.20m Y=0.12m, Tier2 dia=4.40m Y=0.26m (flat MeshColliders, step<=0.14m).");

            // --- 02. RAISED NORTH TERRACE (RED TEAM, TOP Y = +1.50m) + OPEN REAR SIGHTLINE ---
            CreateWorldUVBox("Terrace_North_Main", grpNorth,
                new Vector3(0f, TerraceY * 0.5f, 17.25f), new Vector3(24.0f, TerraceY, 7.50f), Quaternion.identity,
                matTerrace, withCollider: true, uvScale: 0.28f, meshPath: $"{MeshDir}/Mesh_CG_TerraceNorthMain.asset");

            CreateWorldUVBox("Terrace_North_CenterBalcony", grpNorth,
                new Vector3(0f, TerraceY * 0.5f, 12.75f), new Vector3(8.40f, TerraceY, 1.50f), Quaternion.identity,
                matTerrace, withCollider: true, uvScale: 0.28f, meshPath: $"{MeshDir}/Mesh_CG_TerraceNorthBalcony.asset");

            // Low parapet along center balcony rim — visual dressed by StoneParapet (28); collider-only structural shell!
            CreateSplitWall("Parapet_North_CenterBalcony", grpNorth,
                new Vector3(0f, 1.925f, 12.25f), new Vector3(8.00f, 0.85f, 0.50f),
                new Vector3(0f, 2.50f, 12.25f), new Vector3(8.00f, 2.00f, 0.50f),
                Quaternion.identity, matTrim, showVisual: false);

            // Balcony side walls connecting balcony parapet to Terrace_North_Main cleanly
            CreateSplitWall("Balcony_SideWall_W", grpNorth,
                new Vector3(-3.95f, 1.925f, 12.875f), new Vector3(0.50f, 0.85f, 1.25f),
                new Vector3(-3.95f, 2.50f, 12.875f), new Vector3(0.50f, 2.00f, 1.25f),
                Quaternion.identity, matTrim);
            CreateSplitWall("Balcony_SideWall_E", grpNorth,
                new Vector3(3.95f, 1.925f, 12.875f), new Vector3(0.50f, 0.85f, 1.25f),
                new Vector3(3.95f, 2.50f, 12.875f), new Vector3(0.50f, 2.00f, 1.25f),
                Quaternion.identity, matTrim);

            // FIX REAR SIGHTLINE OBSTRUCTION:
            // Wall_North_Back visual is a low 0.80m parapet above terrace (Y=0..2.30), while invisible containment collider goes Y=0..4.00!
            CreateSplitWall("Wall_North_Back", grpNorth,
                new Vector3(0f, 1.15f, 21.40f), new Vector3(26.0f, 2.30f, 0.80f),
                new Vector3(0f, 2.00f, 21.40f), new Vector3(26.0f, 4.00f, 0.80f),
                Quaternion.identity, matTrim);

            // North terrace side walls: visual 1.00m above terrace (Y=0..2.50) to keep NW/NE moat sightlines open, collider Y=0..4.00
            CreateSplitWall("Wall_North_WestSide", grpNorth,
                new Vector3(-12.50f, 1.25f, 17.25f), new Vector3(1.00f, 2.50f, 7.50f),
                new Vector3(-12.50f, 2.00f, 17.25f), new Vector3(1.00f, 4.00f, 7.50f),
                Quaternion.identity, matTrim);
            CreateSplitWall("Wall_North_EastSide", grpNorth,
                new Vector3(12.50f, 1.25f, 17.25f), new Vector3(1.00f, 2.50f, 7.50f),
                new Vector3(12.50f, 2.00f, 17.25f), new Vector3(1.00f, 4.00f, 7.50f),
                Quaternion.identity, matTrim);

            // --- 03. TWO MIRRORED BACK STAIRS (NW & NE) + CHEEK/SHOULDER SEALS ---
            BuildStairAssembly("BackStair_NW", grpBackStairs,
                topMidpoint: new Vector3(-7.40f, TerraceY, 13.30f),
                climbYawDegrees: -25f,
                clearWidth: 3.60f,
                run: RampRun,
                rise: TerraceY,
                matStair: matTerrace,
                matWall: matTrim,
                addFlushTopLanding: true,
                matLanding: matTerrace,
                parapetHeight: 2.25f,
                extendTopParapet: 0.10f,
                sb: sb);

            BuildStairAssembly("BackStair_NE", grpBackStairs,
                topMidpoint: new Vector3(7.40f, TerraceY, 13.30f),
                climbYawDegrees: 25f,
                clearWidth: 3.60f,
                run: RampRun,
                rise: TerraceY,
                matStair: matTerrace,
                matWall: matTrim,
                addFlushTopLanding: true,
                matLanding: matTerrace,
                parapetHeight: 2.25f,
                extendTopParapet: 0.10f,
                sb: sb);

            // Diagonal inner cheek seals (strictly outside BackStair clearWidth!) & outer shoulder seals
            BuildPerimeterWall("BackStair_NW_InnerSeal", grpBackStairs,
                new Vector3(-4.00f, 0f, 12.50f), new Vector3(-5.25f, 0f, 13.85f), 0.45f, 2.15f, 3.50f, matTrim);
            BuildPerimeterWall("BackStair_NE_InnerSeal", grpBackStairs,
                new Vector3(4.00f, 0f, 12.50f), new Vector3(5.25f, 0f, 13.85f), 0.45f, 2.15f, 3.50f, matTrim);
            BuildPerimeterWall("BackStair_NW_OuterShoulder", grpBackStairs,
                new Vector3(-9.48f, 0f, 12.33f), new Vector3(-10.20f, 0f, 13.50f), 0.75f, 2.00f, 3.50f, matTrim);
            BuildPerimeterWall("BackStair_NE_OuterShoulder", grpBackStairs,
                new Vector3(9.48f, 0f, 12.33f), new Vector3(10.20f, 0f, 13.50f), 0.75f, 2.00f, 3.50f, matTrim);

            // --- 04. RAISED SOUTH TERRACE (BLUE TEAM, TOP Y = +1.50m) — EXACT Z-MIRROR OF RED NORTH TERRACE ---
            CreateWorldUVBox("Terrace_South_Main", grpSouth,
                new Vector3(0f, TerraceY * 0.5f, -17.25f), new Vector3(24.0f, TerraceY, 7.50f), Quaternion.identity,
                matTerrace, withCollider: true, uvScale: 0.28f, meshPath: $"{MeshDir}/Mesh_CG_TerraceSouthMain.asset");

            // Mirrored South Center Balcony (Z = -12.75, exact Z-mirror of Terrace_North_CenterBalcony)
            CreateWorldUVBox("Terrace_South_CenterBalcony", grpSouth,
                new Vector3(0f, TerraceY * 0.5f, -12.75f), new Vector3(8.40f, TerraceY, 1.50f), Quaternion.identity,
                matTerrace, withCollider: true, uvScale: 0.28f, meshPath: $"{MeshDir}/Mesh_CG_TerraceSouthBalcony.asset");

            // Low parapet along South center balcony rim (visual dressed by StoneParapet; collider-only structural shell!)
            CreateSplitWall("Parapet_South_CenterBalcony", grpSouth,
                new Vector3(0f, 1.925f, -12.25f), new Vector3(8.00f, 0.85f, 0.50f),
                new Vector3(0f, 2.50f, -12.25f), new Vector3(8.00f, 2.00f, 0.50f),
                Quaternion.identity, matTrim, showVisual: false);

            // Mirrored balcony side walls connecting South balcony parapet cleanly to Terrace_South_Main
            CreateSplitWall("Balcony_South_SideWall_W", grpSouth,
                new Vector3(-3.95f, 1.925f, -12.875f), new Vector3(0.50f, 0.85f, 1.25f),
                new Vector3(-3.95f, 2.50f, -12.875f), new Vector3(0.50f, 2.00f, 1.25f),
                Quaternion.identity, matTrim);
            CreateSplitWall("Balcony_South_SideWall_E", grpSouth,
                new Vector3(3.95f, 1.925f, -12.875f), new Vector3(0.50f, 0.85f, 1.25f),
                new Vector3(3.95f, 2.50f, -12.875f), new Vector3(0.50f, 2.00f, 1.25f),
                Quaternion.identity, matTrim);

            // TWO MIRRORED ANGLED SOUTH STAIRCASES (FrontStair_SW & FrontStair_SE, exact Z-mirror of BackStair_NW & BackStair_NE!)
            // Old single central FrontStair_Main and Parapet_South_WestWing/EastWing are completely removed (zero remnants!).
            BuildStairAssembly("FrontStair_SW", grpSouth,
                topMidpoint: new Vector3(-7.40f, TerraceY, -13.30f),
                climbYawDegrees: 205f, // 180 - (-25) -> climbs toward (-sin25, -cos25) = SW
                clearWidth: 3.60f,
                run: RampRun,
                rise: TerraceY,
                matStair: matTerrace,
                matWall: matTrim,
                addFlushTopLanding: true,
                matLanding: matTerrace,
                parapetHeight: 2.25f,
                extendTopParapet: 0.10f,
                sb: sb);

            BuildStairAssembly("FrontStair_SE", grpSouth,
                topMidpoint: new Vector3(7.40f, TerraceY, -13.30f),
                climbYawDegrees: 155f, // 180 - (+25) -> climbs toward (+sin25, -cos25) = SE
                clearWidth: 3.60f,
                run: RampRun,
                rise: TerraceY,
                matStair: matTerrace,
                matWall: matTrim,
                addFlushTopLanding: true,
                matLanding: matTerrace,
                parapetHeight: 2.25f,
                extendTopParapet: 0.10f,
                sb: sb);

            // Mirrored diagonal inner cheek seals & outer shoulder seals (strictly outside 3.60m clearWidth!)
            BuildPerimeterWall("FrontStair_SW_InnerSeal", grpSouth,
                new Vector3(-4.00f, 0f, -12.50f), new Vector3(-5.25f, 0f, -13.85f), 0.45f, 2.15f, 3.50f, matTrim);
            BuildPerimeterWall("FrontStair_SE_InnerSeal", grpSouth,
                new Vector3(4.00f, 0f, -12.50f), new Vector3(5.25f, 0f, -13.85f), 0.45f, 2.15f, 3.50f, matTrim);
            BuildPerimeterWall("FrontStair_SW_OuterShoulder", grpSouth,
                new Vector3(-9.48f, 0f, -12.33f), new Vector3(-10.20f, 0f, -13.50f), 0.75f, 2.00f, 3.50f, matTrim);
            BuildPerimeterWall("FrontStair_SE_OuterShoulder", grpSouth,
                new Vector3(9.48f, 0f, -12.33f), new Vector3(10.20f, 0f, -13.50f), 0.75f, 2.00f, 3.50f, matTrim);

            // South terrace outer containment walls — exact Z-mirror of Wall_North_Back & Wall_North_WestSide/EastSide!
            CreateSplitWall("Wall_South_Back", grpSouth,
                new Vector3(0f, 1.15f, -21.40f), new Vector3(26.0f, 2.30f, 0.80f),
                new Vector3(0f, 2.00f, -21.40f), new Vector3(26.0f, 4.00f, 0.80f),
                Quaternion.identity, matTrim);
            CreateSplitWall("Wall_South_WestSide", grpSouth,
                new Vector3(-12.50f, 1.25f, -17.25f), new Vector3(1.00f, 2.50f, 7.50f),
                new Vector3(-12.50f, 2.00f, -17.25f), new Vector3(1.00f, 4.00f, 7.50f),
                Quaternion.identity, matTrim);
            CreateSplitWall("Wall_South_EastSide", grpSouth,
                new Vector3(12.50f, 1.25f, -17.25f), new Vector3(1.00f, 2.50f, 7.50f),
                new Vector3(12.50f, 2.00f, -17.25f), new Vector3(1.00f, 4.00f, 7.50f),
                Quaternion.identity, matTrim);

            // --- 05. SYMMETRIC CHAMFERED OCTAGONAL COURTYARD PERIMETER WALLS ---
            BuildPerimeterWall("Perimeter_West", grpPerimeter, new Vector3(-12.50f, 0f, -7.50f), new Vector3(-12.50f, 0f, 7.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: false);
            BuildPerimeterWall("Perimeter_East", grpPerimeter, new Vector3(12.50f, 0f, -7.50f), new Vector3(12.50f, 0f, 7.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: false);
            BuildPerimeterWall("Perimeter_NW_Chamfer", grpPerimeter, new Vector3(-12.50f, 0f, 7.50f), new Vector3(-10.20f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: false);
            BuildPerimeterWall("Perimeter_NE_Chamfer", grpPerimeter, new Vector3(12.50f, 0f, 7.50f), new Vector3(10.20f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: false);
            BuildPerimeterWall("Perimeter_NW_Cap", grpPerimeter, new Vector3(-12.50f, 0f, 13.50f), new Vector3(-10.20f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: true);
            BuildPerimeterWall("Perimeter_NE_Cap", grpPerimeter, new Vector3(10.20f, 0f, 13.50f), new Vector3(12.50f, 0f, 13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: true);
            BuildPerimeterWall("Perimeter_SW_Chamfer", grpPerimeter, new Vector3(-12.50f, 0f, -7.50f), new Vector3(-10.20f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: false);
            BuildPerimeterWall("Perimeter_SE_Chamfer", grpPerimeter, new Vector3(12.50f, 0f, -7.50f), new Vector3(10.20f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: false);
            BuildPerimeterWall("Perimeter_SW_Cap", grpPerimeter, new Vector3(-12.50f, 0f, -13.50f), new Vector3(-10.20f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: true);
            BuildPerimeterWall("Perimeter_SE_Cap", grpPerimeter, new Vector3(10.20f, 0f, -13.50f), new Vector3(12.50f, 0f, -13.50f), 1.00f, 2.00f, 3.50f, matTrim, showVisual: true);

            // --- 06. EXTERIOR SIDE WATER CHANNEL BEDS, TURQUOISE WATER SURFACES & OUTER CURBS (ZERO COLLIDERS) ---
            BuildExteriorWaterSystem(grpWater, matWater, matCanalBed, matTrim, sb);

            // =========================================================================
            // BATCH 2B — PLAYABLE ARCHITECTURE USING OUR 15 IMPORTED PREFABS
            // =========================================================================
            BuildBatch2BPrefabs(grpBatch2B, sb);

            Physics.SyncTransforms();

            // --- SAFETY CHECKS: STAIR CORRIDORS + SPAWN GROUNDING + NON-DESTRUCTIVE LEGACY CLEANUP ---
            sb.AppendLine();
            sb.AppendLine("=== POST-BUILD SAFETY VERIFICATION ===");
            VerifyStairRouteClear(grpBackStairs.Find("BackStair_NW"), arenaRoot.transform, sb);
            VerifyStairRouteClear(grpBackStairs.Find("BackStair_NE"), arenaRoot.transform, sb);
            VerifyStairRouteClear(grpSouth.Find("FrontStair_SW"), arenaRoot.transform, sb);
            VerifyStairRouteClear(grpSouth.Find("FrontStair_SE"), arenaRoot.transform, sb);

            // Keep legacy blockout & Torch_Test non-destructively disabled
            var oldLayout = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "ArenaLayout_V2");
            if (oldLayout != null && oldLayout.activeSelf) oldLayout.SetActive(false);
            var torchTest = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Torch_Test");
            if (torchTest != null && torchTest.activeSelf) torchTest.SetActive(false);

            // Verify all 7 spawns are still cleanly grounded on Y=1.50 terraces with ZERO body overlaps (NO spawn positions modified!)
            string[] allChars = { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" };
            foreach (string cn in allChars)
            {
                var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == cn);
                if (go == null) { sb.AppendLine($"  WARNING: {cn} not found!"); continue; }
                Vector3 pos = go.transform.position;
                bool hitGround = Physics.Raycast(pos + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore);
                Collider[] overlaps = Physics.OverlapCapsule(
                    new Vector3(pos.x, TerraceY + 0.55f, pos.z),
                    new Vector3(pos.x, TerraceY + 1.50f, pos.z),
                    0.48f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => !c.transform.IsChildOf(go.transform) && c.transform != go.transform
                        && c.GetComponentInParent<CharacterController>() == null
                        && c.GetComponentInParent<NavMeshAgent>() == null)
                    .ToArray();
                sb.AppendLine($"  Spawn {cn}: pos={pos:F2} | floor={(hitGround ? $"{hit.collider.name}@Y={hit.point.y:F3}" : "NONE")} | overlaps={overlaps.Length}");
                if (!hitGround || Mathf.Abs(hit.point.y - TerraceY) > 0.02f)
                    throw new InvalidOperationException($"SAFETY_STOP: {cn} not grounded on Y={TerraceY} terrace.");
                if (overlaps.Length > 0)
                    throw new InvalidOperationException($"SAFETY_STOP: {cn} overlaps: {string.Join(", ", overlaps.Select(o => o.name))}");
            }

            // Triangle & instance budget summary
            long totalTris = 0;
            long batch2BTris = 0;
            int meshCount = 0;
            foreach (var mf in arenaRoot.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null) continue;
                long idx = 0;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) idx += mf.sharedMesh.GetIndexCount(s);
                long tris = idx / 3;
                totalTris += tris;
                if (mf.transform.IsChildOf(grpBatch2B)) batch2BTris += tris;
                meshCount++;
            }
            sb.AppendLine($"Geometry Summary: activeMeshFilters={meshCount}, totalArenaTris={totalTris:N0}, batch2BPrefabTris={batch2BTris:N0}");

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            bool savedScene = EditorSceneManager.SaveScene(scene);
            sb.AppendLine($"Scene saved ({TargetScenePath}): {savedScene}, isDirty={scene.isDirty}");

            return sb.ToString();
        }

        // =========================================================================
        // BATCH 2B PLACEMENT MANIFEST
        // =========================================================================
        static void BuildBatch2BPrefabs(Transform parent, StringBuilder sb)
        {
            var pfCrystal = LoadPrefab("CrystalPedestal");
            var pfParapet = LoadPrefab("StoneParapet");
            var pfTempleWall = LoadPrefab("TempleWall");
            var pfCornerIn = LoadPrefab("WallInnerCorner");
            var pfCornerOut = LoadPrefab("WallOuterCorner");
            var pfPillar = LoadPrefab("AncientPillar");
            var pfWaterCanal = LoadPrefab("WaterCanal");
            var pfTorch = LoadPrefab("Torch_Stone");

            int placed = 0;

            // 1. Central CrystalPedestal on 2-tier circular plinth (topY = 0.26m)
            Transform grpCenter = CreateGroup("01_Centerpiece", parent);
            var crystal = PlacePrefab(pfCrystal, "CrystalPedestal_Center", grpCenter,
                new Vector3(0f, 0.26f, 0f), Quaternion.identity, new Vector3(1.45f, 1.45f, 1.45f),
                keepColliders: true);
            // Add NavMeshModifier (Not Walkable) so bots never try to climb pedestal base regardless of agentClimb
            AddNotWalkableModifier(crystal);
            placed++;

            // 2. Two symmetrical courtyard low-cover lines (West X=-7.60, East X=+7.60, Z=-2.70..+2.70)
            // Inner aisle (3.60..7.36) = 3.76m; Outer flank aisle (7.84..12.00) = 4.16m -> ZERO choke points!
            // Disable individual prefab colliders and use ONE continuous seam-free BoxCollider (H=1.10m) + NotWalkable per side!
            Transform grpCover = CreateGroup("02_SymmetricalLowCover", parent);
            foreach (float sideSign in new[] { -1f, 1f })
            {
                string sideName = sideSign < 0 ? "West" : "East";
                float yaw = sideSign < 0 ? 90f : 270f;
                GameObject coverGroup = new GameObject($"LowCover_{sideName}");
                coverGroup.transform.SetParent(grpCover, false);
                coverGroup.transform.position = new Vector3(sideSign * 7.60f, 0f, 0f);

                // Two StoneParapet segments (2.0m * 1.35 = 2.70m each -> 5.40m continuous low cover, 1.03m tall, 0.42m thick)
                PlacePrefab(pfParapet, $"Cover_{sideName}_South", coverGroup.transform,
                    new Vector3(sideSign * 7.60f, 0f, -1.35f), Quaternion.Euler(0f, yaw, 0f), new Vector3(1.35f, 1.15f, 1.25f),
                    keepColliders: false);
                PlacePrefab(pfParapet, $"Cover_{sideName}_North", coverGroup.transform,
                    new Vector3(sideSign * 7.60f, 0f, 1.35f), Quaternion.Euler(0f, yaw, 0f), new Vector3(1.35f, 1.15f, 1.25f),
                    keepColliders: false);
                placed += 2;

                // Clean continuous BoxCollider (H=1.10m > agentClimb 0.75m) + NavMeshModifier NotWalkable
                var col = coverGroup.AddComponent<BoxCollider>();
                col.isTrigger = false;
                col.center = new Vector3(0f, 0.55f, 0f);
                col.size = new Vector3(0.46f, 1.10f, 5.40f);
                AddNotWalkableModifier(coverGroup);
            }

            // 3. Dress terrace & balcony parapets using StoneParapet (28) — ALL colliders DISABLED (Phase 1 owns collision!)
            Transform grpParapets = CreateGroup("03_TerraceParapetDressing", parent);
            // North Center Balcony (8.00m span at Z=12.25, Y=1.50 -> 2 segments of 4.00m, scaleX=2.00, height ~0.92m)
            PlacePrefab(pfParapet, "ParapetDress_NorthBalcony_W", grpParapets,
                new Vector3(-2.00f, TerraceY, 12.25f), Quaternion.identity, new Vector3(2.00f, 1.03f, 1.50f), keepColliders: false);
            PlacePrefab(pfParapet, "ParapetDress_NorthBalcony_E", grpParapets,
                new Vector3(2.00f, TerraceY, 12.25f), Quaternion.identity, new Vector3(2.00f, 1.03f, 1.50f), keepColliders: false);
            placed += 2;

            // South Center Balcony (8.00m span at Z=-12.25, Y=1.50 — exact Z-mirror of North Center Balcony!)
            PlacePrefab(pfParapet, "ParapetDress_SouthBalcony_W", grpParapets,
                new Vector3(-2.00f, TerraceY, -12.25f), Quaternion.Euler(0f, 180f, 0f), new Vector3(2.00f, 1.03f, 1.50f), keepColliders: false);
            PlacePrefab(pfParapet, "ParapetDress_SouthBalcony_E", grpParapets,
                new Vector3(2.00f, TerraceY, -12.25f), Quaternion.Euler(0f, 180f, 0f), new Vector3(2.00f, 1.03f, 1.50f), keepColliders: false);
            placed += 2;

            // 4. Dress courtyard perimeter walls using TempleWall (19) — ALL colliders DISABLED (Phase 1 owns 3.50m containment!)
            Transform grpPerimDress = CreateGroup("04_PerimeterWallDressing", parent);
            // West & East straight walls (15.0m -> 4 segments of 3.75m each, scaleX=1.88, scaleY=1.34 -> 2.04m tall, scaleZ=1.42 -> 1.02m thick)
            float[] flankZs = { -5.625f, -1.875f, 1.875f, 5.625f };
            for (int i = 0; i < flankZs.Length; i++)
            {
                PlacePrefab(pfTempleWall, $"WallDress_PerimW_{i + 1}", grpPerimDress,
                    new Vector3(-12.50f, 0f, flankZs[i]), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.88f, 1.34f, 1.42f), keepColliders: false);
                PlacePrefab(pfTempleWall, $"WallDress_PerimE_{i + 1}", grpPerimDress,
                    new Vector3(12.50f, 0f, flankZs[i]), Quaternion.Euler(0f, 270f, 0f), new Vector3(1.88f, 1.34f, 1.42f), keepColliders: false);
                placed += 2;
            }

            // Symmetric chamfered perimeter walls (2 segments each, clockwise winding so +Z faces OUTWARD identically on all 4 chamfers!)
            placed += PlaceWallRun(pfTempleWall, "WallDress_ChamferNW", grpPerimDress,
                new Vector3(-12.50f, 0f, 7.50f), new Vector3(-10.20f, 0f, 13.50f), 2, 1.34f, 1.42f);
            placed += PlaceWallRun(pfTempleWall, "WallDress_ChamferNE", grpPerimDress,
                new Vector3(10.20f, 0f, 13.50f), new Vector3(12.50f, 0f, 7.50f), 2, 1.34f, 1.42f);
            placed += PlaceWallRun(pfTempleWall, "WallDress_ChamferSW", grpPerimDress,
                new Vector3(-10.20f, 0f, -13.50f), new Vector3(-12.50f, 0f, -7.50f), 2, 1.34f, 1.42f);
            placed += PlaceWallRun(pfTempleWall, "WallDress_ChamferSE", grpPerimDress,
                new Vector3(12.50f, 0f, -7.50f), new Vector3(10.20f, 0f, -13.50f), 2, 1.34f, 1.42f);

            // 5. Genuine 90-degree corners ONLY — exact front-back symmetry using WallOuterCorner (22) on all 4 rear terrace 90° corners!
            // Colliders DISABLED (terrace outer containment walls own collision). Zero usage on chamfered corners.
            Transform grpCorners = CreateGroup("05_Corners90Deg", parent);
            // yaw=0° -> (-X, +Z) NW; yaw=90° -> (+Z, +X) NE; yaw=270° -> (-Z, -X) SW; yaw=180° -> (+X, -Z) SE
            PlacePrefab(pfCornerOut, "CornerOuter90_NorthWest", grpCorners,
                new Vector3(-11.20f, TerraceY, 20.20f), Quaternion.Euler(0f, 0f, 0f), new Vector3(1.05f, 0.72f, 1.05f), keepColliders: false);
            PlacePrefab(pfCornerOut, "CornerOuter90_NorthEast", grpCorners,
                new Vector3(11.20f, TerraceY, 20.20f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.05f, 0.72f, 1.05f), keepColliders: false);
            PlacePrefab(pfCornerOut, "CornerOuter90_SouthWest", grpCorners,
                new Vector3(-11.20f, TerraceY, -20.20f), Quaternion.Euler(0f, 270f, 0f), new Vector3(1.05f, 0.72f, 1.05f), keepColliders: false);
            PlacePrefab(pfCornerOut, "CornerOuter90_SouthEast", grpCorners,
                new Vector3(11.20f, TerraceY, -20.20f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.05f, 0.72f, 1.05f), keepColliders: false);
            placed += 4;

            // 6. Sparingly place AncientPillar (32) — 4 exterior hero temple piers framing West/East water moats (colliders DISABLED)
            Transform grpPillars = CreateGroup("06_ExteriorHeroPillars", parent);
            PlacePrefab(pfPillar, "Pillar_Exterior_WestSouth", grpPillars,
                new Vector3(-17.80f, -0.50f, -6.50f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.0f, 2.5f, 2.0f), keepColliders: false);
            PlacePrefab(pfPillar, "Pillar_Exterior_WestNorth", grpPillars,
                new Vector3(-17.80f, -0.50f, 6.50f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.0f, 2.5f, 2.0f), keepColliders: false);
            PlacePrefab(pfPillar, "Pillar_Exterior_EastSouth", grpPillars,
                new Vector3(17.80f, -0.50f, -6.50f), Quaternion.Euler(0f, 270f, 0f), new Vector3(2.0f, 2.5f, 2.0f), keepColliders: false);
            PlacePrefab(pfPillar, "Pillar_Exterior_EastNorth", grpPillars,
                new Vector3(17.80f, -0.50f, 6.50f), Quaternion.Euler(0f, 270f, 0f), new Vector3(2.0f, 2.5f, 2.0f), keepColliders: false);
            placed += 4;

            // 7. Limited hero accent WaterCanal (10) — 2 segments only (1 West moat, 1 East moat, Collider=None)
            Transform grpCanals = CreateGroup("07_WaterCanalHeroAccents", parent);
            PlacePrefab(pfWaterCanal, "WaterCanal_Hero_West", grpCanals,
                new Vector3(-15.20f, -0.78f, 0.00f), Quaternion.identity, new Vector3(1.80f, 1.15f, 3.00f), keepColliders: false);
            PlacePrefab(pfWaterCanal, "WaterCanal_Hero_East", grpCanals,
                new Vector3(15.20f, -0.78f, 0.00f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.80f, 1.15f, 3.00f), keepColliders: false);
            placed += 2;

            // 8. Sparingly place Torch_Stone — 4 terrace corner torches (>= 4.2m clear of all 7 spawns, NO overlap with AncientPillar)
            // Preserve Torch_Stone.prefab native root rotation (270,0,0) & scale (1.7,1.7,1.7)! Colliders disabled for zero snagging.
            Transform grpTorches = CreateGroup("08_Torches", parent);
            Vector3[] torchPositions =
            {
                new Vector3(-10.20f, TerraceY, 19.60f),  // North West terrace corner (4.12m from EnemyBot2 at (-7,17))
                new Vector3(10.20f, TerraceY, 19.60f),   // North East terrace corner (4.12m from EnemyBot3 at (+7,17))
                new Vector3(-10.20f, TerraceY, -19.60f), // South West terrace corner (4.12m from FriendlyBot1 at (-7,-17))
                new Vector3(10.20f, TerraceY, -19.60f),  // South East terrace corner (4.12m from FriendlyBot2 at (+7,-17))
            };
            string[] torchNames = { "Torch_NorthWest", "Torch_NorthEast", "Torch_SouthWest", "Torch_SouthEast" };
            for (int i = 0; i < torchPositions.Length; i++)
            {
                var torch = PrefabUtility.InstantiatePrefab(pfTorch, grpTorches) as GameObject;
                torch.name = torchNames[i];
                torch.transform.position = torchPositions[i];
                // Keep prefab root rotation (-90,0,0) and scale (1.7,1.7,1.7) intact!
                DisableAllColliders(torch);
                placed++;
            }

            sb.AppendLine($"Batch 2B Prefabs Placed: {placed} instances (CrystalPedestal=1, StoneParapet=8, TempleWall=16, WallOuterCorner=4, AncientPillar=4, WaterCanal=2, Torch_Stone=4).");
            sb.AppendLine("Omitted/Deferred by design: StoneFloor(17), CourtyardMainPath(18), StoneStairs(03) (geometry/curb/ramp mismatch), plus Batch 2C/2D assets (Waterfall, TempleGate, StoneBridge, foliage, banners, VFX).");
        }

        static int PlaceWallRun(GameObject prefab, string prefix, Transform parent, Vector3 p0, Vector3 p1, int count, float scaleY, float scaleZ)
        {
            Vector3 delta = p1 - p0;
            float totalLen = delta.magnitude;
            float segLen = totalLen / count;
            // TempleWall length is along local X (2.00m @ scaleX=1)
            Vector3 dir = delta.normalized;
            // Local +X should point along dir -> local +Z points along Vector3.Cross(dir, Vector3.up)
            Quaternion rot = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up), Vector3.up);
            float scaleX = (segLen / 2.0f) + 0.04f; // slight 4cm overlap hides seams

            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector3 pos = Vector3.Lerp(p0, p1, t);
                PlacePrefab(prefab, $"{prefix}_{i + 1}", parent, pos, rot, new Vector3(scaleX, scaleY, scaleZ), keepColliders: false);
            }
            return count;
        }

        static GameObject PlacePrefab(GameObject prefab, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, bool keepColliders)
        {
            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) throw new InvalidOperationException($"Failed to instantiate prefab {prefab.name}");
            inst.name = name;
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.transform.localScale = scale;
            if (!keepColliders) DisableAllColliders(inst);
            return inst;
        }

        static void DisableAllColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
        }

        static void AddNotWalkableModifier(GameObject go)
        {
            var mod = go.GetComponent<NavMeshModifier>();
            if (mod == null) mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // Not Walkable
            mod.applyToChildren = true;
            mod.ignoreFromBuild = false;
        }

        static GameObject LoadPrefab(string name)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) throw new FileNotFoundException($"Missing prefab: {path}");
            return pf;
        }

        // =========================================================================
        // BATCH 2A EXTERIOR WATER SYSTEM (NO COLLIDERS!)
        // =========================================================================
        static void BuildExteriorWaterSystem(Transform parent, Material matWater, Material matBed, Material matCurb, StringBuilder sb)
        {
            // 12 strictly convex, 100% front-back Z-mirrored water quads ordered SW -> NW -> NE -> SE (+Vector3.up)
            var quads = new List<Vector2[]>
            {
                // West Moat (5 symmetric quads: SouthWing -> SWChamfer -> Center -> NWChamfer -> NorthWing)
                new[] { new Vector2(-15.50f, -19.50f), new Vector2(-17.50f, -13.50f), new Vector2(-12.50f, -13.50f), new Vector2(-12.50f, -19.50f) },
                new[] { new Vector2(-17.50f, -13.50f), new Vector2(-18.20f,  -7.50f), new Vector2(-12.50f,  -7.50f), new Vector2(-10.20f, -13.50f) },
                new[] { new Vector2(-18.20f,  -7.50f), new Vector2(-18.20f,   7.50f), new Vector2(-12.50f,   7.50f), new Vector2(-12.50f,  -7.50f) },
                new[] { new Vector2(-18.20f,   7.50f), new Vector2(-17.50f,  13.50f), new Vector2(-10.20f,  13.50f), new Vector2(-12.50f,   7.50f) },
                new[] { new Vector2(-17.50f,  13.50f), new Vector2(-15.50f,  19.50f), new Vector2(-12.50f,  19.50f), new Vector2(-12.50f,  13.50f) },
                // East Moat (5 symmetric quads)
                new[] { new Vector2( 12.50f, -19.50f), new Vector2( 12.50f, -13.50f), new Vector2( 17.50f, -13.50f), new Vector2( 15.50f, -19.50f) },
                new[] { new Vector2( 10.20f, -13.50f), new Vector2( 12.50f,  -7.50f), new Vector2( 18.20f,  -7.50f), new Vector2( 17.50f, -13.50f) },
                new[] { new Vector2( 12.50f,  -7.50f), new Vector2( 12.50f,   7.50f), new Vector2( 18.20f,   7.50f), new Vector2( 18.20f,  -7.50f) },
                new[] { new Vector2( 12.50f,   7.50f), new Vector2( 10.20f,  13.50f), new Vector2( 17.50f,  13.50f), new Vector2( 18.20f,   7.50f) },
                new[] { new Vector2( 12.50f,  13.50f), new Vector2( 12.50f,  19.50f), new Vector2( 15.50f,  19.50f), new Vector2( 17.50f,  13.50f) },
                // North & South Mirrored Rear Pool Basins
                new[] { new Vector2(-12.50f,  21.40f), new Vector2(-12.50f,  30.00f), new Vector2( 12.50f,  30.00f), new Vector2( 12.50f,  21.40f) },
                new[] { new Vector2(-12.50f, -30.00f), new Vector2(-12.50f, -21.40f), new Vector2( 12.50f, -21.40f), new Vector2( 12.50f, -30.00f) },
            };

            Mesh waterMesh = CreateAndSaveQuadsMesh($"{MeshDir}/Mesh_CG_WaterSurfaces.asset", quads, y: WaterSurfaceY, uvScale: 0.12f);
            GameObject waterObj = new GameObject("ExteriorWater_TurquoiseSurface");
            waterObj.layer = 4; // Water layer (collider-free!)
            waterObj.transform.SetParent(parent, false);
            waterObj.AddComponent<MeshFilter>().sharedMesh = waterMesh;
            var waterMr = waterObj.AddComponent<MeshRenderer>();
            waterMr.sharedMaterial = matWater;
            waterMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Mesh bedMesh = CreateAndSaveQuadsMesh($"{MeshDir}/Mesh_CG_WaterCanalBeds.asset", quads, y: CanalBedTopY, uvScale: 0.25f);
            GameObject bedObj = new GameObject("ExteriorWater_CanalBeds");
            bedObj.layer = 2; // Ignore Raycast
            bedObj.transform.SetParent(parent, false);
            bedObj.AddComponent<MeshFilter>().sharedMesh = bedMesh;
            bedObj.AddComponent<MeshRenderer>().sharedMaterial = matBed;

            // 20 symmetric outer retaining canal curb walls (visual only, withCollider=false)
            Transform grpCurbs = CreateGroup("OuterCanalCurbs", parent);
            float curbH = OuterCurbTopY - CanalBedBottomY;
            float curbMidY = (OuterCurbTopY + CanalBedBottomY) * 0.5f;

            foreach (float s in new[] { -1f, 1f })
            {
                string side = s < 0 ? "West" : "East";
                CreateCurbSegment($"{side}Moat_Curb_Outer", grpCurbs, new Vector3(s * 18.20f, 0f, -7.50f), new Vector3(s * 18.20f, 0f, 7.50f), 0.90f, curbMidY, curbH, matCurb);
                // North half
                CreateCurbSegment($"{side}Moat_Curb_NW", grpCurbs, new Vector3(s * 18.20f, 0f, 7.50f), new Vector3(s * 17.50f, 0f, 13.50f), 0.90f, curbMidY, curbH, matCurb);
                CreateCurbSegment($"{side}Moat_Curb_NorthAngle", grpCurbs, new Vector3(s * 17.50f, 0f, 13.50f), new Vector3(s * 15.50f, 0f, 19.50f), 0.90f, curbMidY, curbH, matCurb);
                CreateCurbSegment($"{side}Moat_Curb_NorthCap", grpCurbs, new Vector3(s * 15.50f, 0f, 19.50f), new Vector3(s * 12.50f, 0f, 19.50f), 0.90f, curbMidY, curbH, matCurb);
                // South half (exact Z-mirror)
                CreateCurbSegment($"{side}Moat_Curb_SW", grpCurbs, new Vector3(s * 18.20f, 0f, -7.50f), new Vector3(s * 17.50f, 0f, -13.50f), 0.90f, curbMidY, curbH, matCurb);
                CreateCurbSegment($"{side}Moat_Curb_SouthAngle", grpCurbs, new Vector3(s * 17.50f, 0f, -13.50f), new Vector3(s * 15.50f, 0f, -19.50f), 0.90f, curbMidY, curbH, matCurb);
                CreateCurbSegment($"{side}Moat_Curb_SouthCap", grpCurbs, new Vector3(s * 15.50f, 0f, -19.50f), new Vector3(s * 12.50f, 0f, -19.50f), 0.90f, curbMidY, curbH, matCurb);
            }
            // North & South rear pool curbs
            CreateCurbSegment("NorthPool_Curb_West", grpCurbs, new Vector3(-12.50f, 0f, 21.40f), new Vector3(-12.50f, 0f, 30.00f), 1.00f, curbMidY, curbH + 0.10f, matCurb);
            CreateCurbSegment("NorthPool_Curb_East", grpCurbs, new Vector3(12.50f, 0f, 21.40f), new Vector3(12.50f, 0f, 30.00f), 1.00f, curbMidY, curbH + 0.10f, matCurb);
            CreateCurbSegment("NorthPool_Curb_Back", grpCurbs, new Vector3(-12.50f, 0f, 30.00f), new Vector3(12.50f, 0f, 30.00f), 1.00f, curbMidY, curbH + 0.10f, matCurb);
            CreateCurbSegment("SouthPool_Curb_West", grpCurbs, new Vector3(-12.50f, 0f, -21.40f), new Vector3(-12.50f, 0f, -30.00f), 1.00f, curbMidY, curbH + 0.10f, matCurb);
            CreateCurbSegment("SouthPool_Curb_East", grpCurbs, new Vector3(12.50f, 0f, -21.40f), new Vector3(12.50f, 0f, -30.00f), 1.00f, curbMidY, curbH + 0.10f, matCurb);
            CreateCurbSegment("SouthPool_Curb_Back", grpCurbs, new Vector3(-12.50f, 0f, -30.00f), new Vector3(12.50f, 0f, -30.00f), 1.00f, curbMidY, curbH + 0.10f, matCurb);

            sb.AppendLine($"Built ExteriorWaterSystem: 12 symmetric moat/pool quads (WaterY={WaterSurfaceY:F2}, BedY={CanalBedTopY:F2}, 20 outer curbs, ZERO colliders).");
        }

        static void CreateCurbSegment(string name, Transform parent, Vector3 p0, Vector3 p1, float thickness, float midY, float height, Material mat)
        {
            Vector3 delta = p1 - p0;
            float len = delta.magnitude;
            Vector3 mid = (p0 + p1) * 0.5f;
            mid.y = midY;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            CreateBox(name, parent, mid, new Vector3(thickness, height, len + 0.40f), rot, mat, withCollider: false, layer: 2);
        }

        // =========================================================================
        // STAIRCASE ASSEMBLY (REFINED 12-STEP ALIGNMENT + PROVEN COLLISION RAMP)
        // =========================================================================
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
            float parapetHeight,
            float extendTopParapet,
            StringBuilder sb)
        {
            GameObject stairRoot = new GameObject(name);
            stairRoot.transform.SetParent(parent, false);
            Quaternion yawRot = Quaternion.Euler(0f, climbYawDegrees, 0f);
            Vector3 climbDir = yawRot * Vector3.forward;
            Vector3 bottomMidpoint = new Vector3(topMidpoint.x, 0f, topMidpoint.z) - climbDir * run;
            stairRoot.transform.position = bottomMidpoint;
            stairRoot.transform.rotation = yawRot;

            // 1. Proven smooth hidden collision ramp (IDENTICAL math to Phase 1: top surface passes through (0,0,0) and (0,rise,run))
            float rampLength = Mathf.Sqrt(run * run + rise * rise);
            float pitchRad = Mathf.Atan2(rise, run);
            float pitchDeg = pitchRad * Mathf.Rad2Deg;

            GameObject rampCol = new GameObject($"{name}_CollisionRamp");
            rampCol.transform.SetParent(stairRoot.transform, false);
            float centerY = (rise * 0.5f) - (RampThickness * 0.5f) * Mathf.Cos(pitchRad);
            float centerZ = (run * 0.5f) + (RampThickness * 0.5f) * Mathf.Sin(pitchRad);
            rampCol.transform.localPosition = new Vector3(0f, centerY, centerZ);
            rampCol.transform.localRotation = Quaternion.Euler(-pitchDeg, 0f, 0f);
            var bc = rampCol.AddComponent<BoxCollider>();
            bc.size = new Vector3(clearWidth, RampThickness, rampLength);
            bc.isTrigger = false;

            // 2. Refined 12 visual structural sandstone steps centered on ramp slope (max visual-to-ramp delta <= 0.0625m!)
            Transform stepsGroup = CreateGroup($"{name}_VisualSteps", stairRoot.transform);
            float stepRise = rise / VisualStepCount;
            float stepDepth = run / VisualStepCount;
            for (int i = 0; i < VisualStepCount; i++)
            {
                float stepTopY = (i + 0.5f) * stepRise;
                float depth = (i < VisualStepCount - 1) ? (stepDepth + 0.01f) : stepDepth;
                float localZ = (i < VisualStepCount - 1) ? ((i + 0.5f) * stepDepth + 0.005f) : ((i + 0.5f) * stepDepth);
                CreateBox($"Step_{i + 1:00}", stepsGroup,
                    new Vector3(0f, stepTopY * 0.5f, localZ),
                    new Vector3(clearWidth, stepTopY, depth),
                    Quaternion.identity, matStair, withCollider: false, useLocal: true);
            }

            // 3. Side parapets cleanly outside walkable width, flush with terrace at top
            float parapetW = 0.50f;
            float parapetX = (clearWidth * 0.5f) + (parapetW * 0.5f);
            float parapetLen = run + extendTopParapet;
            float parapetCenterZ = parapetLen * 0.5f;
            CreateBox($"{name}_Parapet_Left", stairRoot.transform,
                new Vector3(-parapetX, parapetHeight * 0.5f, parapetCenterZ),
                new Vector3(parapetW, parapetHeight, parapetLen),
                Quaternion.identity, matWall, withCollider: true, useLocal: true);
            CreateBox($"{name}_Parapet_Right", stairRoot.transform,
                new Vector3(parapetX, parapetHeight * 0.5f, parapetCenterZ),
                new Vector3(parapetW, parapetHeight, parapetLen),
                Quaternion.identity, matWall, withCollider: true, useLocal: true);

            // 4. Optional flush landing wedge behind angled staircase top
            if (addFlushTopLanding)
            {
                float landingDepth = 3.00f;
                CreateBox($"{name}_FlushTopLanding", stairRoot.transform,
                    new Vector3(0f, rise * 0.5f, run + landingDepth * 0.5f),
                    new Vector3(clearWidth + parapetW * 2f, rise, landingDepth),
                    Quaternion.identity, matLanding, withCollider: true, useLocal: true);
            }

            Vector3 rampTopWorld = rampCol.transform.TransformPoint(new Vector3(0f, RampThickness * 0.5f, rampLength * 0.5f));
            Vector3 rampBotWorld = rampCol.transform.TransformPoint(new Vector3(0f, RampThickness * 0.5f, -rampLength * 0.5f));
            sb.AppendLine($"Built {name}: steps={VisualStepCount}, width={clearWidth:F2}m, slope={pitchDeg:F1}deg | bot={rampBotWorld:F3} -> top={rampTopWorld:F3}");
            if (Mathf.Abs(rampBotWorld.y) > 0.005f || Mathf.Abs(rampTopWorld.y - rise) > 0.005f)
                throw new InvalidOperationException($"SAFETY_STOP: {name} seam precision failed.");
        }

        static void VerifyStairRouteClear(Transform stairRoot, Transform arenaRoot, StringBuilder sb)
        {
            if (stairRoot == null) throw new InvalidOperationException("SAFETY_STOP: Missing stair root.");
            var ramp = stairRoot.Find($"{stairRoot.name}_CollisionRamp");
            var bc = ramp.GetComponent<BoxCollider>();
            Vector3 probeCenter = ramp.TransformPoint(new Vector3(0f, (RampThickness * 0.5f) + 1.00f, 0f));
            Vector3 halfExtents = new Vector3((bc.size.x * 0.5f) - 0.08f, 0.75f, (bc.size.z * 0.5f) - 0.08f);
            Collider[] blockers = Physics.OverlapBox(probeCenter, halfExtents, ramp.rotation, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => c.transform.IsChildOf(arenaRoot) && c != bc)
                .ToArray();
            sb.AppendLine($"  StairClearance {stairRoot.name}: blockers={blockers.Length} [{string.Join(", ", blockers.Select(b => b.name))}]");
            if (blockers.Length > 0)
                throw new InvalidOperationException($"SAFETY_STOP: Stair {stairRoot.name} blocked by: {string.Join(", ", blockers.Select(b => b.name))}");
        }

        // =========================================================================
        // STRUCTURAL HELPERS & PROCEDURAL MESHES (SAVED AS ASSETS!)
        // =========================================================================
        static void BuildPerimeterWall(string name, Transform parent, Vector3 p0, Vector3 p1, float thickness, float visualHeight, float colliderHeight, Material matWall, bool showVisual = true)
        {
            Vector3 delta = p1 - p0;
            float len = delta.magnitude;
            Vector3 mid = (p0 + p1) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

            GameObject wallGroup = new GameObject(name);
            wallGroup.transform.SetParent(parent, false);
            wallGroup.transform.position = mid;
            wallGroup.transform.rotation = rot;

            if (showVisual)
            {
                CreateBox($"{name}_Visual", wallGroup.transform,
                    new Vector3(0f, visualHeight * 0.5f, 0f),
                    new Vector3(thickness, visualHeight, len + 0.30f),
                    Quaternion.identity, matWall, withCollider: false, useLocal: true);
            }

            GameObject colObj = new GameObject($"{name}_Collider");
            colObj.transform.SetParent(wallGroup.transform, false);
            colObj.transform.localPosition = new Vector3(0f, colliderHeight * 0.5f, 0f);
            var bc = colObj.AddComponent<BoxCollider>();
            bc.size = new Vector3(thickness, colliderHeight, len + 0.30f);
            bc.isTrigger = false;
        }

        static void CreateSplitWall(string name, Transform parent, Vector3 visPos, Vector3 visSize, Vector3 colPos, Vector3 colSize, Quaternion rot, Material mat, bool showVisual = true)
        {
            GameObject grp = new GameObject(name);
            grp.transform.SetParent(parent, false);
            if (showVisual)
            {
                CreateBox($"{name}_Visual", grp.transform, visPos, visSize, rot, mat, withCollider: false);
            }
            GameObject colObj = new GameObject($"{name}_Collider");
            colObj.transform.SetParent(grp.transform, false);
            colObj.transform.position = colPos;
            colObj.transform.rotation = rot;
            var bc = colObj.AddComponent<BoxCollider>();
            bc.size = colSize;
            bc.isTrigger = false;
        }

        static GameObject CreateWorldUVBox(string name, Transform parent, Vector3 pos, Vector3 size, Quaternion rot, Material mat, bool withCollider, float uvScale, string meshPath)
        {
            Mesh mesh = CreateAndSaveWorldUVBoxMesh(meshPath, size, uvScale);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (withCollider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
                bc.isTrigger = false;
            }
            return go;
        }

        static GameObject CreateCylinderPlinth(string name, Transform parent, float diameter, float bottomY, float topY, Material mat, int segments, string meshAssetPath)
        {
            float r = diameter * 0.5f;
            float h = topY - bottomY;
            Mesh m = new Mesh { name = Path.GetFileNameWithoutExtension(meshAssetPath) };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Top disk (Y = h)
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, h, 0f));
            norms.Add(Vector3.up);
            uvs.Add(Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * r;
                float z = Mathf.Sin(a) * r;
                verts.Add(new Vector3(x, h, z));
                norms.Add(Vector3.up);
                uvs.Add(new Vector2(x * 0.30f, z * 0.30f));
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                // Clockwise viewed from +Y -> outward +Y normal
                tris.Add(topCenter);
                tris.Add(topCenter + 1 + next);
                tris.Add(topCenter + 1 + i);
            }

            // Side rim
            int sideStart = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float a = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(a);
                float sz = Mathf.Sin(a);
                Vector3 n = new Vector3(cx, 0f, sz);
                verts.Add(new Vector3(cx * r, 0f, sz * r));
                norms.Add(n);
                uvs.Add(new Vector2(u * diameter * 0.8f, 0f));
                verts.Add(new Vector3(cx * r, h, sz * r));
                norms.Add(n);
                uvs.Add(new Vector2(u * diameter * 0.8f, h * 0.5f));
            }
            for (int i = 0; i < segments; i++)
            {
                int i0 = sideStart + i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                tris.Add(i0); tris.Add(i1); tris.Add(i3);
                tris.Add(i0); tris.Add(i3); tris.Add(i2);
            }

            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            m = SaveMeshAsset(m, meshAssetPath);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, bottomY, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = m;
            mc.convex = false;
            return go;
        }

        static Mesh CreateAndSaveOctagonMesh(string assetPath, float uvScale)
        {
            Vector3[] verts =
            {
                new Vector3(  0.00f, 0f,   0.00f),
                new Vector3(-10.20f, 0f,  13.50f),
                new Vector3( 10.20f, 0f,  13.50f),
                new Vector3( 12.50f, 0f,   7.50f),
                new Vector3( 12.50f, 0f,  -7.50f),
                new Vector3( 10.20f, 0f, -13.50f),
                new Vector3(-10.20f, 0f, -13.50f),
                new Vector3(-12.50f, 0f,  -7.50f),
                new Vector3(-12.50f, 0f,   7.50f),
            };
            int[] tris = { 0,1,2, 0,2,3, 0,3,4, 0,4,5, 0,5,6, 0,6,7, 0,7,8, 0,8,1 };
            Vector3[] norms = Enumerable.Repeat(Vector3.up, verts.Length).ToArray();
            Vector4[] tangents = Enumerable.Repeat(new Vector4(1f, 0f, 0f, -1f), verts.Length).ToArray();
            Vector2[] uvs = verts.Select(v => new Vector2(v.x * uvScale, v.z * uvScale)).ToArray();

            Mesh m = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
            m.vertices = verts;
            m.triangles = tris;
            m.normals = norms;
            m.tangents = tangents;
            m.uv = uvs;
            m.RecalculateBounds();
            return SaveMeshAsset(m, assetPath);
        }

        static Mesh CreateAndSaveQuadsMesh(string assetPath, List<Vector2[]> quads, float y, float uvScale)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            foreach (var q in quads)
            {
                int baseIdx = verts.Count;
                for (int i = 0; i < 4; i++)
                {
                    verts.Add(new Vector3(q[i].x, y, q[i].y));
                    norms.Add(Vector3.up);
                    tangents.Add(new Vector4(1f, 0f, 0f, -1f));
                    uvs.Add(new Vector2(q[i].x * uvScale, q[i].y * uvScale));
                }
                tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
                tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
            }

            Mesh m = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTangents(tangents);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return SaveMeshAsset(m, assetPath);
        }

        static Mesh CreateAndSaveWorldUVBoxMesh(string assetPath, Vector3 size, float uvScale)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n, float w, float h)
            {
                int b = verts.Count;
                verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
                for (int i = 0; i < 4; i++) norms.Add(n);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, h * uvScale));
                uvs.Add(new Vector2(w * uvScale, h * uvScale));
                uvs.Add(new Vector2(w * uvScale, 0f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }

            // +Y Top
            AddFace(new Vector3(-hx, hy, -hz), new Vector3(-hx, hy, hz), new Vector3(hx, hy, hz), new Vector3(hx, hy, -hz), Vector3.up, size.x, size.z);
            // -Y Bottom
            AddFace(new Vector3(-hx, -hy, hz), new Vector3(-hx, -hy, -hz), new Vector3(hx, -hy, -hz), new Vector3(hx, -hy, hz), Vector3.down, size.x, size.z);
            // +Z North
            AddFace(new Vector3(hx, -hy, hz), new Vector3(hx, hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, -hy, hz), Vector3.forward, size.x, size.y);
            // -Z South
            AddFace(new Vector3(-hx, -hy, -hz), new Vector3(-hx, hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, -hy, -hz), Vector3.back, size.x, size.y);
            // +X East
            AddFace(new Vector3(hx, -hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, hy, hz), new Vector3(hx, -hy, hz), Vector3.right, size.z, size.y);
            // -X West
            AddFace(new Vector3(-hx, -hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, hy, -hz), new Vector3(-hx, -hy, -hz), Vector3.left, size.z, size.y);

            Mesh m = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return SaveMeshAsset(m, assetPath);
        }

        static Mesh SaveMeshAsset(Mesh mesh, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        // =========================================================================
        // PROCEDURAL SEAMLESS WARM FANTASY SANDSTONE FLAGSTONE TEXTURES (1024x1024)
        // =========================================================================
        static void GenerateSeamlessSandstoneTextures(string albedoAssetPath, string normalAssetPath)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string albedoFull = Path.Combine(projectRoot, albedoAssetPath.Replace('/', Path.DirectorySeparatorChar));
            string normalFull = Path.Combine(projectRoot, normalAssetPath.Replace('/', Path.DirectorySeparatorChar));

            const int N = 1024;
            const int rows = 4;
            const int cols = 4;
            float[] height = new float[N * N];
            Color32[] albedo = new Color32[N * N];

            // Deterministic warm golden-ochre sandstone tile variations
            float[] tileHueShift = { 0.00f, 0.04f, -0.03f, 0.02f, -0.04f, 0.03f, 0.01f, -0.02f, 0.03f, -0.03f, 0.02f, -0.01f, -0.02f, 0.04f, -0.03f, 0.01f };
            float[] rowOffset = { 0.0f, 0.5f, 0.25f, 0.75f };

            float Hash2(int ix, int iy)
            {
                int n = ix * 374761393 + iy * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
            }

            float SeamlessNoise(float u, float v, int freq)
            {
                float fx = u * freq;
                float fy = v * freq;
                int x0 = ((int)Mathf.Floor(fx) % freq + freq) % freq;
                int y0 = ((int)Mathf.Floor(fy) % freq + freq) % freq;
                int x1 = (x0 + 1) % freq;
                int y1 = (y0 + 1) % freq;
                float tx = fx - Mathf.Floor(fx); tx = tx * tx * (3f - 2f * tx);
                float ty = fy - Mathf.Floor(fy); ty = ty * ty * (3f - 2f * ty);
                float a = Mathf.Lerp(Hash2(x0, y0), Hash2(x1, y0), tx);
                float b = Mathf.Lerp(Hash2(x0, y1), Hash2(x1, y1), tx);
                return Mathf.Lerp(a, b, ty);
            }

            for (int y = 0; y < N; y++)
            {
                float v = y / (float)N;
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N;

                    // Subtle organic joint warp
                    float warpX = (SeamlessNoise(u, v, 8) - 0.5f) * 0.012f;
                    float warpY = (SeamlessNoise(u + 0.37f, v + 0.71f, 8) - 0.5f) * 0.012f;

                    float gv = (v + warpY + 1f) % 1f * rows;
                    int rIdx = Mathf.FloorToInt(gv) % rows;
                    float lv = gv - Mathf.Floor(gv);

                    float gu = ((u + warpX + rowOffset[rIdx] / cols) % 1f + 1f) % 1f * cols;
                    int cIdx = Mathf.FloorToInt(gu) % cols;
                    float lu = gu - Mathf.Floor(gu);

                    // Distance to nearest tile border (0 at mortar center, 0.5 at tile center)
                    float edgeDist = Mathf.Min(Mathf.Min(lu, 1f - lu), Mathf.Min(lv, 1f - lv));

                    // Soft bevel & mortar groove
                    float mortarW = 0.032f;
                    float bevelW = 0.095f;
                    float bevel = Mathf.SmoothStep(mortarW, bevelW, edgeDist);

                    // Multi-octave painterly sandstone grain
                    float grain = SeamlessNoise(u, v, 16) * 0.50f + SeamlessNoise(u, v, 32) * 0.30f + SeamlessNoise(u, v, 64) * 0.20f;
                    float hVal = bevel * (0.82f + 0.18f * grain);
                    height[y * N + x] = hVal;

                    // Warm sunlit fantasy sandstone palette (matching perspective reference)
                    int tid = (rIdx * cols + cIdx) % tileHueShift.Length;
                    float shift = tileHueShift[tid];
                    Color stoneBase = new Color(
                        Mathf.Clamp01(0.90f + shift + (grain - 0.5f) * 0.08f),
                        Mathf.Clamp01(0.79f + shift * 0.85f + (grain - 0.5f) * 0.07f),
                        Mathf.Clamp01(0.60f + shift * 0.60f + (grain - 0.5f) * 0.06f),
                        1f);
                    Color mortarCol = new Color(0.58f, 0.49f, 0.38f, 1f);
                    Color finalCol = Color.Lerp(mortarCol, stoneBase, Mathf.SmoothStep(mortarW * 0.7f, bevelW * 0.85f, edgeDist));

                    // Slight warm highlight on bevel crest
                    float crest = Mathf.Clamp01(1f - Mathf.Abs(edgeDist - bevelW) / 0.035f) * 0.045f;
                    finalCol.r = Mathf.Clamp01(finalCol.r + crest);
                    finalCol.g = Mathf.Clamp01(finalCol.g + crest * 0.9f);
                    finalCol.b = Mathf.Clamp01(finalCol.b + crest * 0.7f);

                    albedo[y * N + x] = finalCol;
                }
            }

            // Sobel tangent-space normal map from seamless height field
            Color32[] normalPixels = new Color32[N * N];
            float strength = 3.2f;
            for (int y = 0; y < N; y++)
            {
                int ym = (y - 1 + N) % N;
                int yp = (y + 1) % N;
                for (int x = 0; x < N; x++)
                {
                    int xm = (x - 1 + N) % N;
                    int xp = (x + 1) % N;
                    float tl = height[ym * N + xm], t = height[ym * N + x], tr = height[ym * N + xp];
                    float l = height[y * N + xm], r = height[y * N + xp];
                    float bl = height[yp * N + xm], b = height[yp * N + x], br = height[yp * N + xp];

                    float dX = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dY = (bl + 2f * b + br) - (tl + 2f * t + tr);
                    Vector3 n = new Vector3(-dX * strength, -dY * strength, 1f).normalized;
                    normalPixels[y * N + x] = new Color32(
                        (byte)Mathf.Clamp((n.x * 0.5f + 0.5f) * 255f, 0f, 255f),
                        (byte)Mathf.Clamp((n.y * 0.5f + 0.5f) * 255f, 0f, 255f),
                        (byte)Mathf.Clamp((n.z * 0.5f + 0.5f) * 255f, 0f, 255f),
                        255);
                }
            }

            WritePngAndImport(albedo, N, N, albedoFull, albedoAssetPath, TextureImporterType.Default, sRGB: true);
            WritePngAndImport(normalPixels, N, N, normalFull, normalAssetPath, TextureImporterType.NormalMap, sRGB: false);
        }

        static void WritePngAndImport(Color32[] pixels, int w, int h, string fullPath, string assetPath, TextureImporterType type, bool sRGB)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, !sRGB);
            try
            {
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                File.WriteAllBytes(fullPath, ImageConversion.EncodeToPNG(tex));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = type;
                ti.sRGBTexture = sRGB;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 1024;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.isReadable = false;
                ti.SaveAndReimport();
            }
        }

        // =========================================================================
        // MATERIAL FACTORIES
        // =========================================================================
        static Material EnsureTexturedStoneMaterial(string assetPath, Shader shader, Texture2D albedo, Texture2D normal, Color tint, float smoothness, float bumpScale, Vector2 tiling)
        {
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
            mat.SetFloat("_WorkflowMode", 1f);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Cull", 2f);
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetTexture("_BumpMap", normal);
            mat.SetTextureScale("_BumpMap", tiling);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTexture("_EmissionMap", null);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.renderQueue = -1;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureFlatStoneMaterial(string assetPath, Shader shader, Color color, float smoothness)
        {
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
            mat.SetFloat("_Surface", 0f);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material EnsureTurquoiseWaterMaterial(string assetPath, Shader fallbackUrpLit, StringBuilder sb)
        {
            // Clean, smooth translucent turquoise water using Universal Render Pipeline/Lit Transparent + gentle WaterNormal01 ripples
            // (Avoids Water_Final.shadergraph's heavy polka-dot surface foam noise while staying 100% URP 17.3 PC & Mobile compatible!)
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(fallbackUrpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = fallbackUrpLit;
            }

            var n1 = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("9802f250d9820114bbd87670cbae7482"));
            mat.SetFloat("_WorkflowMode", 1f);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 2f);
            mat.SetColor("_BaseColor", new Color(0.14f, 0.72f, 0.84f, 0.74f));
            mat.SetFloat("_Metallic", 0.05f);
            mat.SetFloat("_Smoothness", 0.90f);
            if (n1 != null)
            {
                mat.SetTexture("_BumpMap", n1);
                mat.SetTextureScale("_BumpMap", new Vector2(3.5f, 3.5f));
                mat.SetFloat("_BumpScale", 0.22f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            sb.AppendLine($"Water material '{assetPath}' configured with URP/Lit Transparent turquoise + WaterNormal01 (n1={(n1 != null)}).");
            return mat;
        }

        static void SetColorIfPresent(Material m, string prop, Color c) { if (m.HasProperty(prop)) m.SetColor(prop, c); }
        static void SetFloatIfPresent(Material m, string prop, float v) { if (m.HasProperty(prop)) m.SetFloat(prop, v); }
        static void SetTexIfPresent(Material m, string prop, Texture t) { if (m.HasProperty(prop)) m.SetTexture(prop, t); }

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

        static void EnsureDirectory(string assetRelDir)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            Directory.CreateDirectory(Path.Combine(projectRoot, assetRelDir.Replace('/', Path.DirectorySeparatorChar)));
        }
    }
}
