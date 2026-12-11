using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

public static class Step62B01Audit
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
    private const string OutTxt = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b01_rearpool_audit.txt";
    private const string OutImgN = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b01_before_north_pool.png";
    private const string OutImgS = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b01_before_south_pool.png";
    private const string OutImgTop = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b01_before_topdown_pools.png";

    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine($"SCENE={scene.path} isDirty={scene.isDirty}");

        long totalTris = 0, cgTris = 0; int totalMR = 0, cgMR = 0;
        var root = GameObject.Find("CrystalGardenArena");
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!mr.enabled) continue;
            totalMR++;
            var mf = mr.GetComponent<MeshFilter>();
            long t = (mf != null && mf.sharedMesh != null) ? (mf.sharedMesh.triangles.Length / 3) : 0L;
            totalTris += t;
            if (root != null && mr.transform.IsChildOf(root.transform)) { cgTris += t; cgMR++; }
        }
        sb.AppendLine($"BASELINE_TRIS_ALL={totalTris} CG_TRIS={cgTris} MR_ALL={totalMR} MR_CG={cgMR}");

        // Dump EVERY object under 06_ExteriorWaterCanals, 08_Batch2C_ExteriorTemple, 09_Batch2C_WaterfallsAndPools, and any root/child object with |Z| > 18
        sb.AppendLine("=== ALL_EXTERIOR_AND_REAR_POOL_OBJECTS ===");
        foreach (var gName in new[] { "06_ExteriorWaterCanals", "08_Batch2C_ExteriorTemple", "09_Batch2C_WaterfallsAndPools", "10_Batch2D_ExteriorNature", "11_Batch2D_ArchitectureDressing", "12_Batch2D_TeamBanners" })
        {
            var g = root.transform.Find(gName);
            if (g == null) continue;
            sb.AppendLine($"--- {gName} (children={g.childCount}) ---");
            for (int i = 0; i < g.childCount; i++)
            {
                var c = g.GetChild(i);
                DumpObj(sb, c, "  ");
                if (c.name == "OuterCanalCurbs")
                {
                    for (int k = 0; k < c.childCount; k++) DumpObj(sb, c.GetChild(k), "    ");
                }
            }
        }

        // Also check any OTHER objects in scene (outside CrystalGardenArena or under 02/04/07) whose bounds reach |Z| >= 20
        sb.AppendLine("=== OTHER_OBJECTS_NEAR_REAR_POOLS ===");
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go.name == "CrystalGardenArena" || go.name == "Arena_Blockout_V2") continue;
            if (Mathf.Abs(go.transform.position.z) >= 18f)
                DumpObj(sb, go.transform, "  ROOT ");
        }

        // Detailed audit of our 5 target prefabs: 50, 24, 26, 13, 51
        sb.AppendLine("=== TARGET_5_PREFABS_AUDIT ===");
        foreach (var pn in new[] { "RearPoolRetainingWall", "CoverWallIvy", "WallTransition45", "HangingIvy", "WaterCanalRockyBank" })
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{pn}.prefab");
            if (pf == null) { sb.AppendLine($"  MISSING {pn}"); continue; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            var mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
            Bounds b = mrs[0].bounds; long tris = 0; string mats = "";
            foreach (var mr in mrs)
            {
                b.Encapsulate(mr.bounds);
                var mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                if (mr.sharedMaterial != null) mats += mr.sharedMaterial.name + ";";
            }
            int cols = inst.GetComponentsInChildren<Collider>(true).Length;

            // Inspect vertex Y-distribution along Z for WaterCanalRockyBank (51) & WallTransition45 (26)
            string extra = "";
            if (pn == "WaterCanalRockyBank" || pn == "WallTransition45" || pn == "RearPoolRetainingWall")
            {
                var mf = inst.GetComponentInChildren<MeshFilter>(true);
                if (mf != null && mf.sharedMesh != null)
                {
                    float zNegMaxY = -99, zMidMaxY = -99, zPosMaxY = -99;
                    float xNegMaxY = -99, xPosMaxY = -99;
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        var w = mf.transform.TransformPoint(v);
                        if (w.z < b.min.z + b.size.z * 0.30f && w.y > zNegMaxY) zNegMaxY = w.y;
                        if (Mathf.Abs(w.z - b.center.z) < b.size.z * 0.15f && w.y > zMidMaxY) zMidMaxY = w.y;
                        if (w.z > b.max.z - b.size.z * 0.30f && w.y > zPosMaxY) zPosMaxY = w.y;
                        if (w.x < b.min.x + b.size.x * 0.20f && w.y > xNegMaxY) xNegMaxY = w.y;
                        if (w.x > b.max.x - b.size.x * 0.20f && w.y > xPosMaxY) xPosMaxY = w.y;
                    }
                    extra = $" | zNegMaxY={zNegMaxY:F3} zMidMaxY={zMidMaxY:F3} zPosMaxY={zPosMaxY:F3} xNegMaxY={xNegMaxY:F3} xPosMaxY={xPosMaxY:F3}";
                }
            }
            sb.AppendLine($"  {pn}: tris={tris} sz={b.size:F3} min={b.min:F3} max={b.max:F3} cols={cols} mats={mats}{extra}");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        File.WriteAllText(OutTxt, sb.ToString(), Encoding.UTF8);

        // Render BEFORE views of North Rear Pool, South Rear Pool, and Top-Down Rear Pools
        Shot(OutImgN, new Vector3(0.0f, 8.5f, 15.0f), new Vector3(0.0f, 1.2f, 29.0f), 62f, 1400, 850, false);
        Shot(OutImgS, new Vector3(0.0f, 8.5f, -15.0f), new Vector3(0.0f, 1.2f, -29.0f), 62f, 1400, 850, false);
        Shot(OutImgTop, new Vector3(0.0f, 42.0f, 26.5f), new Vector3(0.0f, 0.0f, 26.5f), 60f, 1400, 900, true);

        return $"AUDIT_62B01_OK tris={totalTris} MRs={totalMR} dirty={scene.isDirty}";
    }

    private static void DumpObj(StringBuilder sb, Transform t, string indent)
    {
        var mrs = t.GetComponentsInChildren<MeshRenderer>(false);
        string bStr = "noMR";
        if (mrs.Length > 0)
        {
            Bounds b = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);
            bStr = $"min={b.min:F2} max={b.max:F2} sz={b.size:F2} mat={mrs[0].sharedMaterial?.name}";
        }
        sb.AppendLine($"{indent}{t.name} act={t.gameObject.activeInHierarchy} pos={t.position:F2} rot={t.eulerAngles:F1} sc={t.localScale:F2} | {bStr}");
    }

    private static void Shot(string path, Vector3 pos, Vector3 look, float fov, int w, int h, bool orthoTop)
    {
        var go = new GameObject("__62B01AuditCam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.2f; c.farClipPlane = 300f;
        if (orthoTop) { c.orthographic = true; c.orthographicSize = 14f; }
        else { c.orthographic = false; c.fieldOfView = fov; }
        c.transform.position = pos; c.transform.LookAt(look, orthoTop ? Vector3.forward : Vector3.up);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }
}

return Step62B01Audit.Run();
