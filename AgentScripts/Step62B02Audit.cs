using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

public static class Step62B02Audit
{
    private const string OutTxt = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b02_sidecurbs_audit.txt";
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";

    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine($"SCENE={scene.path} isDirty={scene.isDirty}");

        long totalTris = 0; int totalMR = 0;
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!mr.enabled) continue; totalMR++;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) totalTris += mf.sharedMesh.triangles.Length / 3;
        }
        sb.AppendLine($"BASELINE_TRIS={totalTris} BASELINE_MR={totalMR}");

        var root = GameObject.Find("CrystalGardenArena");
        var curbs = root.transform.Find("06_ExteriorWaterCanals/OuterCanalCurbs");
        sb.AppendLine("=== ALL_20_OUTER_CANAL_CURBS ===");
        for (int i = 0; i < curbs.childCount; i++)
        {
            var c = curbs.GetChild(i);
            var mr = c.GetComponent<MeshRenderer>();
            var col = c.GetComponent<Collider>();
            sb.AppendLine($"  {c.name} mrEn={mr?.enabled} col={(col!=null?col.enabled.ToString():"none")} pos={c.position:F2} rotY={c.eulerAngles.y:F1} sc={c.localScale:F2} min={mr.bounds.min:F2} max={mr.bounds.max:F2}");
        }

        // Also list existing Step 62B.0.1 and side viaduct/spillway/pillar/rock anchors along X=+-17..20
        sb.AppendLine("=== SIDE_ANCHORS (Pillars, Spillways, SideViaducts, Rocks, Step62B01) ===");
        foreach (var p in new[] {
            "07_Batch2B_PlayableArchitecture/06_ExteriorHeroPillars",
            "08_Batch2C_ExteriorTemple",
            "09_Batch2C_WaterfallsAndPools",
            "13_Step62B01_RearPoolPolish" })
        {
            var g = root.transform.Find(p);
            if (g == null) continue;
            foreach (Transform c in g)
            {
                if (c.name.Contains("Pillar") || c.name.Contains("SideCenter") || c.name.Contains("Canal_Center") || c.name.Contains("Corner") || c.name.Contains("RockyBank"))
                {
                    var mrs = c.GetComponentsInChildren<MeshRenderer>(false);
                    string bStr = "";
                    if (mrs.Length > 0)
                    {
                        Bounds b = mrs[0].bounds; for (int k = 1; k < mrs.Length; k++) b.Encapsulate(mrs[k].bounds);
                        bStr = $"min={b.min:F2} max={b.max:F2}";
                    }
                    sb.AppendLine($"  {p}/{c.name} pos={c.position:F2} rotY={c.eulerAngles.y:F1} {bStr}");
                }
            }
        }

        File.WriteAllText(OutTxt, sb.ToString(), Encoding.UTF8);

        // Capture BEFORE screenshots showing the exact bare brown long side strips looking toward exterior trees & viaducts!
        Shot(Path.Combine(Dir, "62b02_before_north_side.png"), new Vector3( 8.5f, 5.2f,  6.5f), new Vector3( 17.5f, 0.3f,  13.5f), 58f, 1400, 880, false);
        Shot(Path.Combine(Dir, "62b02_before_south_side.png"), new Vector3( 8.5f, 5.2f, -6.5f), new Vector3( 17.5f, 0.3f, -13.5f), 58f, 1400, 880, false);
        Shot(Path.Combine(Dir, "62b02_before_strip_closeup.png"), new Vector3(13.2f, 4.0f,  5.5f), new Vector3( 17.2f, 0.2f,  14.5f), 52f, 1400, 880, false);

        return $"AUDIT_62B02_OK tris={totalTris} MRs={totalMR} dirty={scene.isDirty}";
    }

    private static void Shot(string path, Vector3 pos, Vector3 look, float fov, int w, int h, bool orthoTop)
    {
        var go = new GameObject("__62B02AuditCam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.2f; c.farClipPlane = 300f;
        if (orthoTop) { c.orthographic = true; c.orthographicSize = 36f; } else { c.fieldOfView = fov; }
        c.transform.position = pos; c.transform.LookAt(look, orthoTop ? Vector3.forward : Vector3.up);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }
}

return Step62B02Audit.Run();
