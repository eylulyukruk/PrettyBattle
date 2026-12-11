using System.IO;
using UnityEngine;
using UnityEditor;

public static class Step62B0VisualCheck
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";

    public static string Capture6Views()
    {
        // 1. Blue spawn terrace facade (under-terrace CoverWallIvy + TempleWall + CornerPiers + Balcony)
        Shot("62b0_01_blue_terrace_facade.png", new Vector3(0.0f, 2.2f, -4.8f),  new Vector3(0.0f, 1.3f, -13.0f), 58f, 1400, 900, false);
        // 2. Red spawn terrace facade (exact Z-mirror)
        Shot("62b0_02_red_terrace_facade.png",  new Vector3(0.0f, 2.2f,  4.8f),  new Vector3(0.0f, 1.3f,  13.0f), 58f, 1400, 900, false);
        // 3. Interior stone floor (low-angle courtyard floor + hero StoneFloor slabs + Blue terrace deck)
        Shot("62b0_03_interior_stone_floor.png", new Vector3(-9.5f, 4.2f, -9.0f), new Vector3(1.5f, 0.2f,  1.5f), 56f, 1400, 900, false);
        // 4. Courtyard main path (ceremonial N-S avenue + center crystal plinth + under-balcony facade)
        Shot("62b0_04_courtyard_main_path.png",  new Vector3( 2.8f, 3.6f, -11.2f), new Vector3(0.0f, 0.8f,  6.0f), 58f, 1400, 900, false);
        // 5. Staircases and railings (close-up of SW staircase: 3-tier StoneStairs + StairRailingSloped + OuterShoulder + InnerSeal)
        Shot("62b0_05_stairs_and_railings.png",  new Vector3(-2.6f, 3.2f, -5.8f), new Vector3(-7.0f, 1.1f, -12.0f), 54f, 1400, 900, false);
        // 6. Overall arena from above (top-down orthographic)
        Shot("62b0_06_overall_topdown.png",      new Vector3( 0.0f, 70.0f,  0.0f), new Vector3(0.0f, 0.0f,  0.0f), 60f, 1400, 1120, true);
        return "VIEWS_CAPTURED";
    }

    private static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h, bool orthoTop)
    {
        var go = new GameObject("__62B0Cam"); go.hideFlags = HideFlags.HideAndDontSave;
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
        Object.DestroyImmediate(t); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }
}

return Step62B0VisualCheck.Capture6Views();
