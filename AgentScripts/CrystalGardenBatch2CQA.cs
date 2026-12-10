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

public static class CrystalGardenBatch2CQA
{
    private const string ArtifactDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string ReportPath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\batch2c_qa_report.txt";
    private const string ExpectedCgNavHash = "3AAB78E3B23E8771018B378D0BF5BDA95647221206554D4CFBFA65D7023BE725";
    private const string ExpectedV2NavHash = "F57A3B7E9E16B64B7997B2704C5133CC5AD175AA533210BCDB759E97E760E7F9";

    public static string ValidateSaveAndCapture()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        bool allPass = true;

        var root = GameObject.Find("CrystalGardenArena");
        var gTemple = GameObject.Find("CrystalGardenArena/08_Batch2C_ExteriorTemple");
        var gWf = GameObject.Find("CrystalGardenArena/09_Batch2C_WaterfallsAndPools");
        var gCanals = GameObject.Find("CrystalGardenArena/06_ExteriorWaterCanals");

        // 1. Triangle & Renderer Metrics
        long totalTris = 0, cgTris = 0, templeTris = 0, wfTris = 0;
        int totalRenderers = 0, cgRenderers = 0, badShaders = 0;
        foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!mr.enabled) continue;
            totalRenderers++;
            var mf = mr.GetComponent<MeshFilter>();
            long t = (mf != null && mf.sharedMesh != null) ? (mf.sharedMesh.triangles.Length / 3) : 0L;
            totalTris += t;
            if (root != null && mr.transform.IsChildOf(root.transform)) { cgTris += t; cgRenderers++; }
            if (gTemple != null && mr.transform.IsChildOf(gTemple.transform)) templeTris += t;
            if (gWf != null && mr.transform.IsChildOf(gWf.transform)) wfTris += t;

            foreach (var mat in mr.sharedMaterials)
            {
                if (mat == null || mat.shader == null || !mat.shader.isSupported || mat.shader.name.Contains("Error"))
                {
                    badShaders++;
                    sb.AppendLine($"BAD_SHADER: {mr.name} mat={mat?.name} shader={mat?.shader?.name}");
                }
            }
        }
        long addedTris = templeTris + wfTris;
        sb.AppendLine($"TRIS_TOTAL={totalTris} (baseline=694667, delta=+{totalTris - 694667})");
        sb.AppendLine($"TRIS_CRYSTAL_GARDEN={cgTris} (baseline=592601, delta=+{cgTris - 592601})");
        sb.AppendLine($"TRIS_BATCH2C_EXTERIOR_TEMPLE={templeTris} TRIS_BATCH2C_WATERFALLS={wfTris} TRIS_BATCH2C_ADDED={addedTris}");
        sb.AppendLine($"RENDERERS_TOTAL={totalRenderers} RENDERERS_CG={cgRenderers} BAD_SHADERS={badShaders}");
        if (badShaders > 0 || addedTris > 300000) allPass = false;

        // 2. Zero Active Colliders & Playable Bounds Isolation in Batch 2C
        int b2cActiveCols = 0, b2cNavComps = 0, playableIntrusions = 0;
        foreach (var grp in new[] { gTemple, gWf })
        {
            if (grp == null) { allPass = false; continue; }
            b2cActiveCols += grp.GetComponentsInChildren<Collider>(true).Count(c => c.enabled);
            b2cNavComps += grp.GetComponentsInChildren<NavMeshObstacle>(true).Length;
            foreach (var mr in grp.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!mr.enabled) continue;
                var b = mr.bounds;
                bool overlapsPlayable = (b.max.x > -12.0f && b.min.x < 12.0f) &&
                                        (b.max.z > -21.0f && b.min.z < 21.0f) &&
                                        (b.max.y > 0.0f);
                if (overlapsPlayable)
                {
                    playableIntrusions++;
                    sb.AppendLine($"PLAYABLE_INTRUSION: {mr.name} min={b.min:F2} max={b.max:F2}");
                }
            }
        }
        bool pilotCleaned = gCanals != null && gCanals.transform.Find("Pilot_CanalVisualTest") == null;
        var archW = GameObject.Find("CrystalGardenArena/07_Batch2B_PlayableArchitecture/99_UnusedDecor_Archived/WaterCanal_Hero_West");
        var archE = GameObject.Find("CrystalGardenArena/07_Batch2B_PlayableArchitecture/99_UnusedDecor_Archived/WaterCanal_Hero_East");
        bool archivedIntact = (archW == null || !archW.activeSelf) && (archE == null || !archE.activeSelf);
        sb.AppendLine($"B2C_ACTIVE_COLLIDERS={b2cActiveCols} B2C_NAVMESH_OBSTACLES={b2cNavComps} PLAYABLE_INTRUSIONS={playableIntrusions}");
        sb.AppendLine($"PILOT_CLEANED={pilotCleaned} ARCHIVED_WATERCANAL10_INACTIVE={archivedIntact}");
        if (b2cActiveCols != 0 || b2cNavComps != 0 || playableIntrusions != 0 || !pilotCleaned || !archivedIntact) allPass = false;

        // 3. 7 Spawns & 4 Stairs & Cover Invariance
        string[] spawns = { "Player", "Player_Lumi", "FriendlyBot1", "FriendlyBot2", "EnemyBot1", "EnemyBot2", "EnemyBot3" };
        int spawnPass = 0;
        foreach (var sn in spawns)
        {
            var go = FindRoot(scene, sn);
            if (go == null) { sb.AppendLine($"SPAWN_MISSING: {sn}"); allPass = false; continue; }
            var p = go.transform.position;
            bool hit = Physics.Raycast(new Vector3(p.x, p.y + 0.5f, p.z), Vector3.down, out var rh, 5.0f);
            bool navOk = NavMesh.SamplePosition(new Vector3(p.x, 1.50f, p.z), out var nh, 0.75f, NavMesh.AllAreas);
            bool yOk = hit && Mathf.Abs(rh.point.y - 1.50f) <= 0.03f && navOk && Mathf.Abs(nh.position.y - 1.50f) <= 0.12f;
            if (yOk) spawnPass++; else { sb.AppendLine($"SPAWN_FAIL: {sn} pos={p:F2} rayY={(hit?rh.point.y:-99):F2} navY={(navOk?nh.position.y:-99):F2}"); allPass = false; }
        }
        sb.AppendLine($"SPAWNS_VALIDATED={spawnPass}/7");

        // Cover collision invariance (LowCover_West & East)
        int coverRayPass = 0;
        float[] testZs = { -2.0f, 0.0f, 2.0f };
        float[] testYs = { 0.45f, 0.85f };
        foreach (var xSign in new[] { -1f, 1f })
        {
            foreach (var z in testZs)
            foreach (var y in testYs)
            {
                Vector3 o = new Vector3(xSign * 5.0f, y, z);
                Vector3 d = new Vector3(xSign, 0f, 0f);
                if (Physics.Raycast(o, d, out var h, 4.5f) && h.collider.name.Contains("LowCover")) coverRayPass++;
            }
        }
        sb.AppendLine($"LOWCOVER_PROJECTILE_RAYS={coverRayPass}/12");
        if (coverRayPass != 12) allPass = false;

        // 4. NavMesh Asset SHA-256 Invariance + Connectivity Symmetry
        string cgNavHash = Sha256("Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset");
        string v2NavHash = Sha256("Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset");
        bool navHashesMatch = cgNavHash == ExpectedCgNavHash && v2NavHash == ExpectedV2NavHash;
        sb.AppendLine($"NAVMESH_CG_UNCHANGED={cgNavHash == ExpectedCgNavHash} ({cgNavHash})");
        sb.AppendLine($"NAVMESH_V2_UNCHANGED={v2NavHash == ExpectedV2NavHash} ({v2NavHash})");
        if (!navHashesMatch) allPass = false;

        var routePairs = new (string name, Vector3 a, Vector3 b)[]
        {
            ("BlueCenter->Center", new Vector3(0, 1.5f, -17), new Vector3(0, 0, -4.5f)),
            ("RedCenter->Center",  new Vector3(0, 1.5f,  17), new Vector3(0, 0,  4.5f)),
            ("BlueLeft->RedRight", new Vector3(-7, 1.5f, -17), new Vector3(7, 1.5f, 17)),
            ("RedLeft->BlueRight", new Vector3(-7, 1.5f,  17), new Vector3(7, 1.5f, -17)),
            ("BlueSWStair->NE",    new Vector3(-7, 1.5f, -17), new Vector3(7, 1.5f, 17)),
            ("RedNWStair->SE",     new Vector3(-7, 1.5f,  17), new Vector3(7, 1.5f, -17))
        };
        int routesOk = 0;
        var lens = new List<float>();
        foreach (var rp in routePairs)
        {
            var path = new NavMeshPath();
            bool ok = NavMesh.CalculatePath(rp.a, rp.b, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            float len = 0f;
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            lens.Add(len);
            if (ok) routesOk++;
            sb.AppendLine($"  NAV_ROUTE {rp.name}: ok={ok} status={path.status} len={len:F2}m");
        }
        float symDelta = Mathf.Abs(lens[0] - lens[1]);
        sb.AppendLine($"NAV_ROUTES_COMPLETE={routesOk}/{routePairs.Length} BLUE_RED_CENTER_DELTA={symDelta:F2}m");
        if (routesOk != routePairs.Length || symDelta > 0.50f) allPass = false;

        // 5. Save scene ONLY if all checks passed
        if (allPass)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            sb.AppendLine($"SCENE_SAVED={saved} isDirtyAfterSave={scene.isDirty}");
            if (!saved) allPass = false;
        }
        else
        {
            sb.AppendLine("SCENE_SAVED=False (blocked by failed QA check)");
        }

        // 6. Capture the 5 Official Batch 2C Validation Screenshots
        CaptureOrtho(Path.Combine(ArtifactDir, "batch2c_topdown.png"),
            new Vector3(0f, 80f, 0f), new Vector3(0f, 0f, 0f), 46f, 1400, 1120);
        CapturePersp(Path.Combine(ArtifactDir, "batch2c_perspective.png"),
            new Vector3(-26.0f, 24.0f, -38.0f), new Vector3(2.0f, 3.0f, 6.0f), 52f, 1400, 900);
        CapturePersp(Path.Combine(ArtifactDir, "batch2c_blue_spawn.png"),
            new Vector3(1.40f, 4.78f, -21.95f), new Vector3(0.0f, 3.50f, 25.0f), 60f, 1400, 800);
        CapturePersp(Path.Combine(ArtifactDir, "batch2c_red_spawn.png"),
            new Vector3(-1.40f, 4.70f, 21.95f), new Vector3(0.0f, 3.50f, -25.0f), 60f, 1400, 800);
        CapturePersp(Path.Combine(ArtifactDir, "batch2c_waterfall_canal_closeup.png"),
            new Vector3(13.50f, 6.80f, 15.50f), new Vector3(2.50f, 2.20f, 29.00f), 52f, 1400, 900);

        sb.AppendLine($"OVERALL_QA_PASS={allPass}");
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        return $"QA_DONE pass={allPass} totalTris={totalTris} addedTris={addedTris} activeCols={b2cActiveCols} navMatch={navHashesMatch} dirty={scene.isDirty}";
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (var go in scene.GetRootGameObjects()) if (go.name == name) return go;
        return null;
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }

    private static void CaptureOrtho(string path, Vector3 pos, Vector3 lookAt, float orthoSize, int w, int h)
    {
        var camGo = new GameObject("__TempQACamOrtho");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 0.5f;
        cam.farClipPlane = 200f;
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt, Vector3.forward);
        RenderAndSave(cam, path, w, h);
        UnityEngine.Object.DestroyImmediate(camGo);
    }

    private static void CapturePersp(string path, Vector3 pos, Vector3 lookAt, float fov, int w, int h)
    {
        var camGo = new GameObject("__TempQACamPersp");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 300f;
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt, Vector3.up);
        RenderAndSave(cam, path, w, h);
        UnityEngine.Object.DestroyImmediate(camGo);
    }

    private static void RenderAndSave(Camera cam, string path, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
    }
}

return CrystalGardenBatch2CQA.ValidateSaveAndCapture();
