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

public static class Step62B0QA
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string ReportPath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b0_qa_report.txt";
    private const string ExpectedCgNav = "3AAB78E3B23E8771018B378D0BF5BDA95647221206554D4CFBFA65D7023BE725";
    private const string ExpectedV2Nav = "F57A3B7E9E16B64B7997B2704C5133CC5AD175AA533210BCDB759E97E760E7F9";

    public static string ValidateSaveAndCapture()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        bool pass = true;

        var root = GameObject.Find("CrystalGardenArena");
        var b0 = GameObject.Find("CrystalGardenArena/07_Batch2B_PlayableArchitecture/10_Step62B0_InteriorArchitecture");
        if (root == null || b0 == null) throw new Exception("Missing arena or Step62B0 root!");

        // 1. Triangles, MeshRenderers, ShadowCasters & Shader/Material Integrity
        long totalTris = 0, cgTris = 0, b0Tris = 0, b0ShadowTris = 0;
        int totalMR = 0, cgMR = 0, b0MR = 0, badMats = 0, nullMeshes = 0;
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!mr.enabled) continue;
            totalMR++;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) { nullMeshes++; continue; }
            long t = mf.sharedMesh.triangles.Length / 3;
            totalTris += t;
            if (mr.transform.IsChildOf(root.transform)) { cgTris += t; cgMR++; }
            if (mr.transform.IsChildOf(b0.transform))
            {
                b0Tris += t; b0MR++;
                if (mr.shadowCastingMode != ShadowCastingMode.Off) b0ShadowTris += t;
            }
            foreach (var m in mr.sharedMaterials)
            {
                if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("Error"))
                {
                    badMats++;
                    sb.AppendLine($"BAD_MAT: {mr.name} mat={m?.name} shader={m?.shader?.name}");
                }
            }
        }
        sb.AppendLine($"TRIS_ALL={totalTris} (baseline=1403557, delta=+{totalTris - 1403557}) CG_TRIS={cgTris}");
        sb.AppendLine($"STEP62B0_TRIS={b0Tris} STEP62B0_SHADOW_CASTING_TRIS={b0ShadowTris} MR_ALL={totalMR} (baseline=260, delta={totalMR - 260}) MR_CG={cgMR} MR_62B0={b0MR}");
        sb.AppendLine($"BAD_MATS={badMats} NULL_MESHES={nullMeshes}");
        if (badMats > 0 || nullMeshes > 0) pass = false;

        // 2. Zero Active Colliders & Zero NavMesh Components inside 10_Step62B0_InteriorArchitecture
        int b0ActiveCols = b0.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
        int b0NavComps = b0.GetComponentsInChildren<NavMeshObstacle>(true).Length + b0.GetComponentsInChildren<Unity.AI.Navigation.NavMeshModifier>(true).Length;
        sb.AppendLine($"STEP62B0_ACTIVE_COLLIDERS={b0ActiveCols} STEP62B0_NAV_COMPS={b0NavComps}");
        if (b0ActiveCols != 0 || b0NavComps != 0) pass = false;

        // 3. Geometry Bounds Assertions (Facade |Z|>=11.75, StoneFloor <= 0.045 / 1.540, MainPath <= 0.095)
        int geomFails = 0;
        foreach (var mr in b0.transform.Find("01_UnderBalconyFacades").GetComponentsInChildren<MeshRenderer>(false))
        {
            if (!mr.transform.parent.name.StartsWith("BalconyFacade_")) continue;
            var b = mr.bounds;
            float minAbsZ = Mathf.Min(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
            if (minAbsZ < 11.75f || b.max.y > 1.52f)
            {
                geomFails++;
                sb.AppendLine($"FACADE_BOUNDS_FAIL: {mr.transform.parent.name} min={b.min:F3} max={b.max:F3}");
            }
        }
        foreach (var mr in b0.transform.Find("02_InteriorStoneFloors").GetComponentsInChildren<MeshRenderer>(false))
        {
            var b = mr.bounds;
            bool isTerrace = mr.transform.parent.name.Contains("Terrace");
            float limitY = isTerrace ? 1.545f : 0.045f;
            if (b.max.y > limitY)
            {
                geomFails++;
                sb.AppendLine($"FLOOR_BOUNDS_FAIL: {mr.transform.parent.name} maxY={b.max.y:F3} > {limitY:F3}");
            }
        }
        foreach (var mr in b0.transform.Find("03_CeremonialMainPath").GetComponentsInChildren<MeshRenderer>(false))
        {
            var b = mr.bounds;
            if (b.max.y > 0.095f)
            {
                geomFails++;
                sb.AppendLine($"PATH_BOUNDS_FAIL: {mr.transform.parent.name} maxY={b.max.y:F3} > 0.095");
            }
        }
        sb.AppendLine($"GEOMETRY_BOUNDS_FAILS={geomFails}");
        if (geomFails > 0) pass = false;

        // 4. Authoritative Stair & Terrace Colliders Intact + Ramp Raycasts
        string[] reqCols = {
            "02_NorthTerrace/Terrace_North_Main", "02_NorthTerrace/Terrace_North_CenterBalcony",
            "04_SouthTerrace_FrontStairs/Terrace_South_Main", "04_SouthTerrace_FrontStairs/Terrace_South_CenterBalcony",
            "03_BackStairs/BackStair_NW/BackStair_NW_CollisionRamp", "03_BackStairs/BackStair_NE/BackStair_NE_CollisionRamp",
            "04_SouthTerrace_FrontStairs/FrontStair_SW/FrontStair_SW_CollisionRamp", "04_SouthTerrace_FrontStairs/FrontStair_SE/FrontStair_SE_CollisionRamp",
            "03_BackStairs/BackStair_NW/BackStair_NW_Parapet_Left", "03_BackStairs/BackStair_NW/BackStair_NW_Parapet_Right",
            "03_BackStairs/BackStair_NE/BackStair_NE_Parapet_Left", "03_BackStairs/BackStair_NE/BackStair_NE_Parapet_Right",
            "04_SouthTerrace_FrontStairs/FrontStair_SW/FrontStair_SW_Parapet_Left", "04_SouthTerrace_FrontStairs/FrontStair_SW/FrontStair_SW_Parapet_Right",
            "04_SouthTerrace_FrontStairs/FrontStair_SE/FrontStair_SE_Parapet_Left", "04_SouthTerrace_FrontStairs/FrontStair_SE/FrontStair_SE_Parapet_Right",
            "03_BackStairs/BackStair_NW_InnerSeal/BackStair_NW_InnerSeal_Collider", "03_BackStairs/BackStair_NE_InnerSeal/BackStair_NE_InnerSeal_Collider",
            "04_SouthTerrace_FrontStairs/FrontStair_SW_InnerSeal/FrontStair_SW_InnerSeal_Collider", "04_SouthTerrace_FrontStairs/FrontStair_SE_InnerSeal/FrontStair_SE_InnerSeal_Collider",
            "03_BackStairs/BackStair_NW_OuterShoulder/BackStair_NW_OuterShoulder_Collider", "03_BackStairs/BackStair_NE_OuterShoulder/BackStair_NE_OuterShoulder_Collider",
            "04_SouthTerrace_FrontStairs/FrontStair_SW_OuterShoulder/FrontStair_SW_OuterShoulder_Collider", "04_SouthTerrace_FrontStairs/FrontStair_SE_OuterShoulder/FrontStair_SE_OuterShoulder_Collider"
        };
        int intactCols = 0;
        foreach (var rp in reqCols)
        {
            var t = root.transform.Find(rp);
            var c = t != null ? t.GetComponent<Collider>() : null;
            if (t != null && t.gameObject.activeInHierarchy && c != null && c.enabled) intactCols++;
            else { sb.AppendLine($"MISSING_OR_DISABLED_AUTH_COL: {rp}"); pass = false; }
        }
        sb.AppendLine($"AUTH_COLLIDERS_INTACT={intactCols}/{reqCols.Length}");

        // 5. 7 Spawns + LowCover Raycasts (20/20 + 10/10 + 10/10)
        int spawnsOk = 0;
        foreach (var sn in new[] { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" })
        {
            var go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == sn);
            if (go == null) { pass = false; continue; }
            var p = go.transform.position;
            bool hit = Physics.Raycast(new Vector3(p.x, 2.50f, p.z), Vector3.down, out var rh, 4.0f);
            bool nav = NavMesh.SamplePosition(new Vector3(p.x, 1.50f, p.z), out var nh, 0.75f, NavMesh.AllAreas);
            if (hit && Mathf.Abs(rh.point.y - 1.50f) <= 0.01f && nav && Mathf.Abs(nh.position.y - 1.50f) <= 0.15f) spawnsOk++;
            else { sb.AppendLine($"SPAWN_FAIL: {sn} rayY={(hit?rh.point.y:-99):F3} navY={(nav?nh.position.y:-99):F3}"); pass = false; }
        }
        sb.AppendLine($"SPAWNS_VALIDATED={spawnsOk}/7");

        int blk = 0, torso = 0, over = 0;
        foreach (float sgn in new[] { -1f, 1f })
        foreach (float z in new[] { -2.2f, -0.89f, 0f, 0.89f, 2.2f })
        {
            foreach (float y in new[] { 0.45f, 0.85f })
                if (Physics.Raycast(new Vector3(sgn * 5f, y, z), new Vector3(sgn, 0, 0), out var h, 6f) && h.collider.name.StartsWith("LowCover")) blk++;
            if (Physics.Linecast(new Vector3(sgn * 5f, 0.95f, z), new Vector3(sgn * 10.2f, 0.95f, z), out var h2) && h2.collider.name.StartsWith("LowCover")) torso++;
            if (!Physics.Linecast(new Vector3(sgn * 5f, 1.35f, z), new Vector3(sgn * 10.2f, 1.35f, z))) over++;
        }
        sb.AppendLine($"LOWCOVER_BLOCK={blk}/20 TORSO_BLOCK={torso}/10 OVERCOVER_CLEAR={over}/10");
        if (blk != 20 || torso != 10 || over != 10) pass = false;

        // 6. NavMesh SHA-256 Invariance + 6 Route Symmetry Checks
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
            ("RedL->BlueR",   new Vector3(-7, 1.5f,  17), new Vector3(7, 1.5f, -17)),
            ("BlueSW->NE",    new Vector3(-7, 1.5f, -17), new Vector3(7, 1.5f, 17)),
            ("RedNW->SE",     new Vector3(-7, 1.5f,  17), new Vector3(7, 1.5f, -17))
        };
        int routesOk = 0;
        var lens = new List<float>();
        foreach (var r in routes)
        {
            var path = new NavMeshPath();
            bool ok = NavMesh.CalculatePath(r.a, r.b, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            float l = 0f;
            for (int i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            lens.Add(l);
            if (ok) routesOk++;
            sb.AppendLine($"  ROUTE {r.n}: ok={ok} len={l:F2}m");
        }
        float delta = Mathf.Abs(lens[0] - lens[1]);
        sb.AppendLine($"ROUTES_COMPLETE={routesOk}/6 BLUE_RED_DELTA={delta:F2}m");
        if (routesOk != 6 || delta > 0.10f) pass = false;

        // 7. Save Scene ONLY if ALL checks pass
        if (pass)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            sb.AppendLine($"SCENE_SAVED={saved} isDirtyAfterSave={scene.isDirty}");
            if (!saved) pass = false;
        }
        else
        {
            sb.AppendLine("SCENE_SAVED=False (blocked by QA failure)");
        }

        // 8. Re-capture all 6 Official Views cleanly
        Shot("62b0_01_blue_terrace_facade.png", new Vector3(0.0f, 2.2f, -4.8f),  new Vector3(0.0f, 1.3f, -13.0f), 58f, 1400, 900, false);
        Shot("62b0_02_red_terrace_facade.png",  new Vector3(0.0f, 2.2f,  4.8f),  new Vector3(0.0f, 1.3f,  13.0f), 58f, 1400, 900, false);
        Shot("62b0_03_interior_stone_floor.png", new Vector3(-9.5f, 4.2f, -9.0f), new Vector3(1.5f, 0.2f,  1.5f), 56f, 1400, 900, false);
        Shot("62b0_04_courtyard_main_path.png",  new Vector3( 2.8f, 3.6f, -11.2f), new Vector3(0.0f, 0.8f,  6.0f), 58f, 1400, 900, false);
        Shot("62b0_05_stairs_and_railings.png",  new Vector3(-2.6f, 3.2f, -5.8f), new Vector3(-7.0f, 1.1f, -12.0f), 54f, 1400, 900, false);
        Shot("62b0_06_overall_topdown.png",      new Vector3( 0.0f, 70.0f,  0.0f), new Vector3(0.0f, 0.0f,  0.0f), 60f, 1400, 1120, true);

        sb.AppendLine($"OVERALL_QA_PASS={pass}");
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        return $"QA_62B0_DONE pass={pass} totalTris={totalTris} addedTris={b0Tris} shadowTris={b0ShadowTris} MRs={totalMR} dirty={scene.isDirty}";
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }

    private static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h, bool orthoTop)
    {
        var go = new GameObject("__62B0QACam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox;
        c.nearClipPlane = 0.2f; c.farClipPlane = 300f;
        if (orthoTop) { c.orthographic = true; c.orthographicSize = 36f; }
        else { c.orthographic = false; c.fieldOfView = fov; }
        c.transform.position = pos;
        c.transform.LookAt(look, orthoTop ? Vector3.forward : Vector3.up);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(Dir, file), t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }
}

return Step62B0QA.ValidateSaveAndCapture();
