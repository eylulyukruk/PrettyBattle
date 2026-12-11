using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

public static class Step62B0InteriorBuilder
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
    private const string MatDir = "Assets/Art/Environment/CrystalGarden/Materials";
    private const string TexDir = "Assets/Art/Environment/CrystalGarden/Textures";

    public static string BuildAllPriorities()
    {
        var root = GameObject.Find("CrystalGardenArena");
        if (root == null) throw new Exception("CrystalGardenArena not found!");
        var g2b = root.transform.Find("07_Batch2B_PlayableArchitecture");
        if (g2b == null) throw new Exception("07_Batch2B_PlayableArchitecture not found!");

        // 1. Bake clean seamless top-down diffuse texture from StoneFloor (17) prefab & upgrade continuous floor/terrace materials
        BakeStoneFloorSeamlessTextureAndUpgradeMaterials();

        // 2. Idempotent container under 07_Batch2B_PlayableArchitecture
        DestroyChildIfExists(g2b, "10_Step62B0_InteriorArchitecture");
        var container = new GameObject("10_Step62B0_InteriorArchitecture").transform;
        container.SetParent(g2b, false);

        var p1 = MakeGroup(container, "01_UnderBalconyFacades");
        var p2 = MakeGroup(container, "02_InteriorStoneFloors");
        var p3 = MakeGroup(container, "03_CeremonialMainPath");
        var p4 = MakeGroup(container, "04_StairsAndCheekWalls");

        // ============================================================
        // PRIORITY 1: UNDER-SPAWN TERRACE FACADES & BALCONY SIDE WALLS
        // ============================================================
        // 4 modular CoverWallIvy (#24) panels across X=[-4.20..+4.20], Y=[0.00..1.50], flush at Z=+-12.00 (front face |Z|=11.90m >= 11.75m!)
        // Cohesive sandstone+ivy masonry across the entire 8.4m under-terrace facade, 0 colliders, ShadowCastingMode.Off!
        Place(p1, "BalconyFacade_North_FlankW",  "CoverWallIvy", new Vector3(-3.090f, -0.015f, 12.110f), new Vector3(0, 180, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);
        Place(p1, "BalconyFacade_North_CenterW", "CoverWallIvy", new Vector3(-1.035f, -0.015f, 12.110f), new Vector3(0, 180, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);
        Place(p1, "BalconyFacade_North_CenterE", "CoverWallIvy", new Vector3( 1.035f, -0.015f, 12.110f), new Vector3(0, 180, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);
        Place(p1, "BalconyFacade_North_FlankE",  "CoverWallIvy", new Vector3( 3.090f, -0.015f, 12.110f), new Vector3(0, 180, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);

        Place(p1, "BalconyFacade_South_FlankW",  "CoverWallIvy", new Vector3(-3.090f, -0.015f, -12.110f), new Vector3(0, 0, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);
        Place(p1, "BalconyFacade_South_CenterW", "CoverWallIvy", new Vector3(-1.035f, -0.015f, -12.110f), new Vector3(0, 0, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);
        Place(p1, "BalconyFacade_South_CenterE", "CoverWallIvy", new Vector3( 1.035f, -0.015f, -12.110f), new Vector3(0, 0, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);
        Place(p1, "BalconyFacade_South_FlankE",  "CoverWallIvy", new Vector3( 3.090f, -0.015f, -12.110f), new Vector3(0, 0, 0), new Vector3(1.060f, 0.836f, 0.550f), ShadowCastingMode.Off);

        // Balcony Side Walls (X=+-3.95, Y=1.50..2.41, Z=+-12.25..+-13.50) dressed with StoneWall (#02), hiding flat beige visual boxes
        Place(p1, "BalconySideDress_North_W", "StoneWall", new Vector3(-3.950f, 1.500f,  12.880f), new Vector3(0,  90, 0), new Vector3(0.680f, 1.150f, 1.240f), ShadowCastingMode.Off);
        Place(p1, "BalconySideDress_North_E", "StoneWall", new Vector3( 3.950f, 1.500f,  12.880f), new Vector3(0, 270, 0), new Vector3(0.680f, 1.150f, 1.240f), ShadowCastingMode.Off);
        Place(p1, "BalconySideDress_South_W", "StoneWall", new Vector3(-3.950f, 1.500f, -12.880f), new Vector3(0,  90, 0), new Vector3(0.680f, 1.150f, 1.240f), ShadowCastingMode.Off);
        Place(p1, "BalconySideDress_South_E", "StoneWall", new Vector3( 3.950f, 1.500f, -12.880f), new Vector3(0, 270, 0), new Vector3(0.680f, 1.150f, 1.240f), ShadowCastingMode.Off);

        HideRendererOnly(root, "02_NorthTerrace/Balcony_SideWall_W/Balcony_SideWall_W_Visual");
        HideRendererOnly(root, "02_NorthTerrace/Balcony_SideWall_E/Balcony_SideWall_E_Visual");
        HideRendererOnly(root, "04_SouthTerrace_FrontStairs/Balcony_South_SideWall_W/Balcony_South_SideWall_W_Visual");
        HideRendererOnly(root, "04_SouthTerrace_FrontStairs/Balcony_South_SideWall_E/Balcony_South_SideWall_E_Visual");

        // ============================================================
        // PRIORITY 2: INTERIOR STONEFLOOR (#17) HERO SLABS (0 colliders, flush +1.3..3.3cm)
        // ============================================================
        // scaleY=0.25, posY=-0.052 (courtyard: p10=+0.010, median=+0.015, max=+0.033 <= 0.045m)
        // scaleY=0.25, posY=+1.448 (terrace:   p10=1.510,  median=1.515,  max=1.533 <= 1.540m)
        Place(p2, "HeroSlab_Courtyard_West",     "StoneFloor", new Vector3(-5.500f, -0.052f,   0.000f), new Vector3(0,  90, 0), new Vector3(2.300f, 0.250f, 1.750f), ShadowCastingMode.Off);
        Place(p2, "HeroSlab_Courtyard_East",     "StoneFloor", new Vector3( 5.500f, -0.052f,   0.000f), new Vector3(0, 270, 0), new Vector3(2.300f, 0.250f, 1.750f), ShadowCastingMode.Off);
        Place(p2, "HeroSlab_Terrace_NorthSpawn", "StoneFloor", new Vector3( 0.000f,  1.448f,  16.800f), new Vector3(0,   0, 0), new Vector3(3.100f, 0.250f, 2.300f), ShadowCastingMode.Off);
        Place(p2, "HeroSlab_Terrace_SouthSpawn", "StoneFloor", new Vector3( 0.000f,  1.448f, -16.800f), new Vector3(0, 180, 0), new Vector3(3.100f, 0.250f, 2.300f), ShadowCastingMode.Off);

        // ============================================================
        // PRIORITY 3: COURTYARD MAIN PATH (#18) CEREMONIAL N-S AVENUE (0 colliders, low 6.6cm curb)
        // ============================================================
        // scaleY=0.25, posY=-0.020 -> inner cobbles +0.012..+0.022m, side border curb +0.066m <= 0.085m!
        Place(p3, "MainPath_North_Inner", "CourtyardMainPath", new Vector3(0.000f, -0.020f,  5.680f), new Vector3(0,   0, 0), new Vector3(2.100f, 0.250f, 1.980f), ShadowCastingMode.Off);
        Place(p3, "MainPath_North_Outer", "CourtyardMainPath", new Vector3(0.000f, -0.020f,  9.620f), new Vector3(0,   0, 0), new Vector3(2.100f, 0.250f, 1.980f), ShadowCastingMode.Off);
        Place(p3, "MainPath_South_Inner", "CourtyardMainPath", new Vector3(0.000f, -0.020f, -5.680f), new Vector3(0, 180, 0), new Vector3(2.100f, 0.250f, 1.980f), ShadowCastingMode.Off);
        Place(p3, "MainPath_South_Outer", "CourtyardMainPath", new Vector3(0.000f, -0.020f, -9.620f), new Vector3(0, 180, 0), new Vector3(2.100f, 0.250f, 1.980f), ShadowCastingMode.Off);

        // ============================================================
        // PRIORITY 4: 4 STAIRCASES (3-TIER STONESTAIRS #03), 8 SLOPED RAILINGS (#39), SEALS, SHOULDERS & CORNER PIERS
        // ============================================================
        var stairSpecs = new (string path, string tag)[]
        {
            ("03_BackStairs/BackStair_NW", "NW"),
            ("03_BackStairs/BackStair_NE", "NE"),
            ("04_SouthTerrace_FrontStairs/FrontStair_SW", "SW"),
            ("04_SouthTerrace_FrontStairs/FrontStair_SE", "SE")
        };

        foreach (var (sPath, tag) in stairSpecs)
        {
            var stairNode = root.transform.Find(sPath);
            if (stairNode == null) throw new Exception($"Missing stair node {sPath}");

            // Hide 12 flat beige Step_01..12 MRs (noCol), keeping CollisionRamp intact!
            var stepsNode = stairNode.Find(stairNode.name + "_VisualSteps");
            if (stepsNode != null)
            {
                foreach (var mr in stepsNode.GetComponentsInChildren<MeshRenderer>(true)) mr.enabled = false;
            }
            // Hide ONLY MeshRenderer on Parapet_Left & Parapet_Right (KEEP BoxCollider enabled = true!)
            HideRendererOnly(stairNode.gameObject, stairNode.name + "_Parapet_Left");
            HideRendererOnly(stairNode.gameObject, stairNode.name + "_Parapet_Right");

            // 3-Tier stacked StoneStairs (#03) matching exact 23.2-degree CollisionRamp (localRotY=180 -> climbs +Z_stair)
            // Placed in world space derived from stairNode transform so hierarchy stays clean under p4!
            PlaceInFrame(p4, $"StairSteps_{tag}_Lower", "StoneStairs", stairNode,
                new Vector3(0f, 0.000f, 0.976f), new Vector3(0, 180, 0), new Vector3(2.260f, 0.574f, 1.020f), ShadowCastingMode.On);
            PlaceInFrame(p4, $"StairSteps_{tag}_Mid", "StoneStairs", stairNode,
                new Vector3(0f, 0.500f, 2.146f), new Vector3(0, 180, 0), new Vector3(2.260f, 0.574f, 1.020f), ShadowCastingMode.On);
            PlaceInFrame(p4, $"StairSteps_{tag}_Upper", "StoneStairs", stairNode,
                new Vector3(0f, 1.000f, 2.962f), new Vector3(0, 180, 0), new Vector3(2.260f, 0.574f, 0.650f), ShadowCastingMode.On);

            // 2x StairRailingSloped (#39) per stair: localPos=(+-2.05, 0, 1.80), localRotY=+90 (-X high UP, +X low DOWN),
            // thicknessScale=0.80 -> 0.493m <= 0.500m (ZERO intrusion into 3.60m clear stair corridor!)
            PlaceInFrame(p4, $"StairRail_{tag}_Left", "StairRailingSloped", stairNode,
                new Vector3(-2.050f, 0.000f, 1.800f), new Vector3(0, 90, 0), new Vector3(1.850f, 2.120f, 0.800f), ShadowCastingMode.On);
            PlaceInFrame(p4, $"StairRail_{tag}_Right", "StairRailingSloped", stairNode,
                new Vector3( 2.050f, 0.000f, 1.800f), new Vector3(0, 90, 0), new Vector3(1.850f, 2.120f, 0.800f), ShadowCastingMode.On);
        }

        // 4x InnerSeal dressed with StoneWall (#02, collider OFF, ShadowCastingMode.Off)
        Place(p4, "InnerSealDress_NW", "StoneWall", new Vector3(-4.625f, 0.000f,  13.175f), new Vector3(0,  47.2f, 0), new Vector3(1.160f, 2.750f, 1.320f), ShadowCastingMode.Off);
        Place(p4, "InnerSealDress_NE", "StoneWall", new Vector3( 4.625f, 0.000f,  13.175f), new Vector3(0, 312.8f, 0), new Vector3(1.160f, 2.750f, 1.320f), ShadowCastingMode.Off);
        Place(p4, "InnerSealDress_SW", "StoneWall", new Vector3(-4.625f, 0.000f, -13.175f), new Vector3(0, 132.8f, 0), new Vector3(1.160f, 2.750f, 1.320f), ShadowCastingMode.Off);
        Place(p4, "InnerSealDress_SE", "StoneWall", new Vector3( 4.625f, 0.000f, -13.175f), new Vector3(0, 227.2f, 0), new Vector3(1.160f, 2.750f, 1.320f), ShadowCastingMode.Off);

        HideRendererOnly(root, "03_BackStairs/BackStair_NW_InnerSeal/BackStair_NW_InnerSeal_Visual");
        HideRendererOnly(root, "03_BackStairs/BackStair_NE_InnerSeal/BackStair_NE_InnerSeal_Visual");
        HideRendererOnly(root, "04_SouthTerrace_FrontStairs/FrontStair_SW_InnerSeal/FrontStair_SW_InnerSeal_Visual");
        HideRendererOnly(root, "04_SouthTerrace_FrontStairs/FrontStair_SE_InnerSeal/FrontStair_SE_InnerSeal_Visual");

        // 4x OuterShoulder dressed with TempleWall (#19, widened scaleX=1.20 to close outer chamfer vertical seam completely!)
        Place(p4, "OuterShoulderDress_NW", "TempleWall", new Vector3(-9.920f, 0.000f,  12.880f), new Vector3(0,  58.4f, 0), new Vector3(1.220f, 1.340f, 1.150f), ShadowCastingMode.Off);
        Place(p4, "OuterShoulderDress_NE", "TempleWall", new Vector3( 9.920f, 0.000f,  12.880f), new Vector3(0, 301.6f, 0), new Vector3(1.220f, 1.340f, 1.150f), ShadowCastingMode.Off);
        Place(p4, "OuterShoulderDress_SW", "TempleWall", new Vector3(-9.920f, 0.000f, -12.880f), new Vector3(0, 121.6f, 0), new Vector3(1.220f, 1.340f, 1.150f), ShadowCastingMode.Off);
        Place(p4, "OuterShoulderDress_SE", "TempleWall", new Vector3( 9.920f, 0.000f, -12.880f), new Vector3(0, 238.4f, 0), new Vector3(1.220f, 1.340f, 1.150f), ShadowCastingMode.Off);

        HideRendererOnly(root, "03_BackStairs/BackStair_NW_OuterShoulder/BackStair_NW_OuterShoulder_Visual");
        HideRendererOnly(root, "03_BackStairs/BackStair_NE_OuterShoulder/BackStair_NE_OuterShoulder_Visual");
        HideRendererOnly(root, "04_SouthTerrace_FrontStairs/FrontStair_SW_OuterShoulder/FrontStair_SW_OuterShoulder_Visual");
        HideRendererOnly(root, "04_SouthTerrace_FrontStairs/FrontStair_SE_OuterShoulder/FrontStair_SE_OuterShoulder_Visual");

        // 4x Balcony Corner Piers (StoneDecorBlock #16, tucked cleanly at Y=2.32m beneath balustrade corner post)
        Place(p4, "CornerPier_Balcony_NW", "StoneDecorBlock", new Vector3(-4.100f, 0.000f,  12.220f), new Vector3(0,   0, 0), new Vector3(0.740f, 1.160f, 0.740f), ShadowCastingMode.Off);
        Place(p4, "CornerPier_Balcony_NE", "StoneDecorBlock", new Vector3( 4.100f, 0.000f,  12.220f), new Vector3(0,  90, 0), new Vector3(0.740f, 1.160f, 0.740f), ShadowCastingMode.Off);
        Place(p4, "CornerPier_Balcony_SW", "StoneDecorBlock", new Vector3(-4.100f, 0.000f, -12.220f), new Vector3(0, 270, 0), new Vector3(0.740f, 1.160f, 0.740f), ShadowCastingMode.Off);
        Place(p4, "CornerPier_Balcony_SE", "StoneDecorBlock", new Vector3( 4.100f, 0.000f, -12.220f), new Vector3(0, 180, 0), new Vector3(0.740f, 1.160f, 0.740f), ShadowCastingMode.Off);

        long p1t = CountTris(p1), p2t = CountTris(p2), p3t = CountTris(p3), p4t = CountTris(p4);
        int activeCols = container.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        return $"BUILD_62B0_OK p1={p1t} p2={p2t} p3={p3t} p4={p4t} totalAdded={p1t + p2t + p3t + p4t} activeCols={activeCols}";
    }

    private static void BakeStoneFloorSeamlessTextureAndUpgradeMaterials()
    {
        if (!Directory.Exists(TexDir)) Directory.CreateDirectory(TexDir);
        string bakedPath = $"{TexDir}/T_CG_StoneFloor_Baked_D.png";

        // Render clean orthographic top-down shot of StoneFloor (17) cropped strictly inside bevel borders (orthoSize=0.88)
        var stage = new GameObject("__StoneFloorBakeStage"); stage.hideFlags = HideFlags.HideAndDontSave;
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/StoneFloor.prefab");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, stage.transform);
        Vector3 origin = new Vector3(0f, -240f, 0f);
        inst.transform.position = origin;
        inst.transform.rotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        // Neutral top-down directional light for clean albedo capture without harsh directional shadows
        var lGo = new GameObject("__BakeLight"); lGo.hideFlags = HideFlags.HideAndDontSave;
        lGo.transform.SetParent(stage.transform);
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = Color.white;
        l.intensity = 1.05f;
        l.shadows = LightShadows.None;
        lGo.transform.eulerAngles = new Vector3(82f, 20f, 0f);

        var camGo = new GameObject("__BakeCam"); camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 0.87f; // strictly inside [-0.995..+0.997] so zero dark outer background borders!
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.66f, 0.56f, 0.44f, 1f);
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 10f;
        cam.transform.position = origin + new Vector3(0f, 3.0f, 0f);
        cam.transform.LookAt(origin, Vector3.forward);

        int res = 1024;
        var rt = new RenderTexture(res, res, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var raw = new Texture2D(res, res, TextureFormat.RGB24, false);
        raw.ReadPixels(new Rect(0, 0, res, res), 0, 0);
        raw.Apply();

        // Subtle 48px mirror-feathered edge blend so tiling has ZERO visible hard border seams!
        var px = raw.GetPixels();
        var seamless = new Color[px.Length];
        Array.Copy(px, seamless, px.Length);
        int b = 48;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                Color c = px[y * res + x];
                if (x < b)
                {
                    float t = 0.5f * (1f - (float)x / b);
                    Color opp = px[y * res + (res - 1 - x)];
                    c = Color.Lerp(c, opp, t);
                }
                else if (x >= res - b)
                {
                    float t = 0.5f * (1f - (float)(res - 1 - x) / b);
                    Color opp = px[y * res + (res - 1 - x)];
                    c = Color.Lerp(c, opp, t);
                }
                if (y < b)
                {
                    float t = 0.5f * (1f - (float)y / b);
                    Color opp = px[(res - 1 - y) * res + x];
                    c = Color.Lerp(c, opp, t);
                }
                else if (y >= res - b)
                {
                    float t = 0.5f * (1f - (float)(res - 1 - y) / b);
                    Color opp = px[(res - 1 - y) * res + x];
                    c = Color.Lerp(c, opp, t);
                }
                seamless[y * res + x] = c;
            }
        }
        raw.SetPixels(seamless);
        raw.Apply();
        File.WriteAllBytes(bakedPath, raw.EncodeToPNG());

        cam.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(raw);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        UnityEngine.Object.DestroyImmediate(stage);

        AssetDatabase.ImportAsset(bakedPath, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(bakedPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Default;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.maxTextureSize = 1024;
            ti.sRGBTexture = true;
            ti.SaveAndReimport();
        }

        var bakedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(bakedPath);
        var flagN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/T_CG_Sandstone_Flagstone_N.png");

        // Upgrade existing continuous floor/terrace/plinth materials (value-matched to 3D StoneFloor slabs; NEVER touching M_StoneFloor.mat!)
        UpgradeFloorMat($"{MatDir}/M_CG_Sandstone_Floor.mat",       bakedTex, flagN, new Color(0.83f, 0.79f, 0.74f, 1f), new Vector2(0.85f, 0.85f), 0.55f, 0.20f);
        UpgradeFloorMat($"{MatDir}/M_CG_Sandstone_Terrace.mat",     bakedTex, flagN, new Color(0.86f, 0.82f, 0.77f, 1f), new Vector2(1.10f, 1.10f), 0.50f, 0.20f);
        UpgradeFloorMat($"{MatDir}/M_CG_Sandstone_Plinth.mat",      bakedTex, flagN, new Color(0.90f, 0.86f, 0.80f, 1f), new Vector2(1.40f, 1.40f), 0.55f, 0.24f);
        UpgradeFloorMat($"{MatDir}/M_CG_Sandstone_PlinthInner.mat", bakedTex, flagN, new Color(0.78f, 0.86f, 0.91f, 1f), new Vector2(1.20f, 1.20f), 0.45f, 0.28f);
        AssetDatabase.SaveAssets();
    }

    private static void UpgradeFloorMat(string matPath, Texture2D baseTex, Texture2D normTex, Color tint, Vector2 tiling, float bumpScale, float smoothness)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null || baseTex == null) return;
        mat.SetTexture("_BaseMap", baseTex);
        mat.SetTextureScale("_BaseMap", tiling);
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", smoothness);
        if (normTex != null)
        {
            mat.SetTexture("_BumpMap", normTex);
            mat.SetTextureScale("_BumpMap", tiling);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(mat);
    }

    private static Transform MakeGroup(Transform parent, string name)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        return g;
    }

    private static void DestroyChildIfExists(Transform parent, string name)
    {
        var c = parent.Find(name);
        if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
    }

    private static void HideRendererOnly(GameObject root, string relPath)
    {
        var t = root.transform.Find(relPath);
        if (t == null) return;
        var mr = t.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;
    }

    private static GameObject Place(Transform parent, string name, string prefabName, Vector3 pos, Vector3 euler, Vector3 scale, ShadowCastingMode shadowMode)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{prefabName}.prefab");
        if (pf == null) throw new Exception($"Missing prefab {prefabName}");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
        inst.name = name;
        inst.transform.position = pos;
        inst.transform.eulerAngles = euler;
        inst.transform.localScale = scale;
        foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = shadowMode;
        return inst;
    }

    private static GameObject PlaceInFrame(Transform parent, string name, string prefabName, Transform frame, Vector3 localPos, Vector3 localEuler, Vector3 scale, ShadowCastingMode shadowMode)
    {
        Vector3 worldPos = frame.TransformPoint(localPos);
        Quaternion worldRot = frame.rotation * Quaternion.Euler(localEuler);
        return Place(parent, name, prefabName, worldPos, worldRot.eulerAngles, scale, shadowMode);
    }

    private static long CountTris(Transform root)
    {
        long sum = 0;
        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(false))
        {
            if (!mr.enabled) continue;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) sum += mf.sharedMesh.triangles.Length / 3;
        }
        return sum;
    }
}

return Step62B0InteriorBuilder.BuildAllPriorities();
