using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

public static class Step62B02Builder
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";

    public static string Build()
    {
        var root = GameObject.Find("CrystalGardenArena");
        if (root == null) throw new Exception("CrystalGardenArena not found!");

        // Idempotent container strictly for Step 62B.0.2 (preserves 13_Step62B01_RearPoolPolish and all user edits!)
        var old = root.transform.Find("14_Step62B02_SidePoolEdges");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var group = new GameObject("14_Step62B02_SidePoolEdges").transform;
        group.SetParent(root.transform, false);

        var gBanks   = MakeSub(group, "01_SideMoatRockyBanks");
        var gCorners = MakeSub(group, "02_SideMoatCorners45");
        var gAccents = MakeSub(group, "03_SideMoatRetainingAndIvy");

        // ============================================================
        // 1. 16x WaterCanalRockyBank (#51) along ALL 14 West & East Moat Curbs
        //    scaleY=2.95, scaleZ=1.45, posY=-1.21/-1.22 alternating stagger (zero Z-fighting, painted shelf <= -0.414m)
        // ============================================================
        var sY = 2.95f; var sZ = 1.45f;
        // WEST SIDE (South -> North, alternating -1.21 / -1.22)
        Place(gBanks, "RockyBank_West_SouthCap",   "WaterCanalRockyBank", new Vector3(-13.920f, -1.21f, -18.866f), new Vector3(0,   0.0f, 0), new Vector3(1.62f, sY, sZ));
        Place(gBanks, "RockyBank_West_SouthAngle", "WaterCanalRockyBank", new Vector3(-15.930f, -1.22f, -16.205f), new Vector3(0,  71.6f, 0), new Vector3(3.26f, sY, sZ));
        Place(gBanks, "RockyBank_West_SW",         "WaterCanalRockyBank", new Vector3(-17.220f, -1.21f, -10.426f), new Vector3(0,  83.3f, 0), new Vector3(3.22f, sY, sZ));
        Place(gBanks, "RockyBank_West_Outer_S",    "WaterCanalRockyBank", new Vector3(-17.566f, -1.22f,  -3.850f), new Vector3(0,  90.0f, 0), new Vector3(3.88f, sY, sZ));
        Place(gBanks, "RockyBank_West_Outer_N",    "WaterCanalRockyBank", new Vector3(-17.566f, -1.21f,   3.850f), new Vector3(0,  90.0f, 0), new Vector3(3.88f, sY, sZ));
        Place(gBanks, "RockyBank_West_NW",         "WaterCanalRockyBank", new Vector3(-17.220f, -1.22f,  10.426f), new Vector3(0,  96.7f, 0), new Vector3(3.22f, sY, sZ));
        Place(gBanks, "RockyBank_West_NorthAngle", "WaterCanalRockyBank", new Vector3(-15.930f, -1.21f,  16.205f), new Vector3(0, 108.4f, 0), new Vector3(3.26f, sY, sZ));
        Place(gBanks, "RockyBank_West_NorthCap",   "WaterCanalRockyBank", new Vector3(-13.920f, -1.22f,  18.866f), new Vector3(0, 180.0f, 0), new Vector3(1.62f, sY, sZ));

        // EAST SIDE (Exact X-mirror, South -> North)
        Place(gBanks, "RockyBank_East_SouthCap",   "WaterCanalRockyBank", new Vector3( 13.920f, -1.21f, -18.866f), new Vector3(0,   0.0f, 0), new Vector3(1.62f, sY, sZ));
        Place(gBanks, "RockyBank_East_SouthAngle", "WaterCanalRockyBank", new Vector3( 15.930f, -1.22f, -16.205f), new Vector3(0, 288.4f, 0), new Vector3(3.26f, sY, sZ));
        Place(gBanks, "RockyBank_East_SW",         "WaterCanalRockyBank", new Vector3( 17.220f, -1.21f, -10.426f), new Vector3(0, 276.7f, 0), new Vector3(3.22f, sY, sZ));
        Place(gBanks, "RockyBank_East_Outer_S",    "WaterCanalRockyBank", new Vector3( 17.566f, -1.22f,  -3.850f), new Vector3(0, 270.0f, 0), new Vector3(3.88f, sY, sZ));
        Place(gBanks, "RockyBank_East_Outer_N",    "WaterCanalRockyBank", new Vector3( 17.566f, -1.21f,   3.850f), new Vector3(0, 270.0f, 0), new Vector3(3.88f, sY, sZ));
        Place(gBanks, "RockyBank_East_NW",         "WaterCanalRockyBank", new Vector3( 17.220f, -1.22f,  10.426f), new Vector3(0, 263.3f, 0), new Vector3(3.22f, sY, sZ));
        Place(gBanks, "RockyBank_East_NorthAngle", "WaterCanalRockyBank", new Vector3( 15.930f, -1.21f,  16.205f), new Vector3(0, 251.6f, 0), new Vector3(3.26f, sY, sZ));
        Place(gBanks, "RockyBank_East_NorthCap",   "WaterCanalRockyBank", new Vector3( 13.920f, -1.22f,  18.866f), new Vector3(0, 180.0f, 0), new Vector3(1.62f, sY, sZ));

        // ============================================================
        // 2. 4x WallTransition45 (#26) at the 4 sharp ~108 deg outer bends (NorthAngle/SouthAngle -> NorthCap/SouthCap)
        // ============================================================
        Place(gCorners, "SideCorner_WT45_NW", "WallTransition45", new Vector3(-15.179f, -1.15f,  19.201f), new Vector3(0, 173.5f, 0), new Vector3(1.15f, 1.65f, 1.15f));
        Place(gCorners, "SideCorner_WT45_NE", "WallTransition45", new Vector3( 15.321f, -1.15f,  19.099f), new Vector3(0, 245.1f, 0), new Vector3(1.15f, 1.65f, 1.15f));
        Place(gCorners, "SideCorner_WT45_SW", "WallTransition45", new Vector3(-15.321f, -1.15f, -19.099f), new Vector3(0,  65.1f, 0), new Vector3(1.15f, 1.65f, 1.15f));
        Place(gCorners, "SideCorner_WT45_SE", "WallTransition45", new Vector3( 15.179f, -1.15f, -19.201f), new Vector3(0, 353.5f, 0), new Vector3(1.15f, 1.65f, 1.15f));

        // ============================================================
        // 3. 4x CoverWallIvy (#24, BoxCollider DISABLED!) + 4x HangingIvy (#13) framing outer curved banks & hiding bare tree roots
        // ============================================================
        Place(gAccents, "SideAccent_CoverWallIvy_NW", "CoverWallIvy", new Vector3(-18.595f, -1.10f,  10.588f), new Vector3(0,  96.7f, 0), new Vector3(1.85f, 1.15f, 1.00f));
        Place(gAccents, "SideAccent_CoverWallIvy_NE", "CoverWallIvy", new Vector3( 18.595f, -1.10f,  10.588f), new Vector3(0, 263.3f, 0), new Vector3(1.85f, 1.15f, 1.00f));
        Place(gAccents, "SideAccent_CoverWallIvy_SW", "CoverWallIvy", new Vector3(-18.595f, -1.10f, -10.588f), new Vector3(0,  83.3f, 0), new Vector3(1.85f, 1.15f, 1.00f));
        Place(gAccents, "SideAccent_CoverWallIvy_SE", "CoverWallIvy", new Vector3( 18.595f, -1.10f, -10.588f), new Vector3(0, 276.7f, 0), new Vector3(1.85f, 1.15f, 1.00f));

        Place(gAccents, "SideAccent_HangingIvy_NW", "HangingIvy", new Vector3(-18.188f, -0.22f,  10.540f), new Vector3(0, 276.7f, 0), new Vector3(1.15f, 0.65f, 0.85f));
        Place(gAccents, "SideAccent_HangingIvy_NE", "HangingIvy", new Vector3( 18.188f, -0.22f,  10.540f), new Vector3(0,  83.3f, 0), new Vector3(1.15f, 0.65f, 0.85f));
        Place(gAccents, "SideAccent_HangingIvy_SW", "HangingIvy", new Vector3(-18.188f, -0.22f, -10.540f), new Vector3(0, 263.3f, 0), new Vector3(1.15f, 0.65f, 0.85f));
        Place(gAccents, "SideAccent_HangingIvy_SE", "HangingIvy", new Vector3( 18.188f, -0.22f, -10.540f), new Vector3(0,  96.7f, 0), new Vector3(1.15f, 0.65f, 0.85f));

        // ============================================================
        // 4. NON-DESTRUCTIVELY HIDE ALL 14 PLAIN BROWN SIDE-MOAT CURB RENDERERS (0 COLLIDERS!)
        // ============================================================
        string[] legacySideCurbs = {
            "WestMoat_Curb_Outer", "WestMoat_Curb_NW", "WestMoat_Curb_NorthAngle", "WestMoat_Curb_NorthCap",
            "WestMoat_Curb_SW", "WestMoat_Curb_SouthAngle", "WestMoat_Curb_SouthCap",
            "EastMoat_Curb_Outer", "EastMoat_Curb_NW", "EastMoat_Curb_NorthAngle", "EastMoat_Curb_NorthCap",
            "EastMoat_Curb_SW", "EastMoat_Curb_SouthAngle", "EastMoat_Curb_SouthCap"
        };
        int hiddenCount = 0;
        foreach (var cn in legacySideCurbs)
        {
            var t = root.transform.Find($"06_ExteriorWaterCanals/OuterCanalCurbs/{cn}");
            if (t != null)
            {
                var mr = t.GetComponent<MeshRenderer>();
                if (mr != null) { mr.enabled = false; hiddenCount++; }
            }
        }

        long tris = CountTris(group);
        int activeCols = group.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        int mrCount = group.GetComponentsInChildren<MeshRenderer>(false).Count(r => r.enabled);
        return $"BUILD_62B02_OK addedTris={tris} addedMRs={mrCount} hiddenCurbs={hiddenCount}/14 activeCols={activeCols}";
    }

    private static Transform MakeSub(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    private static GameObject Place(Transform parent, string name, string prefabName, Vector3 pos, Vector3 euler, Vector3 scale)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{prefabName}.prefab");
        if (pf == null) throw new Exception($"Missing prefab: {prefabName}");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
        inst.name = name;
        inst.layer = 2; // Ignore Raycast
        inst.transform.position = pos;
        inst.transform.eulerAngles = euler;
        inst.transform.localScale = scale;
        foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.gameObject.layer = 2;
        }
        return inst;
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

return Step62B02Builder.Build();
