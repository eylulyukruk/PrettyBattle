using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Step62B01QA
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string ReportPath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b01_qa_report.txt";
    private const string ExpectedCgNav = "3AAB78E3B23E8771018B378D0BF5BDA95647221206554D4CFBFA65D7023BE725";
    private const string ExpectedV2Nav = "F57A3B7E9E16B64B7997B2704C5133CC5AD175AA533210BCDB759E97E760E7F9";

    public static string ValidateSaveAndCapture()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        bool pass = true;

        var root = GameObject.Find("CrystalGardenArena");
        var gNew = GameObject.Find("CrystalGardenArena/13_Step62B01_RearPoolPolish");
        if (root == null || gNew == null) throw new Exception("Missing root or 13_Step62B01_RearPoolPolish!");

        // 1. Triangle, MeshRenderer, Shadow & Material/Shader Audit
        long totalTris = 0, cgTris = 0, newTris = 0, newShadowTris = 0;
        int totalMR = 0, cgMR = 0, newMR = 0, badMats = 0, nullMeshes = 0;
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!mr.enabled) continue;
            totalMR++;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) { nullMeshes++; continue; }
            long t = mf.sharedMesh.triangles.Length / 3;
            totalTris += t;
            if (mr.transform.IsChildOf(root.transform)) { cgTris += t; cgMR++; }
            if (mr.transform.IsChildOf(gNew.transform))
            {
                newTris += t; newMR++;
                if (mr.shadowCastingMode != ShadowCastingMode.Off) newShadowTris += t;
            }
            foreach (var m in mr.sharedMaterials)
            {
                if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("Error"))
                {
                    badMats++; sb.AppendLine($"BAD_MAT: {mr.name}");
                }
            }
        }
        sb.AppendLine($"TRIS_ALL={totalTris} (baseline=1784725, delta=+{totalTris - 1784725}) CG_TRIS={cgTris}");
        sb.AppendLine($"STEP62B01_TRIS={newTris} STEP62B01_SHADOW_TRIS={newShadowTris} MR_ALL={totalMR} (baseline=244, delta=+{totalMR - 244}) MR_NEW={newMR}");
        sb.AppendLine($"BAD_MATS={badMats} NULL_MESHES={nullMeshes}");
        if (badMats > 0 || nullMeshes > 0 || totalTris > 2000000 || newShadowTris != 0) pass = false;

        // 2. Zero Active Colliders, Zero NavMesh Comps, Zero Intrusion into |Z| < 21.0 or Waterfalls/Banners
        int newActiveCols = gNew.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        int newNavComps = gNew.GetComponentsInChildren<NavMeshObstacle>(true).Length + gNew.GetComponentsInChildren<Unity.AI.Navigation.NavMeshModifier>(true).Length;
        int zIntrusions = 0, wfOverlaps = 0;
        foreach (var mr in gNew.GetComponentsInChildren<MeshRenderer>(false))
        {
            var b = mr.bounds;
            float closestAbsZ = (b.min.z <= 0f && b.max.z >= 0f) ? 0f : Mathf.Min(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
            if (closestAbsZ < 21.00f) { zIntrusions++; sb.AppendLine($"Z_INTRUSION: {mr.transform.parent.name} closestAbsZ={closestAbsZ:F2}"); }
            // Check no overlap with waterfall ribbons (|X| < 4.65 && |Z| > 27.5) or center banners (|X| < 1.5 && Y > 3.0)
            if (b.max.x > -4.60f && b.min.x < 4.60f && b.max.y > -0.25f)
            {
                wfOverlaps++; sb.AppendLine($"WATERFALL_OVERLAP: {mr.transform.parent.name} min={b.min:F2} max={b.max:F2}");
            }
        }
        sb.AppendLine($"STEP62B01_ACTIVE_COLLIDERS={newActiveCols} NAV_COMPS={newNavComps} Z_INTRUSIONS={zIntrusions} WF_OVERLAPS={wfOverlaps}");
        if (newActiveCols != 0 || newNavComps != 0 || zIntrusions != 0 || wfOverlaps != 0) pass = false;

        // 3. Verify User's Manual Scene Edits Preserved 100% (exact spot checks on user-moved exterior objects)
        var userChecks = new (string path, Vector3 pos, float rotY)[]
        {
            ("08_Batch2C_ExteriorTemple/ExtViaduct_RearWing_NW", new Vector3(-13.54f, -0.90f,  29.24f), 133.6f),
            ("08_Batch2C_ExteriorTemple/ExtViaduct_RearWing_NE", new Vector3( 13.43f, -0.90f,  29.60f), 227.9f),
            ("08_Batch2C_ExteriorTemple/ExtViaduct_RearWing_SW", new Vector3(-13.28f, -0.90f, -29.37f),  42.3f),
            ("08_Batch2C_ExteriorTemple/ExtViaduct_RearWing_SE", new Vector3( 13.06f, -0.90f, -29.02f), 318.6f),
            ("08_Batch2C_ExteriorTemple/ExtTower_RearInner_NW",  new Vector3( -8.17f, -0.90f,  31.65f),   0.0f),
            ("08_Batch2C_ExteriorTemple/ExtTower_RearInner_NE",  new Vector3(  7.90f, -0.90f,  31.65f),   0.0f),
            ("08_Batch2C_ExteriorTemple/ExtGate_Corner_NW",      new Vector3(-15.77f, -0.90f,  22.80f), 306.2f),
            ("08_Batch2C_ExteriorTemple/ExtGate_Corner_NE",      new Vector3( 16.37f, -0.90f,  22.70f),  48.5f),
            ("10_Batch2D_ExteriorNature/Pine_RearCorner_NE",     new Vector3( 16.82f, -0.90f,  30.41f),  55.0f),
            ("10_Batch2D_ExteriorNature/Rock_SideViaduct_SW",    new Vector3(-20.16f, -0.90f,  -6.39f), 215.0f)
        };
        int userOk = 0;
        foreach (var (p, expPos, expYaw) in userChecks)
        {
            var t = root.transform.Find(p);
            if (t != null && Vector3.Distance(t.position, expPos) < 0.02f && Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, expYaw)) < 0.2f) userOk++;
            else { sb.AppendLine($"USER_EDIT_DRIFT: {p}"); pass = false; }
        }
        sb.AppendLine($"USER_MANUAL_EDITS_PRESERVED={userOk}/{userChecks.Length}");

        // 4. Authoritative Back Wall Colliders, 7 Spawns, LowCover Rays & NavMesh SHA-256
        var nBack = root.transform.Find("02_NorthTerrace/Wall_North_Back/Wall_North_Back_Collider")?.GetComponent<BoxCollider>();
        var sBack = root.transform.Find("04_SouthTerrace_FrontStairs/Wall_South_Back/Wall_South_Back_Collider")?.GetComponent<BoxCollider>();
        bool backColsOk = nBack != null && nBack.enabled && sBack != null && sBack.enabled;
        sb.AppendLine($"BACK_WALL_COLLIDERS_INTACT={backColsOk}");
        if (!backColsOk) pass = false;

        int spawnsOk = 0;
        foreach (var sn in new[] { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" })
        {
            var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == sn);
            if (go == null) { pass = false; continue; }
            var p = go.transform.position;
            bool hit = Physics.Raycast(new Vector3(p.x, 2.50f, p.z), Vector3.down, out var rh, 4.0f);
            bool nav = NavMesh.SamplePosition(new Vector3(p.x, 1.50f, p.z), out var nh, 0.75f, NavMesh.AllAreas);
            if (hit && Mathf.Abs(rh.point.y - 1.50f) <= 0.01f && nav && Mathf.Abs(nh.position.y - 1.50f) <= 0.15f) spawnsOk++;
            else pass = false;
        }
        sb.AppendLine($"SPAWNS_VALIDATED={spawnsOk}/7");

        string hCg = Sha256("Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset");
        string hV2 = Sha256("Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset");
        bool navMatch = hCg == ExpectedCgNav && hV2 == ExpectedV2Nav;
        sb.AppendLine($"NAVMESH_CG_UNCHANGED={hCg == ExpectedCgNav} NAVMESH_V2_UNCHANGED={hV2 == ExpectedV2Nav}");
        if (!navMatch) pass = false;

        var routes = new (string n, Vector3 a, Vector3 b)[]
        {
            ("BlueC->Center", new Vector3(0, 1.5f, -17), new Vector3(0, 0, -4.5f)),
            ("RedC->Center",  new Vector3(0, 1.5f,  17), new Vector3(0, 0,  4.5f)),
            ("BlueL->RedR",   new Vector3(-7, 1.5f, -17), new Vector3(7, 1.5f, 17)),
            ("RedL->BlueR",   new Vector3(-7, 1.5f,  17), new Vector3(7, 1.5f, -17))
        };
        int routesOk = 0; var lens = new List<float>();
        foreach (var r in routes)
        {
            var path = new NavMeshPath();
            bool ok = NavMesh.CalculatePath(r.a, r.b, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            float l = 0f; for (int i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            lens.Add(l); if (ok) routesOk++;
        }
        sb.AppendLine($"ROUTES_COMPLETE={routesOk}/4 BLUE_RED_DELTA={Mathf.Abs(lens[0] - lens[1]):F2}m");
        if (routesOk != 4 || Mathf.Abs(lens[0] - lens[1]) > 0.10f) pass = false;

        // 5. Save Scene ONLY if ALL checks pass
        if (pass)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            sb.AppendLine($"SCENE_SAVED={saved} isDirtyAfterSave={scene.isDirty}");
            if (!saved) pass = false;
        }
        else sb.AppendLine("SCENE_SAVED=False");

        // 6. Re-capture all 5 Official Deliverables
        Shot("62b01_01_rearpool_overall.png",       new Vector3( 0.0f,  8.2f, 15.2f), new Vector3(  0.0f, 1.4f, 29.0f), 62f, 1400, 880, false);
        Shot("62b01_02_left_retaining_closeup.png", new Vector3(-4.5f,  4.2f, 21.8f), new Vector3(-10.0f, 0.9f, 29.6f), 50f, 1400, 880, false);
        Shot("62b01_03_right_retaining_closeup.png",new Vector3( 4.5f,  4.2f, 21.8f), new Vector3( 10.0f, 0.9f, 29.6f), 50f, 1400, 880, false);
        Shot("62b01_04_rocky_bank_closeup.png",     new Vector3( 6.8f,  3.6f, 22.0f), new Vector3( 11.8f, 0.2f, 26.8f), 52f, 1400, 880, false);
        Shot("62b01_05_topdown_rearpool.png",       new Vector3( 0.0f, 40.0f, 26.2f), new Vector3(  0.0f, 0.0f, 26.2f), 60f, 1400, 950, true);

        sb.AppendLine($"OVERALL_QA_PASS={pass}");
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        return $"QA_62B01_DONE pass={pass} totalTris={totalTris} addedTris={newTris} shadowTris={newShadowTris} MRs={totalMR} dirty={scene.isDirty}";
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }

    private static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h, bool orthoTop)
    {
        var go = new GameObject("__62B01QACam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.2f; c.farClipPlane = 300f;
        if (orthoTop) { c.orthographic = true; c.orthographicSize = 14.5f; }
        else { c.orthographic = false; c.fieldOfView = fov; }
        c.transform.position = pos; c.transform.LookAt(look, orthoTop ? Vector3.forward : Vector3.up);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(Dir, file), t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }
}

return Step62B01QA.ValidateSaveAndCapture();
