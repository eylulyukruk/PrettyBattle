using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class CrystalGardenBatch2D1Builder
{
    const string PF = "Assets/Prefabs/Environment/CrystalGarden";

    static GameObject Put(Transform parent, string name, string prefab, Vector3 pos, float rotY, Vector3 scale, bool shadows)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PF}/{prefab}.prefab");
        if (pf == null) throw new Exception("Missing prefab " + prefab);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.eulerAngles = new Vector3(0, rotY, 0);
        go.transform.localScale = scale;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    static void Kill(Transform p, string n) { var t = p.Find(n); if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject); }

    public static string Build()
    {
        var root = GameObject.Find("CrystalGardenArena");
        if (root == null) throw new Exception("root missing");
        var rt = root.transform;
        Kill(rt, "10_Batch2D_ExteriorNature");
        Kill(rt, "11_Batch2D_ArchitectureDressing");
        Kill(rt, "12_Batch2D_TeamBanners");

        // ---------- NATURE (30) ----------
        var nat = new GameObject("10_Batch2D_ExteriorNature").transform; nat.SetParent(rt, false);
        // pines: name, x, z, rotY, scale (mirrored across X and Z)
        var pines = new (string n, float x, float z, float r, float s)[] {
            ("RearTemple", 6.6f, 37.6f, 20f, 4.75f), ("RearCorner", 22.8f, 34.6f, 55f, 4.25f), ("SideChannel", 22.6f, 15.2f, 110f, 4.40f) };
        foreach (var p in pines)
        {
            bool rear = Mathf.Abs(p.z) > 30f;
            Put(nat, $"Pine_{p.n}_NE", "PineTree", new Vector3(p.x, -0.9f, p.z), p.r, Vector3.one * p.s, !rear);
            Put(nat, $"Pine_{p.n}_NW", "PineTree", new Vector3(-p.x, -0.9f, p.z), 360f - p.r, Vector3.one * p.s, !rear);
            Put(nat, $"Pine_{p.n}_SE", "PineTree", new Vector3(p.x, -0.9f, -p.z), 180f - p.r, Vector3.one * p.s, !rear);
            Put(nat, $"Pine_{p.n}_SW", "PineTree", new Vector3(-p.x, -0.9f, -p.z), 180f + p.r, Vector3.one * p.s, !rear);
        }
        var broads = new (string n, float x, float z, float r, float s)[] {
            ("RearViaduct", 14.8f, 36.4f, 12f, 3.65f), ("SideGrove", 23.2f, 9.6f, 82f, 3.35f) };
        foreach (var p in broads)
        {
            bool rear = Mathf.Abs(p.z) > 30f;
            Put(nat, $"Broad_{p.n}_NE", "BroadleafTree", new Vector3(p.x, -0.9f, p.z), p.r, Vector3.one * p.s, !rear);
            Put(nat, $"Broad_{p.n}_NW", "BroadleafTree", new Vector3(-p.x, -0.9f, p.z), 360f - p.r, Vector3.one * p.s, !rear);
            Put(nat, $"Broad_{p.n}_SE", "BroadleafTree", new Vector3(p.x, -0.9f, -p.z), 180f - p.r, Vector3.one * p.s, !rear);
            Put(nat, $"Broad_{p.n}_SW", "BroadleafTree", new Vector3(-p.x, -0.9f, -p.z), 180f + p.r, Vector3.one * p.s, !rear);
        }
        Put(nat, "Broad_SideViaduct_E", "BroadleafTree", new Vector3(24.8f, -0.9f, 0f), 90f, Vector3.one * 4f, true);
        Put(nat, "Broad_SideViaduct_W", "BroadleafTree", new Vector3(-24.8f, -0.9f, 0f), 270f, Vector3.one * 4f, true);
        var rockS = new Vector3(1.35f, 1.25f, 1.35f);
        Put(nat, "Rock_SideViaduct_NE", "MossyRock", new Vector3(19.65f, -0.9f, 6.75f), 35f, rockS, false);
        Put(nat, "Rock_SideViaduct_NW", "MossyRock", new Vector3(-19.65f, -0.9f, 6.75f), 325f, rockS, false);
        Put(nat, "Rock_SideViaduct_SE", "MossyRock", new Vector3(19.65f, -0.9f, -6.75f), 145f, rockS, false);
        Put(nat, "Rock_SideViaduct_SW", "MossyRock", new Vector3(-19.65f, -0.9f, -6.75f), 215f, rockS, false);
        var bushS = new Vector3(0.90f, 0.95f, 0.90f);
        Put(nat, "Bush_PoolLedge_NE", "FloweringBush", new Vector3(6.45f, 0.9f, 29.45f), 85f, bushS, false);
        Put(nat, "Bush_PoolLedge_NW", "FloweringBush", new Vector3(-6.45f, 0.9f, 29.45f), 275f, bushS, false);
        Put(nat, "Bush_PoolLedge_SE", "FloweringBush", new Vector3(6.45f, 0.9f, -29.45f), 95f, bushS, false);
        Put(nat, "Bush_PoolLedge_SW", "FloweringBush", new Vector3(-6.45f, 0.9f, -29.45f), 265f, bushS, false);

        // ---------- ARCHITECTURE: 4 hanging ivy ----------
        var arch = new GameObject("11_Batch2D_ArchitectureDressing").transform; arch.SetParent(rt, false);
        var ivyS = Vector3.one * 1.4f;
        Put(arch, "Ivy_RearWing_NW", "HangingIvy", new Vector3(-15f, 2.86f, 29.795f), 0f, ivyS, false);
        Put(arch, "Ivy_RearWing_NE", "HangingIvy", new Vector3(15f, 2.86f, 29.795f), 0f, ivyS, false);
        Put(arch, "Ivy_RearWing_SW", "HangingIvy", new Vector3(-15f, 2.86f, -29.795f), 180f, ivyS, false);
        Put(arch, "Ivy_RearWing_SE", "HangingIvy", new Vector3(15f, 2.86f, -29.795f), 180f, ivyS, false);

        // ---------- BANNERS (1 + 1) ----------
        var ban = new GameObject("12_Batch2D_TeamBanners").transform; ban.SetParent(rt, false);
        Put(ban, "HeroBanner_BlueCat_South", "BannerBlueCat", new Vector3(0f, 3.35f, -29.7f), 0f, Vector3.one * 1.9f, true);
        Put(ban, "HeroBanner_RedCat_North", "BannerRedCat", new Vector3(0f, 3.35f, 29.7f), 180f, Vector3.one * 1.9f, true);

        // ---------- COVER: CoverWallIvy x6, archive CoverSolid_* ----------
        var cover = rt.Find("07_Batch2B_PlayableArchitecture/02_SymmetricalLowCover");
        var archive = rt.Find("07_Batch2B_PlayableArchitecture/99_UnusedDecor_Archived");
        if (cover == null || archive == null) throw new Exception("cover/archive group missing");
        foreach (var side in new[] { "West", "East" })
        {
            var lc = cover.Find("LowCover_" + side);
            for (int i = lc.childCount - 1; i >= 0; i--)
                if (lc.GetChild(i).name.StartsWith("CoverIvy_")) UnityEngine.Object.DestroyImmediate(lc.GetChild(i).gameObject);
            foreach (var old in new[] { "South", "North" })
            {
                var cs = lc.Find($"CoverSolid_{side}_{old}");
                if (cs != null) { cs.SetParent(archive, true); cs.gameObject.SetActive(false); }
            }
            float rot = side == "West" ? 90f : 270f;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PF}/CoverWallIvy.prefab");
            foreach (var (nm, z, sz) in new[] { ("South", -1.78f, 0.602f), ("Center", 0f, 0.600f), ("North", 1.78f, 0.602f) })
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, lc);
                g.name = $"CoverIvy_{side}_{nm}";
                g.transform.localPosition = new Vector3(0, 0, z);
                g.transform.localEulerAngles = new Vector3(0, rot, 0);
                g.transform.localScale = new Vector3(0.92f, 0.607f, sz);
                foreach (var c in g.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
        }
        long nt = 0, at = 0, bt = 0;
        foreach (var (t, k) in new[] { (nat, 0), (arch, 1), (ban, 2) })
            foreach (var mr in t.GetComponentsInChildren<MeshRenderer>(false))
            { var mf = mr.GetComponent<MeshFilter>(); long v = mf.sharedMesh.triangles.Length / 3; if (k == 0) nt += v; else if (k == 1) at += v; else bt += v; }
        int cols = new[] { nat, arch, ban }.Sum(t => t.GetComponentsInChildren<Collider>(true).Count(c => c.enabled));
        return $"BUILD_OK natureObjs={nat.childCount} natureTris={nt} ivyTris={at} bannerTris={bt} activeCols={cols}";
    }
}

return CrystalGardenBatch2D1Builder.Build();
