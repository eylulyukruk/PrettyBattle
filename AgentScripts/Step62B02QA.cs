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

public static class Step62B02QA
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string ReportPath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b02_qa_report.txt";
    private const string ExpectedCgNav = "3AAB78E3B23E8771018B378D0BF5BDA95647221206554D4CFBFA65D7023BE725";
    private const string ExpectedV2Nav = "F57A3B7E9E16B64B7997B2704C5133CC5AD175AA533210BCDB759E97E760E7F9";

    public static string ValidateAndSave()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        bool pass = true;

        var root = GameObject.Find("CrystalGardenArena");
        var g6201 = GameObject.Find("CrystalGardenArena/13_Step62B01_RearPoolPolish");
        var gNew = GameObject.Find("CrystalGardenArena/14_Step62B02_SidePoolEdges");
        if (root == null || g6201 == null || gNew == null)
            throw new Exception("Missing CrystalGardenArena, 13_Step62B01_RearPoolPolish, or 14_Step62B02_SidePoolEdges!");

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
        sb.AppendLine($"TRIS_ALL={totalTris} (baseline_62b01=1964789, netDelta=+{totalTris - 1964789}) CG_TRIS={cgTris}");
        sb.AppendLine($"STEP62B02_TRIS={newTris} STEP62B02_SHADOW_TRIS={newShadowTris} MR_ALL={totalMR} (baseline_62b01=254, netDelta=+{totalMR - 254}) MR_NEW={newMR}");
        sb.AppendLine($"BAD_MATS={badMats} NULL_MESHES={nullMeshes}");
        if (badMats > 0 || nullMeshes > 0 || newMR != 28 || newShadowTris != 0) pass = false;

        // 2. Verify all 14 legacy side curbs hidden non-destructively & 0 colliders
        var curbGroup = root.transform.Find("06_ExteriorWaterCanals/OuterCanalCurbs");
        int legacySideCount = 0, legacySideHidden = 0, legacySideWithCol = 0;
        int allOuterCurbsRemainingVisible = 0;
        if (curbGroup != null)
        {
            foreach (Transform c in curbGroup)
            {
                var mr = c.GetComponent<MeshRenderer>();
                if (mr != null && mr.enabled) allOuterCurbsRemainingVisible++;
                if (c.name.StartsWith("WestMoat_Curb_") || c.name.StartsWith("EastMoat_Curb_"))
                {
                    legacySideCount++;
                    if (mr != null && !mr.enabled) legacySideHidden++;
                    else sb.AppendLine($"VISIBLE_SIDE_CURB: {c.name}");
                    if (c.GetComponent<Collider>() != null) legacySideWithCol++;
                }
            }
        }
        sb.AppendLine($"LEGACY_SIDE_CURBS_HIDDEN={legacySideHidden}/{legacySideCount} LEGACY_SIDE_COLS={legacySideWithCol} ALL_OUTER_CURBS_VISIBLE={allOuterCurbsRemainingVisible}");
        if (legacySideCount != 14 || legacySideHidden != 14 || legacySideWithCol != 0 || allOuterCurbsRemainingVisible != 0) pass = false;

        // 3. Zero Active Colliders, Zero NavMesh Comps, Layer 2, Playable Boundary Check
        int newActiveCols = gNew.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        int newNavComps = gNew.GetComponentsInChildren<NavMeshObstacle>(true).Length +
                          gNew.GetComponentsInChildren<Unity.AI.Navigation.NavMeshModifier>(true).Length;
        int nonLayer2 = gNew.GetComponentsInChildren<MeshRenderer>(true).Count(mr => mr.gameObject.layer != 2);
        int xIntrusions = 0;
        foreach (var mr in gNew.GetComponentsInChildren<MeshRenderer>(false))
        {
            var b = mr.bounds;
            float closestAbsX = (b.min.x <= 0f && b.max.x >= 0f) ? 0f : Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            if (closestAbsX < 12.15f)
            {
                xIntrusions++;
                sb.AppendLine($"X_INTRUSION: {mr.transform.parent.name} closestAbsX={closestAbsX:F2} min={b.min:F2} max={b.max:F2}");
            }
        }
        sb.AppendLine($"STEP62B02_ACTIVE_COLLIDERS={newActiveCols} NAV_COMPS={newNavComps} NON_LAYER2={nonLayer2} X_INTRUSIONS={xIntrusions}");
        if (newActiveCols != 0 || newNavComps != 0 || nonLayer2 != 0 || xIntrusions != 0) pass = false;

        // 4. Verify Step 62B.0.1 untouched
        int g6201MRs = g6201.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled);
        int g6201Cols = g6201.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        bool s6201Ok = g6201.transform.childCount == 3 && g6201MRs == 16 && g6201Cols == 0;
        sb.AppendLine($"STEP62B01_UNTOUCHED={s6201Ok} (groups={g6201.transform.childCount}, MRs={g6201MRs}, cols={g6201Cols})");
        if (!s6201Ok) pass = false;

        // 5. Verify User's Manual Scene Edits Preserved 100%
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

        // 6. Authoritative Back Wall Colliders, LowCover Raycasts, 7 Spawns & NavMesh SHA-256
        var nBack = root.transform.Find("02_NorthTerrace/Wall_North_Back/Wall_North_Back_Collider")?.GetComponent<BoxCollider>();
        var sBack = root.transform.Find("04_SouthTerrace_FrontStairs/Wall_South_Back/Wall_South_Back_Collider")?.GetComponent<BoxCollider>();
        bool backColsOk = nBack != null && nBack.enabled && sBack != null && sBack.enabled;
        sb.AppendLine($"BACK_WALL_COLLIDERS_INTACT={backColsOk}");
        if (!backColsOk) pass = false;

        int coverHits = 0;
        var lcW = root.transform.Find("06_LowCover_And_Mid/LowCover_West")?.GetComponent<BoxCollider>()
                  ?? UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(b => b.name == "LowCover_West");
        var lcE = root.transform.Find("06_LowCover_And_Mid/LowCover_East")?.GetComponent<BoxCollider>()
                  ?? UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(b => b.name == "LowCover_East");
        if (lcW != null && lcE != null)
        {
            var bw = lcW.bounds; var be = lcE.bounds;
            for (int iz = 0; iz < 5; iz++)
            {
                float t = 0.1f + 0.2f * iz;
                float zw = Mathf.Lerp(bw.min.z, bw.max.z, t);
                float ze = Mathf.Lerp(be.min.z, be.max.z, t);
                foreach (float ty in new[] { 0.35f, 0.70f })
                {
                    float yw = Mathf.Lerp(bw.min.y, bw.max.y, ty);
                    float ye = Mathf.Lerp(be.min.y, be.max.y, ty);
                    if (Physics.Raycast(new Vector3(bw.min.x - 2.0f, yw, zw), Vector3.right, out var hW, 4.0f) && hW.collider == lcW) coverHits++;
                    if (Physics.Raycast(new Vector3(be.max.x + 2.0f, ye, ze), Vector3.left,  out var hE, 4.0f) && hE.collider == lcE) coverHits++;
                }
            }
        }
        sb.AppendLine($"LOWCOVER_BLOCK={coverHits}/20");
        if (coverHits != 20) pass = false;

        int spawnsOk = 0;
        foreach (var sn in new[] { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" })
        {
            var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == sn);
            if (go == null) { pass = false; continue; }
            var p = go.transform.position;
            bool hit = Physics.Raycast(new Vector3(p.x, 2.50f, p.z), Vector3.down, out var rh, 4.0f);
            bool nav = NavMesh.SamplePosition(new Vector3(p.x, 1.50f, p.z), out var nh, 0.75f, NavMesh.AllAreas);
            if (hit && Mathf.Abs(rh.point.y - 1.50f) <= 0.01f && nav && Mathf.Abs(nh.position.y - 1.50f) <= 0.15f) spawnsOk++;
            else { sb.AppendLine($"SPAWN_FAIL: {sn}"); pass = false; }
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

        // 7. Verify all 8 BEFORE + AFTER screenshots exist on disk
        string[] shots = {
            "62b02_before_north_side.png",
            "62b02_before_south_side.png",
            "62b02_before_strip_closeup.png",
            "62b02_01_after_north_side.png",
            "62b02_02_after_south_side.png",
            "62b02_03_after_strip_closeup.png",
            "62b02_04_topdown_all_edges.png",
            "62b02_05_corner_transition.png"
        };
        int shotsOk = shots.Count(s => File.Exists(Path.Combine(Dir, s)) && new FileInfo(Path.Combine(Dir, s)).Length > 10000);
        sb.AppendLine($"SCREENSHOTS_VERIFIED={shotsOk}/{shots.Length}");
        if (shotsOk != shots.Length) pass = false;

        // 8. Save Scene ONLY if ALL checks pass
        if (pass)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            sb.AppendLine($"SCENE_SAVED={saved} isDirtyAfterSave={scene.isDirty}");
            if (!saved || scene.isDirty) pass = false;
        }
        else sb.AppendLine("SCENE_SAVED=False");

        sb.AppendLine($"OVERALL_QA_PASS={pass}");
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        return $"QA_62B02_DONE pass={pass} totalTris={totalTris} addedTris={newTris} shadowTris={newShadowTris} MRs={totalMR} hiddenCurbs={legacySideHidden}/14 dirty={scene.isDirty}";
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }
}

return Step62B02QA.ValidateAndSave();
