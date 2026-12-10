using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class CrystalGardenBatch2D1QA
{
    const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";

    public static string Run()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        bool pass = true;
        var root = GameObject.Find("CrystalGardenArena");

        long total = 0; int mrs = 0; int bad = 0;
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!mr.enabled) continue; mrs++;
            var mf = mr.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) total += mf.sharedMesh.triangles.Length / 3;
            foreach (var m in mr.sharedMaterials) if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("Error")) bad++;
        }
        sb.AppendLine($"TRIS_TOTAL={total} (prev 974717, delta {total - 974717}) MRS={mrs} BAD_SHADERS={bad}");
        if (bad > 0) pass = false;

        int cols = 0, navc = 0, intr = 0;
        foreach (var gn in new[] { "10_Batch2D_ExteriorNature", "11_Batch2D_ArchitectureDressing", "12_Batch2D_TeamBanners" })
        {
            var g = root.transform.Find(gn);
            cols += g.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
            navc += g.GetComponentsInChildren<NavMeshObstacle>(true).Length + g.GetComponentsInChildren<Unity.AI.Navigation.NavMeshModifier>(true).Length;
            foreach (var mr in g.GetComponentsInChildren<MeshRenderer>())
            {
                var b = mr.bounds;
                if (b.max.x > -12f && b.min.x < 12f && b.max.z > -21f && b.min.z < 21f && b.max.y > 0f) { intr++; sb.AppendLine("INTRUSION " + mr.name); }
            }
        }
        int coverIvyCols = root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("CoverIvy_")).Sum(t => t.GetComponentsInChildren<Collider>(true).Count(c => c.enabled));
        sb.AppendLine($"NEW_ACTIVE_COLLIDERS={cols} NAV_COMPONENTS={navc} INTRUSIONS={intr} COVERIVY_ACTIVE_COLLIDERS={coverIvyCols}");
        if (cols + navc + intr + coverIvyCols != 0) pass = false;

        // cover collider authoritative
        foreach (var side in new[] { "West", "East" })
        {
            var lc = GameObject.Find("CrystalGardenArena/07_Batch2B_PlayableArchitecture/02_SymmetricalLowCover/LowCover_" + side);
            var bc = lc.GetComponent<BoxCollider>();
            bool ok = bc.enabled && Mathf.Abs(bc.bounds.size.x - 0.46f) < 0.005f && Mathf.Abs(bc.bounds.size.y - 1.1f) < 0.005f && Mathf.Abs(bc.bounds.size.z - 5.4f) < 0.005f && lc.GetComponent<Unity.AI.Navigation.NavMeshModifier>() != null;
            sb.AppendLine($"LOWCOVER_{side} intact={ok}"); if (!ok) pass = false;
        }
        // ray tests
        int blocked = 0, total1 = 0, clear = 0, total2 = 0, lin = 0, total3 = 0;
        foreach (float sgn in new[] { -1f, 1f })
            foreach (float z in new[] { -2.2f, -0.89f, 0f, 0.89f, 2.2f })
            {
                foreach (float y in new[] { 0.45f, 0.85f })
                { total1++; if (Physics.Raycast(new Vector3(sgn * 5f, y, z), new Vector3(sgn, 0, 0), out var h, 6f) && h.collider.name.StartsWith("LowCover")) blocked++; }
                total3++; if (Physics.Linecast(new Vector3(sgn * 5f, 0.95f, z), new Vector3(sgn * 10.2f, 0.95f, z), out var h2) && h2.collider.name.StartsWith("LowCover")) lin++;
                total2++; if (!Physics.Linecast(new Vector3(sgn * 5f, 1.35f, z), new Vector3(sgn * 10.2f, 1.35f, z))) clear++;
            }
        sb.AppendLine($"COVER_RAYS_BLOCK_Y045_085={blocked}/{total1} AI_TORSO_Y095_BLOCK={lin}/{total3} OVERCOVER_Y135_CLEAR={clear}/{total2}");
        if (blocked != total1 || lin != total3 || clear != total2) pass = false;
        var arch = root.transform.Find("07_Batch2B_PlayableArchitecture/99_UnusedDecor_Archived");
        int archOk = new[] { "CoverSolid_West_South", "CoverSolid_West_North", "CoverSolid_East_South", "CoverSolid_East_North" }.Count(n => { var t = arch.Find(n); return t != null && !t.gameObject.activeSelf; });
        sb.AppendLine($"COVERSOLID_ARCHIVED_INACTIVE={archOk}/4"); if (archOk != 4) pass = false;

        // spawns
        int sp = 0;
        foreach (var n in new[] { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" })
        {
            var go = scene.GetRootGameObjects().First(g => g.name == n); var p = go.transform.position;
            bool hit = Physics.Raycast(new Vector3(p.x, 3f, p.z), Vector3.down, out var rh, 5f);
            bool nav = NavMesh.SamplePosition(new Vector3(p.x, 1.5f, p.z), out var nh, 0.75f, NavMesh.AllAreas);
            if (hit && Mathf.Abs(rh.point.y - 1.5f) < 0.03f && nav && Mathf.Abs(nh.position.y - 1.5f) < 0.12f) sp++;
        }
        sb.AppendLine($"SPAWNS={sp}/7"); if (sp != 7) pass = false;

        string h1 = Sha("Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset"), h2b = Sha("Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset");
        bool hm = h1 == "3AAB78E3B23E8771018B378D0BF5BDA95647221206554D4CFBFA65D7023BE725" && h2b == "F57A3B7E9E16B64B7997B2704C5133CC5AD175AA533210BCDB759E97E760E7F9";
        sb.AppendLine($"NAVMESH_HASHES_UNCHANGED={hm}"); if (!hm) pass = false;
        var pairs = new (string, Vector3, Vector3)[] {
            ("BlueC->C", new Vector3(0,1.5f,-17), new Vector3(0,0,-4.5f)), ("RedC->C", new Vector3(0,1.5f,17), new Vector3(0,0,4.5f)),
            ("BL->RR", new Vector3(-7,1.5f,-17), new Vector3(7,1.5f,17)), ("RL->BR", new Vector3(-7,1.5f,17), new Vector3(7,1.5f,-17)) };
        var lens = new List<float>(); int okr = 0;
        foreach (var (n, a, b) in pairs)
        {
            var path = new NavMeshPath(); bool ok = NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            float l = 0; for (int i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            lens.Add(l); if (ok) okr++; sb.AppendLine($"  ROUTE {n} ok={ok} len={l:F2}");
        }
        sb.AppendLine($"ROUTES={okr}/4 BLUE_RED_DELTA={Mathf.Abs(lens[0] - lens[1]):F2}");
        if (okr != 4 || Mathf.Abs(lens[0] - lens[1]) > 0.1f || Mathf.Abs(lens[2] - lens[3]) > 0.1f) pass = false;

        if (pass) { EditorSceneManager.MarkSceneDirty(scene); sb.AppendLine($"SCENE_SAVED={EditorSceneManager.SaveScene(scene)} dirty={scene.isDirty}"); }
        else sb.AppendLine("SCENE_SAVED=False (QA failed)");

        Shot("b2d1_topdown.png", new Vector3(0, 70, 0), new Vector3(0, 0, 0), 60, 1400, 1120, true);
        Shot("b2d1_perspective.png", new Vector3(-28, 22, -34), new Vector3(0, 2, 2), 55, 1400, 900, false);
        Shot("b2d1_blue_spawn.png", new Vector3(1.4f, 4.78f, -21.95f), new Vector3(0, 3.5f, 25), 60, 1400, 800, false);
        Shot("b2d1_red_spawn.png", new Vector3(-1.4f, 4.7f, 21.95f), new Vector3(0, 3.5f, -25), 60, 1400, 800, false);
        Shot("b2d1_closeup_cover.png", new Vector3(-11.2f, 2.8f, 5.2f), new Vector3(-6f, 0.6f, -1.5f), 50, 1400, 900, false);
        Shot("b2d1_closeup_banner_north.png", new Vector3(0, 4.5f, 22.5f), new Vector3(0, 5f, 30f), 50, 1400, 900, false);
        Shot("b2d1_closeup_banner_south.png", new Vector3(0, 4.5f, -22.5f), new Vector3(0, 5f, -30f), 50, 1400, 900, false);
        Shot("b2d1_closeup_ivy_rock.png", new Vector3(11f, 5f, 21f), new Vector3(17f, 3f, 31f), 55, 1400, 900, false);
        sb.AppendLine("OVERALL_PASS=" + pass);
        File.WriteAllText(Path.Combine(Dir, "scratch", "batch2d1_qa_report.txt"), sb.ToString());
        return $"QA pass={pass} tris={total} dirty={scene.isDirty}";
    }

    static string Sha(string p) { using var s = SHA256.Create(); using var f = File.OpenRead(p); return BitConverter.ToString(s.ComputeHash(f)).Replace("-", ""); }

    static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h, bool top)
    {
        var go = new GameObject("__cam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.nearClipPlane = 0.2f; c.farClipPlane = 300f; c.clearFlags = CameraClearFlags.Skybox;
        c.transform.position = pos; c.transform.LookAt(look, top ? Vector3.forward : Vector3.up);
        var rt = new RenderTexture(w, h, 24); var prev = RenderTexture.active; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(Dir, file), t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }
}

return CrystalGardenBatch2D1QA.Run();

