using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

public static class Step62B0Audit
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
    private const string OutTxt = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b0_interior_audit.txt";
    private const string OutImg = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b0_before_interior_views.png";

    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine($"ACTIVE_SCENE={scene.path} isDirty={scene.isDirty}");

        long totalTris = 0, cgTris = 0;
        int totalMR = 0, cgMR = 0;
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

        // 1. Dump ALL interior structural / blockout renderers in groups 01..05 and 07
        sb.AppendLine("=== INTERIOR_BLOCKOUT_AND_STAIR_OBJECTS ===");
        string[] groups = { "01_CourtyardFloor", "02_NorthTerrace", "03_BackStairs", "04_SouthTerrace_FrontStairs", "05_CourtyardPerimeter" };
        foreach (var gName in groups)
        {
            var g = root.transform.Find(gName);
            if (g == null) continue;
            sb.AppendLine($"--- GROUP {gName} ---");
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == g) continue;
                var mr = t.GetComponent<MeshRenderer>();
                var col = t.GetComponent<Collider>();
                if (mr == null && col == null && t.childCount > 0)
                {
                    sb.AppendLine($"  NODE {t.parent?.name}/{t.name} active={t.gameObject.activeInHierarchy} pos={t.position:F3} rot={t.eulerAngles:F1}");
                    continue;
                }
                string mStr = mr != null ? $"mrEn={mr.enabled} min={mr.bounds.min:F3} max={mr.bounds.max:F3} sz={mr.bounds.size:F3} mat={mr.sharedMaterial?.name}" : "noMR";
                string cStr = col != null ? $"colEn={col.enabled} colType={col.GetType().Name}" : "noCol";
                sb.AppendLine($"  LEAF {t.parent?.name}/{t.name} act={t.gameObject.activeInHierarchy} pos={t.position:F3} rot={t.eulerAngles:F1} sc={t.localScale:F3} | {mStr} | {cStr}");
            }
        }

        // 2. Dump existing 07_Batch2B terrace balustrades / parapet dressing & central plinth / crystal
        sb.AppendLine("=== EXISTING_TERRACE_AND_COURTYARD_DRESSING ===");
        var g2b = root.transform.Find("07_Batch2B_PlayableArchitecture");
        if (g2b != null)
        {
            for (int i = 0; i < g2b.childCount; i++)
            {
                var sub = g2b.GetChild(i);
                sb.AppendLine($"  SUB {sub.name} active={sub.gameObject.activeSelf} children={sub.childCount}");
                if (sub.name.Contains("Balcony") || sub.name.Contains("Parapet") || sub.name.Contains("Crystal") || sub.name.Contains("Threshold") || sub.name.Contains("Stair") || sub.name.Contains("Corner") || sub.name.Contains("Cover"))
                {
                    for (int k = 0; k < sub.childCount; k++)
                    {
                        var c = sub.GetChild(k);
                        var mrs = c.GetComponentsInChildren<MeshRenderer>(false);
                        string bStr = "";
                        if (mrs.Length > 0)
                        {
                            Bounds b = mrs[0].bounds;
                            for (int m = 1; m < mrs.Length; m++) b.Encapsulate(mrs[m].bounds);
                            bStr = $"min={b.min:F3} max={b.max:F3} sz={b.size:F3}";
                        }
                        sb.AppendLine($"    {c.name} pos={c.position:F3} rot={c.eulerAngles:F1} sc={c.localScale:F3} {bStr}");
                    }
                }
            }
        }

        // 3. Detailed inspection of key custom interior prefabs (including vertex Y-profile for 17, 18, 39!)
        sb.AppendLine("=== CUSTOM_INTERIOR_PREFABS_DETAILED ===");
        string[] prefabs = { "StoneFloor", "CourtyardMainPath", "CoverWallIvy", "StairRailingSloped", "TempleWall", "StoneWall", "StoneParapet", "StoneStairs", "StoneDecorBlock", "WallInnerCorner", "WallOuterCorner", "WallTransition45" };
        foreach (var pn in prefabs)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{pn}.prefab");
            if (pf == null) { sb.AppendLine($"  MISSING {pn}"); continue; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            var mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
            Bounds b = mrs[0].bounds;
            long tris = 0;
            string mats = "";
            string texs = "";
            foreach (var mr in mrs)
            {
                b.Encapsulate(mr.bounds);
                var mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                if (mr.sharedMaterial != null)
                {
                    mats += mr.sharedMaterial.name + ";";
                    var bm = mr.sharedMaterial.GetTexture("_BaseMap");
                    var nm = mr.sharedMaterial.GetTexture("_BumpMap");
                    texs += $"Base={AssetDatabase.GetAssetPath(bm)} Normal={AssetDatabase.GetAssetPath(nm)};";
                }
            }
            int cols = inst.GetComponentsInChildren<Collider>(true).Length;

            // For StoneFloor, CourtyardMainPath, StairRailingSloped: inspect mesh cross-section heights!
            string profile = "";
            if (pn == "StoneFloor" || pn == "CourtyardMainPath" || pn == "StairRailingSloped" || pn == "StoneStairs")
            {
                var mf = inst.GetComponentInChildren<MeshFilter>(true);
                if (mf != null && mf.sharedMesh != null)
                {
                    var verts = mf.sharedMesh.vertices;
                    var xf = mf.transform;
                    float midMaxY = -999f, edgeMaxY = -999f, xNegTopY = -999f, xPosTopY = -999f, zNegTopY = -999f, zPosTopY = -999f;
                    foreach (var v in verts)
                    {
                        var w = xf.TransformPoint(v);
                        if (Mathf.Abs(w.x) < 0.35f && Mathf.Abs(w.z) < 0.35f && w.y > midMaxY) midMaxY = w.y;
                        if (Mathf.Abs(w.x) > b.extents.x * 0.70f && w.y > edgeMaxY) edgeMaxY = w.y;
                        if (w.x < b.min.x + b.size.x * 0.15f && w.y > xNegTopY) xNegTopY = w.y;
                        if (w.x > b.max.x - b.size.x * 0.15f && w.y > xPosTopY) xPosTopY = w.y;
                        if (w.z < b.min.z + b.size.z * 0.15f && w.y > zNegTopY) zNegTopY = w.y;
                        if (w.z > b.max.z - b.size.z * 0.15f && w.y > zPosTopY) zPosTopY = w.y;
                    }
                    profile = $" | profile: midTopY={midMaxY:F3} edgeTopY={edgeMaxY:F3} xNegTopY={xNegTopY:F3} xPosTopY={xPosTopY:F3} zNegTopY={zNegTopY:F3} zPosTopY={zPosTopY:F3}";
                }
            }
            sb.AppendLine($"  {pn}: tris={tris} sz={b.size:F3} min={b.min:F3} max={b.max:F3} cols={cols} mats={mats} texs={texs}{profile}");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        // 4. Inspect existing floor/terrace/trim materials
        sb.AppendLine("=== EXISTING_FLOOR_MATERIALS ===");
        foreach (var mp in new[] { "M_CG_Sandstone_Floor.mat", "M_CG_Sandstone_Terrace.mat", "M_CG_Sandstone_Trim.mat", "M_CG_Sandstone_Plinth.mat", "M_CG_Sandstone_PlinthInner.mat" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Environment/CrystalGarden/Materials/{mp}");
            if (m == null) continue;
            var bm = m.GetTexture("_BaseMap");
            var sc = m.GetTextureScale("_BaseMap");
            sb.AppendLine($"  {mp}: shader={m.shader?.name} color={m.GetColor("_BaseColor")} baseMap={AssetDatabase.GetAssetPath(bm)} tiling={sc}");
        }

        File.WriteAllText(OutTxt, sb.ToString(), Encoding.UTF8);

        // 5. Render 2x2 BEFORE interior inspection mosaic: Blue Terrace Facade, Red Terrace Facade, Stairs Close-up, Courtyard Floor
        var quad = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        BlitCam(quad, 0, 500, 800, 500, new Vector3(0f, 2.2f, -4.5f), new Vector3(0f, 1.3f, -13.5f), 58f);   // Blue Terrace under-wall + stairs
        BlitCam(quad, 800, 500, 800, 500, new Vector3(0f, 2.2f, 4.5f), new Vector3(0f, 1.3f, 13.5f), 58f);   // Red Terrace under-wall + stairs
        BlitCam(quad, 0, 0, 800, 500, new Vector3(-2.5f, 3.2f, -5.5f), new Vector3(-7.0f, 1.2f, -12.0f), 52f); // SW Stair detail
        BlitCam(quad, 800, 0, 800, 500, new Vector3(-12f, 12f, -12f), new Vector3(0f, 0.5f, 0f), 55f);       // Courtyard overview
        quad.Apply();
        File.WriteAllBytes(OutImg, quad.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(quad);

        return $"AUDIT_OK tris={totalTris} cgTris={cgTris} dirty={scene.isDirty}";
    }

    private static void BlitCam(Texture2D dst, int ox, int oy, int w, int h, Vector3 pos, Vector3 lookAt, float fov)
    {
        var go = new GameObject("__AuditCam"); go.hideFlags = HideFlags.HideAndDontSave;
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = fov; cam.nearClipPlane = 0.2f; cam.farClipPlane = 300f;
        cam.transform.position = pos; cam.transform.LookAt(lookAt, Vector3.up);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tmp = new Texture2D(w, h, TextureFormat.RGB24, false);
        tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0); tmp.Apply();
        dst.SetPixels(ox, oy, w, h, tmp.GetPixels());
        cam.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tmp); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }
}

return Step62B0Audit.Run();
