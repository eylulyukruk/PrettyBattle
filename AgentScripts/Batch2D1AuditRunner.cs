using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

public static class Batch2D1AuditRunner
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
    private const string OutTxt = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\batch2d1_audit.txt";
    private const string OutImg = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\banner_orientation_check.png";

    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine($"SCENE={scene.path} isDirty={scene.isDirty}");

        // 1. Inspect LowCover & CoverSolid exact hierarchy/bounds/colliders
        sb.AppendLine("=== CENTRAL_COVER_OBJECTS ===");
        var root = GameObject.Find("CrystalGardenArena");
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf("Cover", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var mr = t.GetComponent<MeshRenderer>();
                var col = t.GetComponent<BoxCollider>();
                var comps = string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name));
                string mStr = mr != null ? $"mrEn={mr.enabled} bMin={mr.bounds.min:F3} bMax={mr.bounds.max:F3} bSz={mr.bounds.size:F3}" : "";
                string cStr = col != null ? $"boxEn={col.enabled} cMin={col.bounds.min:F3} cMax={col.bounds.max:F3} cSz={col.bounds.size:F3}" : "";
                sb.AppendLine($"  {t.parent?.name}/{t.name} active={t.gameObject.activeInHierarchy} pos={t.position:F3} rot={t.eulerAngles:F1} scale={t.localScale:F3} [{comps}] {mStr} {cStr}");
            }
        }

        // 2. Inspect Batch 2C exterior temple/waterfall bounds for anchor coordinates
        sb.AppendLine("=== BATCH2C_ANCHOR_BOUNDS ===");
        foreach (var grpName in new[] { "08_Batch2C_ExteriorTemple", "09_Batch2C_WaterfallsAndPools" })
        {
            var g = GameObject.Find($"CrystalGardenArena/{grpName}");
            if (g == null) continue;
            for (int i = 0; i < g.transform.childCount; i++)
            {
                var c = g.transform.GetChild(i);
                var mrs = c.GetComponentsInChildren<MeshRenderer>(false);
                if (mrs.Length == 0) continue;
                Bounds b = mrs[0].bounds;
                for (int k = 1; k < mrs.Length; k++) b.Encapsulate(mrs[k].bounds);
                sb.AppendLine($"  {grpName}/{c.name} pos={c.position:F2} rotY={c.eulerAngles.y:F1} bMin={b.min:F2} bMax={b.max:F2}");
            }
        }

        // 3. Inspect all Batch 2D Part 1 prefabs exact bounds, tris, colliders
        sb.AppendLine("=== BATCH2D1_PREFABS ===");
        string[] pfs = { "BannerBlueCat", "BannerRedCat", "HangingIvy", "FloweringBush", "StoneDecorBlock", "TempleTowerSmall", "CoverWallIvy", "MossyRock", "PineTree", "BroadleafTree", "CrystalPedestalSmall" };
        foreach (var pn in pfs)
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
            foreach (var mr in mrs)
            {
                b.Encapsulate(mr.bounds);
                var mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
            }
            int cols = inst.GetComponentsInChildren<Collider>(true).Length;
            sb.AppendLine($"  {pn}: tris={tris} sz={b.size:F3} min={b.min:F3} max={b.max:F3} cols={cols}");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        // 4. Visual Banner Orientation Check (Render Blue & Red from +Z looking -Z on LEFT, and from -Z looking +Z on RIGHT)
        // Put temporary stage far below scene (Y=-120) with its own directional light/skybox isolation
        var stage = new GameObject("__BannerCheckStage");
        stage.hideFlags = HideFlags.HideAndDontSave;
        var bBlue = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/BannerBlueCat.prefab"), stage.transform);
        bBlue.transform.position = new Vector3(-1.2f, -120f, 0f);
        bBlue.transform.rotation = Quaternion.identity; // rotY = 0
        var bRed = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/BannerRedCat.prefab"), stage.transform);
        bRed.transform.position = new Vector3(1.2f, -120f, 0f);
        bRed.transform.rotation = Quaternion.identity; // rotY = 0
        // Also put rotY=180 copies right next to them at X=+-3.0 so ONE image shows BOTH faces!
        var bBlue180 = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/BannerBlueCat.prefab"), stage.transform);
        bBlue180.transform.position = new Vector3(-3.0f, -120f, 0f);
        bBlue180.transform.eulerAngles = new Vector3(0f, 180f, 0f);
        var bRed180 = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/BannerRedCat.prefab"), stage.transform);
        bRed180.transform.position = new Vector3(3.0f, -120f, 0f);
        bRed180.transform.eulerAngles = new Vector3(0f, 180f, 0f);

        // Camera at -Z looking +Z!
        // So Left-to-Right in image is: Blue(rotY=180), Blue(rotY=0), Red(rotY=0), Red(rotY=180)
        // Whichever banner shows the cat face to the camera at -Z has its emblem facing -Z at that rotY!
        var camGo = new GameObject("__BannerCam");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.22f, 0.24f, 0.28f, 1f);
        cam.fieldOfView = 35f;
        cam.transform.position = new Vector3(0f, -119.0f, -6.5f);
        cam.transform.LookAt(new Vector3(0f, -119.0f, 0f), Vector3.up);
        var rt = new RenderTexture(1200, 450, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1200, 450, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1200, 450), 0, 0);
        tex.Apply();
        File.WriteAllBytes(OutImg, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camGo);
        UnityEngine.Object.DestroyImmediate(stage);

        File.WriteAllText(OutTxt, sb.ToString(), Encoding.UTF8);
        return $"AUDIT_OK dirty={scene.isDirty}";
    }
}

return Batch2D1AuditRunner.Run();
