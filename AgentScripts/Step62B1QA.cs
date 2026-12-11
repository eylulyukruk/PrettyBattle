using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Step62B1QA
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string BaselinePath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b1_baseline_transforms.txt";
    private const string ReportPath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b1_qa_report.txt";
    private const string ExpectedCgNav = "3AAB78E3B23E8771018B378D0BF5BDA95647221206554D4CFBFA65D7023BE725";
    private const string ExpectedV2Nav = "F57A3B7E9E16B64B7997B2704C5133CC5AD175AA533210BCDB759E97E760E7F9";

    public static string ValidateAndSave()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        bool pass = true;

        // 1. Strict 2,285-Object Transform & Hierarchy Preservation Audit
        var baselineLines = File.ReadAllLines(BaselinePath, Encoding.UTF8)
            .Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        var baseMap = new Dictionary<string, List<string>>();
        foreach (var line in baselineLines)
        {
            int idx = line.IndexOf('|');
            string key = line.Substring(0, idx);
            if (!baseMap.TryGetValue(key, out var list)) { list = new List<string>(); baseMap[key] = list; }
            list.Add(line);
        }

        var currentLines = new List<string>();
        foreach (var r in scene.GetRootGameObjects()) DumpTransforms(r.transform, "", currentLines);

        var currMap = new Dictionary<string, List<string>>();
        foreach (var line in currentLines)
        {
            int idx = line.IndexOf('|');
            string key = line.Substring(0, idx);
            if (!currMap.TryGetValue(key, out var list)) { list = new List<string>(); currMap[key] = list; }
            list.Add(line);
        }

        int missing = 0, unauthorizedChange = 0, unexpectedNew = 0, allowlistedLightRot = 0, allowlistedProbe = 0;
        foreach (var kv in baseMap)
        {
            if (!currMap.TryGetValue(kv.Key, out var cList))
            {
                missing += kv.Value.Count;
                sb.AppendLine($"MISSING_OBJ: {kv.Key}");
                continue;
            }
            if (kv.Key == "Directional Light")
            {
                var bp = kv.Value[0].Split('|');
                var cp = cList[0].Split('|');
                if (bp[1] == cp[1] && bp[2] == cp[2] && bp[4] == cp[4]) allowlistedLightRot++;
                else { unauthorizedChange++; sb.AppendLine($"BAD_LIGHT_CHANGE: {cList[0]}"); }
                continue;
            }
            if (kv.Value.Count != cList.Count)
            {
                unauthorizedChange += Math.Abs(kv.Value.Count - cList.Count);
                sb.AppendLine($"COUNT_MISMATCH: {kv.Key} base={kv.Value.Count} curr={cList.Count}");
                continue;
            }
            for (int i = 0; i < kv.Value.Count; i++)
            {
                if (kv.Value[i] != cList[i])
                {
                    unauthorizedChange++;
                    sb.AppendLine($"TRANSFORM_DRIFT: {kv.Key}\n  BASE: {kv.Value[i]}\n  CURR: {cList[i]}");
                }
            }
        }
        foreach (var kv in currMap)
        {
            if (!baseMap.ContainsKey(kv.Key))
            {
                if (kv.Key == "RP_CrystalGarden_Center") allowlistedProbe++;
                else { unexpectedNew += kv.Value.Count; sb.AppendLine($"UNEXPECTED_NEW: {kv.Key}"); }
            }
        }

        sb.AppendLine($"BASELINE_COUNT={baselineLines.Count} CURRENT_COUNT={currentLines.Count}");
        sb.AppendLine($"MISSING_OBJS={missing} UNAUTHORIZED_CHANGES={unauthorizedChange} UNEXPECTED_NEW={unexpectedNew} ALLOWLIST_LIGHT={allowlistedLightRot} ALLOWLIST_PROBE={allowlistedProbe}");
        if (missing != 0 || unauthorizedChange != 0 || unexpectedNew != 0 || allowlistedLightRot != 1 || allowlistedProbe != 1) pass = false;

        // Verify ReflectionProbe has 0 colliders & 0 MeshRenderers
        var rpGo = GameObject.Find("RP_CrystalGarden_Center");
        bool rpClean = rpGo != null && rpGo.GetComponent<ReflectionProbe>() != null &&
                       rpGo.GetComponentsInChildren<Collider>(true).Length == 0 &&
                       rpGo.GetComponentsInChildren<MeshRenderer>(true).Length == 0;
        sb.AppendLine($"REFLECTION_PROBE_CLEAN={rpClean}");
        if (!rpClean) pass = false;

        // 2. Arena Geometry, Bounds & Material/Shader Health
        var arena = GameObject.Find("CrystalGardenArena");
        long cgTris = 0; int cgMR = 0, badMats = 0, nullMeshes = 0;
        Bounds allBounds = new Bounds(Vector3.zero, Vector3.zero); bool hasB = false;
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!mr.enabled) continue;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) { nullMeshes++; continue; }
            long t = mf.sharedMesh.triangles.Length / 3;
            if (arena != null && mr.transform.IsChildOf(arena.transform))
            {
                cgTris += t; cgMR++;
                if (!hasB) { allBounds = mr.bounds; hasB = true; } else allBounds.Encapsulate(mr.bounds);
            }
            foreach (var m in mr.sharedMaterials)
                if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("Error"))
                { badMats++; sb.AppendLine($"BAD_MAT: {mr.name}"); }
        }
        bool skyOk = RenderSettings.skybox != null && RenderSettings.skybox.shader != null &&
                     RenderSettings.skybox.shader.isSupported && RenderSettings.skybox.shader.name == "CrystalGarden/URP/StylizedDaytimeSky";
        var vol = GameObject.Find("Global Volume")?.GetComponent<Volume>();
        bool volOk = vol != null && vol.sharedProfile != null && AssetDatabase.GetAssetPath(vol.sharedProfile).EndsWith("VP_CrystalGarden_Daytime.asset");

        sb.AppendLine($"CG_TRIS={cgTris} CG_MR={cgMR} BOUNDS_MIN={allBounds.min:F2} BOUNDS_MAX={allBounds.max:F2}");
        sb.AppendLine($"BAD_MATS={badMats} NULL_MESHES={nullMeshes} SKYBOX_OK={skyOk} VOLUME_OK={volOk}");
        if (cgTris != 2636206 || cgMR != 298 || badMats != 0 || nullMeshes != 0 || !skyOk || !volOk) pass = false;

        // 3. NavMesh SHA-256, 7 Spawns & 4 Routes
        string hCg = Sha256("Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset");
        string hV2 = Sha256("Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset");
        bool navMatch = hCg == ExpectedCgNav && hV2 == ExpectedV2Nav;
        sb.AppendLine($"NAVMESH_CG_UNCHANGED={hCg == ExpectedCgNav} NAVMESH_V2_UNCHANGED={hV2 == ExpectedV2Nav}");
        if (!navMatch) pass = false;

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

        // 4. Verify all mandatory screenshots exist
        string[] shots = {
            "62b1_before_elevated.png", "62b1_before_perimeter_sky.png", "62b1_before_tps_gamecam.png",
            "62b1_01_elevated.png", "62b1_01b_elevated_front.png", "62b1_02_blue_spawn.png",
            "62b1_03_red_spawn.png", "62b1_04_central_courtyard.png", "62b1_05_waterfalls_pools.png",
            "62b1_06_outer_perimeter_sky.png", "62b1_07_tps_game_camera.png"
        };
        int shotsOk = shots.Count(s => File.Exists(Path.Combine(Dir, s)) && new FileInfo(Path.Combine(Dir, s)).Length > 10000);
        sb.AppendLine($"SCREENSHOTS_VERIFIED={shotsOk}/{shots.Length}");
        if (shotsOk != shots.Length) pass = false;

        // 5. Save Scene ONLY if ALL checks pass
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
        return $"QA_62B1_DONE pass={pass} missing={missing} unauth={unauthorizedChange} cgTris={cgTris} dirty={scene.isDirty}";
    }

    private static void DumpTransforms(Transform t, string prefix, List<string> list)
    {
        string p = string.IsNullOrEmpty(prefix) ? t.name : prefix + "/" + t.name;
        list.Add($"{p}|{t.gameObject.activeSelf}|{t.localPosition.x:F4},{t.localPosition.y:F4},{t.localPosition.z:F4}|{t.localRotation.x:F5},{t.localRotation.y:F5},{t.localRotation.z:F5},{t.localRotation.w:F5}|{t.localScale.x:F4},{t.localScale.y:F4},{t.localScale.z:F4}");
        for (int i = 0; i < t.childCount; i++) DumpTransforms(t.GetChild(i), p, list);
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }
}

return Step62B1QA.ValidateAndSave();
