using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

public static class Step62B01Builder
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";

    public static string Build()
    {
        var root = GameObject.Find("CrystalGardenArena");
        if (root == null) throw new Exception("CrystalGardenArena root not found!");

        // Idempotent container strictly for Step 62B.0.1 (preserves ALL user edits in 06/08/09/10/11/12!)
        var old = root.transform.Find("13_Step62B01_RearPoolPolish");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var group = new GameObject("13_Step62B01_RearPoolPolish").transform;
        group.SetParent(root.transform, false);

        var gWalls = MakeSub(group, "01_RearRetainingAndCorners");
        var gBanks = MakeSub(group, "02_RockyWaterBanks");
        var gIvy   = MakeSub(group, "03_RearPoolHangingIvy");

        // ============================================================
        // 1. RED AREA — REAR POOL RETAINING WALLS & 45-DEG CORNERS (BOTH NORTH & SOUTH)
        // ============================================================
        // A. 4x WallTransition45 (#26) at verified FBX corner angles (fine-tuned NE/SW +8 deg for visual balance with NW/SE)
        Place(gWalls, "RearCorner_Transition_NW", "WallTransition45", new Vector3(-11.95f, -0.48f,  29.35f), new Vector3(0, 164f, 0), new Vector3(1.42f, 1.58f, 1.42f));
        Place(gWalls, "RearCorner_Transition_NE", "WallTransition45", new Vector3( 12.08f, -0.48f,  29.42f), new Vector3(0, 262f, 0), new Vector3(1.42f, 1.58f, 1.42f));
        Place(gWalls, "RearCorner_Transition_SW", "WallTransition45", new Vector3(-12.08f, -0.48f, -29.42f), new Vector3(0,  82f, 0), new Vector3(1.42f, 1.58f, 1.42f));
        Place(gWalls, "RearCorner_Transition_SE", "WallTransition45", new Vector3( 11.95f, -0.48f, -29.35f), new Vector3(0, 344f, 0), new Vector3(1.42f, 1.58f, 1.42f));

        // B. 4x CoverWallIvy (#24, BoxCollider DISABLED!) dressing the exposed retaining shelf behind PoolRetaining_W/E
        //    from ExtTower_RearInner shoulder out to WallTransition45 corner (X=+-7.2..+-11.6, Z=+-29.75..+-30.45, topY=+1.18m).
        Place(gWalls, "RearBackWall_Ivy_NW", "CoverWallIvy", new Vector3(-9.50f, -0.35f,  30.00f), new Vector3(0, 180f, 0), new Vector3(2.20f, 0.85f, 1.05f));
        Place(gWalls, "RearBackWall_Ivy_NE", "CoverWallIvy", new Vector3( 9.50f, -0.35f,  30.00f), new Vector3(0, 180f, 0), new Vector3(2.20f, 0.85f, 1.05f));
        Place(gWalls, "RearBackWall_Ivy_SW", "CoverWallIvy", new Vector3(-9.50f, -0.35f, -30.00f), new Vector3(0,   0f, 0), new Vector3(2.20f, 0.85f, 1.05f));
        Place(gWalls, "RearBackWall_Ivy_SE", "CoverWallIvy", new Vector3( 9.50f, -0.35f, -30.00f), new Vector3(0,   0f, 0), new Vector3(2.20f, 0.85f, 1.05f));

        // ============================================================
        // 2. PINK AREA — ROCKY WATER-EDGE TREATMENT ALONG EAST & MIRRORED WEST POOL BORDERS
        // ============================================================
        // 4x WaterCanalRockyBank (#51) along North/South East & West borders (Z = +-21.2..+-30.2, X = +-11.92):
        //   West: rotY=90  (+Z water shelf -> +X INTO pool, -Z rocky bank -> -X OUTER border)
        //   East: rotY=270 (+Z water shelf -> -X INTO pool, -Z rocky bank -> +X OUTER border)
        //   scale=(4.45, 2.85, 1.45), posY=-1.18:
        //     bottom = -1.18m (below -0.90 bed), painted shelf max = -1.18 + 0.270*2.85 = -0.410m (16cm BELOW Y=-0.25 water!)
        //     stone coping = +0.10..+0.23m, rocky boulders = +0.37m above waterline!
        Place(gBanks, "RearPool_RockyBank_NW", "WaterCanalRockyBank", new Vector3(-11.92f, -1.22f,  25.60f), new Vector3(0,  90f, 0), new Vector3(4.45f, 2.95f, 1.45f));
        Place(gBanks, "RearPool_RockyBank_NE", "WaterCanalRockyBank", new Vector3( 11.92f, -1.22f,  25.60f), new Vector3(0, 270f, 0), new Vector3(4.45f, 2.95f, 1.45f));
        Place(gBanks, "RearPool_RockyBank_SW", "WaterCanalRockyBank", new Vector3(-11.92f, -1.22f, -25.60f), new Vector3(0,  90f, 0), new Vector3(4.45f, 2.95f, 1.45f));
        Place(gBanks, "RearPool_RockyBank_SE", "WaterCanalRockyBank", new Vector3( 11.92f, -1.22f, -25.60f), new Vector3(0, 270f, 0), new Vector3(4.45f, 2.95f, 1.45f));

        // ============================================================
        // 3. SPARING HANGING IVY (#13) SOFTENING UPPER RETAINING WALL / CORNER EDGES
        // ============================================================
        // Positioned forward at |Z|=28.92 so green vines drape visibly down the front face of PoolRetaining_W/E toward the water!
        Place(gIvy, "RearPool_HangingIvy_NW", "HangingIvy", new Vector3(-10.05f, -0.15f,  28.92f), new Vector3(0,   0f, 0), new Vector3(0.95f, 0.76f, 0.82f));
        Place(gIvy, "RearPool_HangingIvy_NE", "HangingIvy", new Vector3( 10.05f, -0.15f,  28.92f), new Vector3(0,   0f, 0), new Vector3(0.95f, 0.76f, 0.82f));
        Place(gIvy, "RearPool_HangingIvy_SW", "HangingIvy", new Vector3(-10.05f, -0.15f, -28.92f), new Vector3(0, 180f, 0), new Vector3(0.95f, 0.76f, 0.82f));
        Place(gIvy, "RearPool_HangingIvy_SE", "HangingIvy", new Vector3( 10.05f, -0.15f, -28.92f), new Vector3(0, 180f, 0), new Vector3(0.95f, 0.76f, 0.82f));

        // ============================================================
        // 4. NON-DESTRUCTIVELY HIDE ONLY BARE BROWN POOL CURB RENDERERS (0 COLLIDERS!)
        // ============================================================
        // All 6 NorthPool/SouthPool_Curb_* are Layer 2 visual-only boxes (noCol) now replaced by RockyBank + WallTransition45 + CoverWallIvy + Temple base!
        foreach (var cn in new[] { "NorthPool_Curb_West", "NorthPool_Curb_East", "NorthPool_Curb_Back", "SouthPool_Curb_West", "SouthPool_Curb_East", "SouthPool_Curb_Back" })
        {
            var t = root.transform.Find($"06_ExteriorWaterCanals/OuterCanalCurbs/{cn}");
            if (t != null)
            {
                var mr = t.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
        }

        long tris = CountTris(group);
        int activeCols = group.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        int mrCount = group.GetComponentsInChildren<MeshRenderer>(false).Count(r => r.enabled);
        return $"BUILD_62B01_OK addedTris={tris} addedMRs={mrCount} activeCols={activeCols}";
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
        inst.layer = 2; // Ignore Raycast (visual-only)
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

return Step62B01Builder.Build();
