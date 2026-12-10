using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class Batch2CCanalPilotRunner
{
    private const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";
    private const string OutDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch";

    public static string RunPilotAndCapture()
    {
        var canals = GameObject.Find("CrystalGardenArena/06_ExteriorWaterCanals");
        if (canals == null) throw new Exception("06_ExteriorWaterCanals not found!");

        var old = canals.transform.Find("Pilot_CanalVisualTest");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var pilot = new GameObject("Pilot_CanalVisualTest");
        pilot.transform.SetParent(canals.transform, false);

        Place(pilot.transform, "Pilot_RockyBank_East_1", "WaterCanalRockyBank",
            new Vector3(16.55f, -0.94f, 2.60f), new Vector3(0f, 90f, 0f), new Vector3(1.60f, 2.15f, 1.55f));
        Place(pilot.transform, "Pilot_RockyBank_East_2", "WaterCanalRockyBank",
            new Vector3(16.55f, -0.94f, 5.40f), new Vector3(0f, 90f, 0f), new Vector3(1.40f, 2.15f, 1.55f));
        Place(pilot.transform, "Pilot_CanalTile_East_Mid", "WaterCanalTile",
            new Vector3(14.35f, -0.95f, 3.40f), new Vector3(0f, 90f, 0f), new Vector3(1.80f, 1.45f, 1.60f));

        // Capture pilot canal close-up and mid-check hero perspective
        Capture(Path.Combine(OutDir, "pilot_canal_test.png"),
            new Vector3(13.2f, 5.8f, -2.8f), new Vector3(16.2f, 0.2f, 3.2f), 50f, 1280, 800);
        Capture(Path.Combine(OutDir, "batch2c_midcheck_perspective.png"),
            new Vector3(-26.0f, 24.0f, -38.0f), new Vector3(2.0f, 3.0f, 6.0f), 52f, 1280, 800);
        Capture(Path.Combine(OutDir, "batch2c_midcheck_rearwf.png"),
            new Vector3(11.5f, 6.5f, 17.5f), new Vector3(0.0f, 3.0f, 30.0f), 50f, 1280, 800);

        return "PILOT_CAPTURED";
    }

    private static void Place(Transform parent, string name, string prefabName, Vector3 pos, Vector3 euler, Vector3 scale)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{prefabName}.prefab");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
        inst.name = name;
        inst.transform.position = pos;
        inst.transform.eulerAngles = euler;
        inst.transform.localScale = scale;
        foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
    }

    private static void Capture(string path, Vector3 pos, Vector3 lookAt, float fov, int w, int h)
    {
        var camGo = new GameObject("__TempPilotCam");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 300f;
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt, Vector3.up);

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
        UnityEngine.Object.DestroyImmediate(camGo);
    }
}

return Batch2CCanalPilotRunner.RunPilotAndCapture();
