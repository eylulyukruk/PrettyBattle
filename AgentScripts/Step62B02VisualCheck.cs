using System.IO;
using UnityEngine;
using UnityEditor;

public static class Step62B02VisualCheck
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";

    public static string Capture5Views()
    {
        // 1. Outer long side of North half (EXACT same camera as 62b02_before_north_side.png!)
        Shot("62b02_01_after_north_side.png",    new Vector3( 8.5f,  5.2f,   6.5f), new Vector3( 17.5f, 0.3f,  13.5f), 58f, 1400, 880, false);
        // 2. Outer long side of South half (EXACT same camera as 62b02_before_south_side.png!)
        Shot("62b02_02_after_south_side.png",    new Vector3( 8.5f,  5.2f,  -6.5f), new Vector3( 17.5f, 0.3f, -13.5f), 58f, 1400, 880, false);
        // 3. Close-up of previously exposed brown strip AFTER (EXACT same camera as 62b02_before_strip_closeup.png!)
        Shot("62b02_03_after_strip_closeup.png", new Vector3(13.2f,  4.0f,   5.5f), new Vector3( 17.2f, 0.2f,  14.5f), 52f, 1400, 880, false);
        // 4. Top-down full arena showing ALL side-edge & rear-pool water borders finished
        Shot("62b02_04_topdown_all_edges.png",   new Vector3( 0.0f, 70.0f,   0.0f), new Vector3(  0.0f, 0.0f,   0.0f), 60f, 1400, 1120, true);
        // 5. Corner transition close-up (NW outer corner bend + WallTransition45 + ExtGate_Corner_NW + rear pool connection)
        Shot("62b02_05_corner_transition.png",   new Vector3(-9.5f,  7.2f,  11.5f), new Vector3(-15.6f, 0.2f,  19.0f), 52f, 1400, 880, false);
        return "62B02_VIEWS_OK";
    }

    private static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h, bool orthoTop)
    {
        var go = new GameObject("__62B02Cam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.2f; c.farClipPlane = 300f;
        if (orthoTop) { c.orthographic = true; c.orthographicSize = 36f; } else { c.fieldOfView = fov; }
        c.transform.position = pos; c.transform.LookAt(look, orthoTop ? Vector3.forward : Vector3.up);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(Dir, file), t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        Object.DestroyImmediate(t); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }
}

return Step62B02VisualCheck.Capture5Views();
