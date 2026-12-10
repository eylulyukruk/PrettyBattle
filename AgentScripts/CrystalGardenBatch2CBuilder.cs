using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class CrystalGardenBatch2CBuilder
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
    private const string MatDir = "Assets/Art/Environment/CrystalGarden/Materials";
    private const string MeshDir = "Assets/Art/Environment/CrystalGarden/Meshes";
    private const string WaterNormal1Guid = "9802f250d9820114bbd87670cbae7482";
    private const string WaterNormal2Guid = "0816264fbd2d3304cb340c9709026d57";

    public static string BuildExteriorAndWaterfalls()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var root = GameObject.Find("CrystalGardenArena");
        if (root == null) throw new Exception("CrystalGardenArena root not found!");

        // Verify new URP waterfall shaders compiled cleanly
        var wfShader = Shader.Find("CrystalGarden/URP/WaterfallScrolling");
        var foamShader = Shader.Find("CrystalGarden/URP/WaterfallFoamRing");
        if (wfShader == null || !wfShader.isSupported || wfShader.name.Contains("Error"))
            throw new Exception("CG_WaterfallScrolling shader failed to load or compile!");
        if (foamShader == null || !foamShader.isSupported || foamShader.name.Contains("Error"))
            throw new Exception("CG_WaterfallFoamRing shader failed to load or compile!");

        EnsureDir(MatDir);
        EnsureDir(MeshDir);

        // Create/update URP waterfall & foam ring materials
        var wfMat = CreateOrUpdateWaterfallMat(wfShader);
        var foamMat = CreateOrUpdateFoamMat(foamShader);

        // Create persistent curved waterfall ribbon meshes & splash foam quad
        // Ribbon is authored in local space flowing along -Z (matching Tripo front = -Z convention)
        var meshTall = CreateOrUpdateRibbonMesh($"{MeshDir}/Mesh_CG_WaterfallRibbon_Tall.asset",
            width: 1.48f, startZ: 0.45f, lipZ: 0.00f, endZ: -1.35f, startY: 6.80f, lipY: 6.66f, endY: -0.45f, segX: 8, segY: 20);
        var meshMid = CreateOrUpdateRibbonMesh($"{MeshDir}/Mesh_CG_WaterfallRibbon_Mid.asset",
            width: 1.85f, startZ: 0.55f, lipZ: -0.45f, endZ: -1.35f, startY: 1.38f, lipY: 1.30f, endY: -0.45f, segX: 8, segY: 16);
        var meshSide = CreateOrUpdateRibbonMesh($"{MeshDir}/Mesh_CG_WaterfallRibbon_Side.asset",
            width: 1.42f, startZ: 0.25f, lipZ: -0.45f, endZ: -1.15f, startY: 1.22f, lipY: 1.14f, endY: -0.45f, segX: 8, segY: 14);
        var meshFoam = CreateOrUpdateFoamQuad($"{MeshDir}/Mesh_CG_WaterfallFoamQuad.asset");

        // Remove temporary Canal Pilot (FAIL verdict on 51/52 diorama seams) & enhance existing M_CG_CanalBed cleanly
        var canals = root.transform.Find("06_ExteriorWaterCanals");
        if (canals != null) DestroyChildIfExists(canals, "Pilot_CanalVisualTest");
        EnhanceExistingCanalBedMaterial();

        AssetDatabase.SaveAssets();

        // Idempotent rebuild of Batch 2C groups ONLY
        DestroyChildIfExists(root.transform, "08_Batch2C_ExteriorTemple");
        DestroyChildIfExists(root.transform, "09_Batch2C_WaterfallsAndPools");

        var templeGroup = new GameObject("08_Batch2C_ExteriorTemple");
        templeGroup.transform.SetParent(root.transform, false);

        var wfGroup = new GameObject("09_Batch2C_WaterfallsAndPools");
        wfGroup.transform.SetParent(root.transform, false);

        // ============================================================
        // A. EXTERIOR SANDSTONE TEMPLE SILHOUETTE (16 instances, 0 colliders)
        // ============================================================
        // 1. Rear Waterfall Temple Hero Facades (N & S) — seated cleanly over rear pool curb (Z=+-29.67..+-34.25)
        PlacePrefab(templeGroup.transform, "ExtTemple_RearCenter_N", "RearWaterfallTemple",
            new Vector3(0.00f, -0.90f, 31.95f), new Vector3(0f, 0f, 0f), new Vector3(7.20f, 7.20f, 5.60f));
        PlacePrefab(templeGroup.transform, "ExtTemple_RearCenter_S", "RearWaterfallTemple",
            new Vector3(0.00f, -0.90f, -31.95f), new Vector3(0f, 180f, 0f), new Vector3(7.20f, 7.20f, 5.60f));

        // 2. Inner Shoulder Towers flanking Rear Temple (NW/NE/SW/SE)
        PlacePrefab(templeGroup.transform, "ExtTower_RearInner_NW", "TempleTowerSmall",
            new Vector3(-8.55f, -0.90f, 31.65f), new Vector3(0f, 0f, 0f), new Vector3(3.60f, 4.50f, 3.60f));
        PlacePrefab(templeGroup.transform, "ExtTower_RearInner_NE", "TempleTowerSmall",
            new Vector3(8.55f, -0.90f, 31.65f), new Vector3(0f, 0f, 0f), new Vector3(3.60f, 4.50f, 3.60f));
        PlacePrefab(templeGroup.transform, "ExtTower_RearInner_SW", "TempleTowerSmall",
            new Vector3(-8.55f, -0.90f, -31.65f), new Vector3(0f, 180f, 0f), new Vector3(3.60f, 4.50f, 3.60f));
        PlacePrefab(templeGroup.transform, "ExtTower_RearInner_SE", "TempleTowerSmall",
            new Vector3(8.55f, -0.90f, -31.65f), new Vector3(0f, 180f, 0f), new Vector3(3.60f, 4.50f, 3.60f));

        // 3. Elevated Decorative Arched Viaduct Wings (Strictly OUTSIDE arena, NW/NE/SW/SE)
        PlacePrefab(templeGroup.transform, "ExtViaduct_RearWing_NW", "ViaductBridge",
            new Vector3(-14.80f, -0.90f, 31.70f), new Vector3(0f, 0f, 0f), new Vector3(5.20f, 4.60f, 4.00f));
        PlacePrefab(templeGroup.transform, "ExtViaduct_RearWing_NE", "ViaductBridge",
            new Vector3(14.80f, -0.90f, 31.70f), new Vector3(0f, 0f, 0f), new Vector3(5.20f, 4.60f, 4.00f));
        PlacePrefab(templeGroup.transform, "ExtViaduct_RearWing_SW", "ViaductBridge",
            new Vector3(-14.80f, -0.90f, -31.70f), new Vector3(0f, 180f, 0f), new Vector3(5.20f, 4.60f, 4.00f));
        PlacePrefab(templeGroup.transform, "ExtViaduct_RearWing_SE", "ViaductBridge",
            new Vector3(14.80f, -0.90f, -31.70f), new Vector3(0f, 180f, 0f), new Vector3(5.20f, 4.60f, 4.00f));

        // 4. Side Canal Exterior Viaducts (Strictly OUTSIDE X=+-18.2 canals, between existing Z=+-6.5 pillars)
        PlacePrefab(templeGroup.transform, "ExtViaduct_SideCenter_W", "ViaductBridge",
            new Vector3(-19.90f, -0.90f, 0.00f), new Vector3(0f, 270f, 0f), new Vector3(5.60f, 4.60f, 4.20f));
        PlacePrefab(templeGroup.transform, "ExtViaduct_SideCenter_E", "ViaductBridge",
            new Vector3(19.90f, -0.90f, 0.00f), new Vector3(0f, 90f, 0f), new Vector3(5.60f, 4.60f, 4.20f));

        // 5. Angled Outer Corner Temple Gate Portals (depth parallax framing outside canal corners)
        PlacePrefab(templeGroup.transform, "ExtGate_Corner_NW", "TempleGate",
            new Vector3(-17.00f, -0.90f, 23.80f), new Vector3(0f, 330f, 0f), new Vector3(3.40f, 3.60f, 3.00f));
        PlacePrefab(templeGroup.transform, "ExtGate_Corner_NE", "TempleGate",
            new Vector3(17.00f, -0.90f, 23.80f), new Vector3(0f, 30f, 0f), new Vector3(3.40f, 3.60f, 3.00f));
        PlacePrefab(templeGroup.transform, "ExtGate_Corner_SW", "TempleGate",
            new Vector3(-17.00f, -0.90f, -23.80f), new Vector3(0f, 210f, 0f), new Vector3(3.40f, 3.60f, 3.00f));
        PlacePrefab(templeGroup.transform, "ExtGate_Corner_SE", "TempleGate",
            new Vector3(17.00f, -0.90f, -23.80f), new Vector3(0f, 150f, 0f), new Vector3(3.40f, 3.60f, 3.00f));

        // ============================================================
        // B. WATERFALLS & REAR POOL RETAINING ACCENTS (0 colliders)
        // ============================================================
        // 1. Rear Center Hero Spillways (grounded solidly on rear pool rim / temple base, zero floating!)
        PlacePrefab(wfGroup.transform, "Spillway_NorthRear_Center", "WaterfallSpillway",
            new Vector3(0.00f, 0.45f, 29.45f), new Vector3(0f, 0f, 0f), new Vector3(1.95f, 2.05f, 1.80f));
        PlacePrefab(wfGroup.transform, "Spillway_SouthRear_Center", "WaterfallSpillway",
            new Vector3(0.00f, 0.45f, -29.45f), new Vector3(0f, 180f, 0f), new Vector3(1.95f, 2.05f, 1.80f));

        // 2. Side Canal Center Spillways (seated deeply into outer curbs under SideCenter Viaducts)
        PlacePrefab(wfGroup.transform, "Spillway_WestCanal_Center", "WaterfallSpillway",
            new Vector3(-18.10f, 0.48f, 0.00f), new Vector3(0f, 270f, 0f), new Vector3(1.50f, 1.65f, 1.45f));
        PlacePrefab(wfGroup.transform, "Spillway_EastCanal_Center", "WaterfallSpillway",
            new Vector3(18.10f, 0.48f, 0.00f), new Vector3(0f, 90f, 0f), new Vector3(1.50f, 1.65f, 1.45f));

        // 3. Rear Pool Retaining Walls framing the waterfall plunge zone (4 instances total, covering rear curb)
        PlacePrefab(wfGroup.transform, "PoolRetaining_North_W", "RearPoolRetainingWall",
            new Vector3(-8.65f, -0.35f, 29.45f), new Vector3(0f, 0f, 0f), new Vector3(3.55f, 1.95f, 1.85f));
        PlacePrefab(wfGroup.transform, "PoolRetaining_North_E", "RearPoolRetainingWall",
            new Vector3(8.65f, -0.35f, 29.45f), new Vector3(0f, 0f, 0f), new Vector3(3.55f, 1.95f, 1.85f));
        PlacePrefab(wfGroup.transform, "PoolRetaining_South_W", "RearPoolRetainingWall",
            new Vector3(-8.65f, -0.35f, -29.45f), new Vector3(0f, 180f, 0f), new Vector3(3.55f, 1.95f, 1.85f));
        PlacePrefab(wfGroup.transform, "PoolRetaining_South_E", "RearPoolRetainingWall",
            new Vector3(8.65f, -0.35f, -29.45f), new Vector3(0f, 180f, 0f), new Vector3(3.55f, 1.95f, 1.85f));

        // 4. Flowing URP Waterfall Ribbons (parabolic, embedded into stone outlets -> plunge Y=-0.45)
        // North Rear: 2 upper twin temple cascades + 1 central grounded spillway cascade
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_NorthRear_W", meshTall, wfMat,
            new Vector3(-3.75f, 0.00f, 29.60f), new Vector3(0f, 0f, 0f), Vector3.one);
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_NorthRear_E", meshTall, wfMat,
            new Vector3(3.75f, 0.00f, 29.60f), new Vector3(0f, 0f, 0f), Vector3.one);
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_NorthRear_Center", meshMid, wfMat,
            new Vector3(0.00f, 0.00f, 29.35f), new Vector3(0f, 0f, 0f), Vector3.one);

        // South Rear: exact Z-mirror
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_SouthRear_W", meshTall, wfMat,
            new Vector3(-3.75f, 0.00f, -29.60f), new Vector3(0f, 180f, 0f), Vector3.one);
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_SouthRear_E", meshTall, wfMat,
            new Vector3(3.75f, 0.00f, -29.60f), new Vector3(0f, 180f, 0f), Vector3.one);
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_SouthRear_Center", meshMid, wfMat,
            new Vector3(0.00f, 0.00f, -29.35f), new Vector3(0f, 180f, 0f), Vector3.one);

        // Side Canal Center Cascades (pouring inward from outer curbs into side canals)
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_WestCanal_Center", meshSide, wfMat,
            new Vector3(-17.85f, 0.00f, 0.00f), new Vector3(0f, 270f, 0f), Vector3.one);
        PlaceWaterMesh(wfGroup.transform, "WaterfallRibbon_EastCanal_Center", meshSide, wfMat,
            new Vector3(17.85f, 0.00f, 0.00f), new Vector3(0f, 90f, 0f), Vector3.one);

        // 5. Water Surface Impact Splash Foam Rings (Y = -0.23, 2cm above water surface Y = -0.25)
        PlaceWaterMesh(wfGroup.transform, "SplashFoam_NorthRear_W", meshFoam, foamMat,
            new Vector3(-3.75f, -0.23f, 28.25f), Vector3.zero, new Vector3(2.60f, 1f, 1.95f));
        PlaceWaterMesh(wfGroup.transform, "SplashFoam_NorthRear_E", meshFoam, foamMat,
            new Vector3(3.75f, -0.23f, 28.25f), Vector3.zero, new Vector3(2.60f, 1f, 1.95f));
        PlaceWaterMesh(wfGroup.transform, "SplashFoam_NorthRear_Center", meshFoam, foamMat,
            new Vector3(0.00f, -0.23f, 28.00f), Vector3.zero, new Vector3(3.25f, 1f, 2.25f));

        PlaceWaterMesh(wfGroup.transform, "SplashFoam_SouthRear_W", meshFoam, foamMat,
            new Vector3(-3.75f, -0.23f, -28.25f), Vector3.zero, new Vector3(2.60f, 1f, 1.95f));
        PlaceWaterMesh(wfGroup.transform, "SplashFoam_SouthRear_E", meshFoam, foamMat,
            new Vector3(3.75f, -0.23f, -28.25f), Vector3.zero, new Vector3(2.60f, 1f, 1.95f));
        PlaceWaterMesh(wfGroup.transform, "SplashFoam_SouthRear_Center", meshFoam, foamMat,
            new Vector3(0.00f, -0.23f, -28.00f), Vector3.zero, new Vector3(3.25f, 1f, 2.25f));

        PlaceWaterMesh(wfGroup.transform, "SplashFoam_WestCanal_Center", meshFoam, foamMat,
            new Vector3(-16.70f, -0.23f, 0.00f), new Vector3(0f, 90f, 0f), new Vector3(2.65f, 1f, 1.85f));
        PlaceWaterMesh(wfGroup.transform, "SplashFoam_EastCanal_Center", meshFoam, foamMat,
            new Vector3(16.70f, -0.23f, 0.00f), new Vector3(0f, 90f, 0f), new Vector3(2.65f, 1f, 1.85f));

        // Count tris and verify zero active colliders in both new groups
        long templeTris = CountTris(templeGroup);
        long wfTris = CountTris(wfGroup);
        int activeCols = templeGroup.GetComponentsInChildren<Collider>(true).Count(c => c.enabled)
                       + wfGroup.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);

        return $"BUILD_OK templeTris={templeTris} wfTris={wfTris} addedTotal={templeTris + wfTris} activeCols={activeCols}";
    }

    private static void EnsureDir(string assetDir)
    {
        if (!Directory.Exists(assetDir))
        {
            Directory.CreateDirectory(assetDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }

    private static void DestroyChildIfExists(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
    }

    private static GameObject PlacePrefab(Transform parent, string name, string prefabName, Vector3 pos, Vector3 euler, Vector3 scale)
    {
        string path = $"{PrefabDir}/{prefabName}.prefab";
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (pf == null) throw new Exception($"Missing prefab: {path}");

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
        inst.name = name;
        inst.transform.position = pos;
        inst.transform.eulerAngles = euler;
        inst.transform.localScale = scale;

        // Strictly zero active colliders on exterior decorative architecture
        foreach (var col in inst.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }
        return inst;
    }

    private static GameObject PlaceWaterMesh(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale)
    {
        var go = new GameObject(name);
        go.layer = 4; // Water layer
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.eulerAngles = euler;
        go.transform.localScale = scale;

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    private static Material CreateOrUpdateWaterfallMat(Shader shader)
    {
        string path = $"{MatDir}/M_CG_Waterfall_Turquoise.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        var n1 = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(WaterNormal1Guid));
        var n2 = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(WaterNormal2Guid));
        if (n1 != null) mat.SetTexture("_Normal01", n1);
        if (n2 != null) mat.SetTexture("_Normal02", n2);
        mat.SetColor("_TopColor", new Color(0.30f, 0.88f, 0.96f, 0.86f));
        mat.SetColor("_BaseColor", new Color(0.14f, 0.72f, 0.84f, 0.80f));
        mat.SetColor("_FoamColor", new Color(0.92f, 0.99f, 1.00f, 0.96f));
        mat.SetVector("_Tiling1", new Vector4(1.8f, 3.0f, 0f, 0f));
        mat.SetVector("_Tiling2", new Vector4(2.6f, 4.5f, 0f, 0f));
        mat.SetFloat("_ScrollSpeed1", 1.35f);
        mat.SetFloat("_ScrollSpeed2", 1.95f);
        mat.SetFloat("_FoamStrength", 0.88f);
        mat.SetFloat("_EdgeSoftness", 0.14f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateFoamMat(Shader shader)
    {
        string path = $"{MatDir}/M_CG_Waterfall_FoamRing.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        var n1 = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(WaterNormal1Guid));
        if (n1 != null) mat.SetTexture("_Normal01", n1);
        mat.SetColor("_FoamColor", new Color(0.92f, 0.99f, 1.00f, 0.88f));
        mat.SetColor("_TurquoiseTint", new Color(0.28f, 0.88f, 0.95f, 0.55f));
        mat.SetFloat("_RippleSpeed", 1.15f);
        mat.SetFloat("_NoiseTiling", 3.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Mesh CreateOrUpdateRibbonMesh(string assetPath, float width, float startZ, float lipZ, float endZ, float startY, float lipY, float endY, int segX, int segY)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = Path.GetFileNameWithoutExtension(assetPath);

        int vCols = segX + 1;
        int vRows = segY + 1;
        var verts = new Vector3[vCols * vRows];
        var uvs = new Vector2[vCols * vRows];
        var tris = new int[segX * segY * 6];

        // Control points along local -Z flow:
        // t in [0..0.20]: horizontal bed inside stone trough -> lip
        // t in [0.20..1.00]: parabolic gravity cascade from lip into submerged pool (endY = -0.45)
        for (int r = 0; r < vRows; r++)
        {
            float t = (float)r / segY; // 0 = top inside stone, 1 = bottom submerged
            float v = 1.0f - t;        // UV.y = 1 at top crest, 0 at bottom plunge
            float y, z;
            if (t <= 0.20f)
            {
                float u = t / 0.20f;
                z = Mathf.Lerp(startZ, lipZ, u);
                y = Mathf.Lerp(startY, lipY, u * u);
            }
            else
            {
                float u = (t - 0.20f) / 0.80f;
                // Smooth forward ballistic curve (fast outward arc at lip, steeper near bottom)
                float horiz = 1.0f - Mathf.Pow(1.0f - u, 1.75f);
                z = Mathf.Lerp(lipZ, endZ, horiz);
                y = Mathf.Lerp(lipY, endY, u * u * (1.25f - 0.25f * u));
            }

            // Slight natural widening near plunge splash (+10% width at bottom)
            float rowWidth = width * Mathf.Lerp(0.95f, 1.12f, t);

            for (int c = 0; c < vCols; c++)
            {
                float uX = (float)c / segX;
                float x = (uX - 0.5f) * rowWidth;
                // Subtle rounded convex crown across width so ribbon reads volumetric from side angles
                float bulge = Mathf.Sin(uX * Mathf.PI) * 0.08f;
                int idx = r * vCols + c;
                verts[idx] = new Vector3(x, y, z - bulge);
                uvs[idx] = new Vector2(uX, v);
            }
        }

        int ti = 0;
        for (int r = 0; r < segY; r++)
        {
            for (int c = 0; c < segX; c++)
            {
                int i0 = r * vCols + c;
                int i1 = i0 + 1;
                int i2 = i0 + vCols;
                int i3 = i2 + 1;
                tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Mesh CreateOrUpdateFoamQuad(string assetPath)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = Path.GetFileNameWithoutExtension(assetPath);

        mesh.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f),
            new Vector3( 0.5f, 0f, -0.5f),
            new Vector3(-0.5f, 0f,  0.5f),
            new Vector3( 0.5f, 0f,  0.5f)
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, assetPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void EnhanceExistingCanalBedMaterial()
    {
        var bedMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/M_CG_CanalBed.mat");
        var waterMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/M_CG_Water_Turquoise.mat");
        var flagD = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/CrystalGarden/Textures/T_CG_Sandstone_Flagstone_D.png");
        var flagN = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/CrystalGarden/Textures/T_CG_Sandstone_Flagstone_N.png");
        if (bedMat != null && flagD != null)
        {
            bedMat.SetTexture("_BaseMap", flagD);
            bedMat.SetTextureScale("_BaseMap", new Vector2(12f, 12f));
            bedMat.SetColor("_BaseColor", new Color(0.14f, 0.48f, 0.56f, 1.0f));
            if (flagN != null)
            {
                bedMat.SetTexture("_BumpMap", flagN);
                bedMat.SetFloat("_BumpScale", 0.55f);
                bedMat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(bedMat);
        }
        if (waterMat != null)
        {
            // Subtle transparency tweak (0.74 -> 0.66) so submerged stone bed reads softly with zero extra tris
            waterMat.SetColor("_BaseColor", new Color(0.14f, 0.74f, 0.86f, 0.66f));
            EditorUtility.SetDirty(waterMat);
        }
    }

    private static long CountTris(GameObject root)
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

return CrystalGardenBatch2CBuilder.BuildExteriorAndWaterfalls();
