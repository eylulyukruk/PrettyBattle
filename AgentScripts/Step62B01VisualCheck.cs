using System.IO;
using UnityEngine;
using UnityEditor;

public static class Step62B01VisualCheck
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";

    public static string Capture5Views()
    {
        // 1. Rear pool overall view (North rear pool showing both walls, waterfalls, corners & rocky water borders)
        Shot("62b01_01_rearpool_overall.png",       new Vector3( 0.0f,  8.2f, 15.2f), new Vector3( 0.0f, 1.4f, 29.0f), 62f, 1400, 880, false);
        // 2. Left retaining-wall close-up (NW wall, CoverWallIvy, WallTransition45, HangingIvy & waterfall flank)
        Shot("62b01_02_left_retaining_closeup.png", new Vector3(-4.5f,  4.2f, 21.8f), new Vector3(-10.0f, 0.9f, 29.6f), 50f, 1400, 880, false);
        // 3. Right retaining-wall close-up (NE wall, CoverWallIvy, WallTransition45, HangingIvy & waterfall flank)
        Shot("62b01_03_right_retaining_closeup.png",new Vector3( 4.5f,  4.2f, 21.8f), new Vector3( 10.0f, 0.9f, 29.6f), 50f, 1400, 880, false);
        // 4. Rocky-bank / water-edge close-up (NE right water border showing WaterCanalRockyBank waterline, corner join & turquoise pool)
        Shot("62b01_04_rocky_bank_closeup.png",     new Vector3( 6.8f,  3.6f, 22.0f), new Vector3( 11.8f, 0.2f, 26.8f), 52f, 1400, 880, false);
        // 5. Top-down rear pool overview (North rear pool + full symmetry check)
        Shot("62b01_05_topdown_rearpool.png",       new Vector3( 0.0f, 40.0f, 26.2f), new Vector3(  0.0f, 0.0f, 26.2f), 60f, 1400, 950, true);
        return "62B01_VIEWS_OK";
    }

    private static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h, bool orthoTop)
    {
        var go = new GameObject("__62B01Cam"); go.hideFlags = HideFlags.HideAndDontSave;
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
        Object.DestroyImmediate(t); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }
}

return Step62B01VisualCheck.Capture5Views();
