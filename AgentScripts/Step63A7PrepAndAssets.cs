using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Step63A7PrepAndAssets
{
    private const string ShotDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string SpriteDir = "Assets/UI/CrystalGardenUI/Sprites";
    private const string MatDir = "Assets/UI/CrystalGardenUI/Materials";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    public static string Run()
    {
        // 1. Capture BEFORE screenshots of current MainMenu and CharacterSelection
        CaptureSceneShot("Assets/Scenes/MainMenu.unity", "Lumi_Display", "Lumi_Armature|Lumi_Idle", "63a7_before_main_lobby.png");
        CaptureSceneShot("Assets/Scenes/CharacterSelection.unity", "Lumi_Display", "Lumi_Armature|Lumi_Idle", "63a7_before_char_selection.png");
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);

        // 2. Refine TMP materials for RAZOR-SHARP 1920x1080 & 1280x720 legibility (no heavy outline blur!)
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) throw new Exception("LiberationSans SDF missing!");

        CreateOrUpdateTmpMat(font, MatDir + "/TMP_PB_WhiteOutlined.mat",
            faceDilate: 0.08f, outlineW: 0.14f, outlineCol: new Color(0.08f, 0.07f, 0.24f, 1f),
            underlayCol: new Color(0.04f, 0.03f, 0.14f, 0.85f), uY: -0.75f, uDil: 0.18f, uSoft: 0.12f);

        CreateOrUpdateTmpMat(font, MatDir + "/TMP_PB_BodyCrisp.mat",
            faceDilate: 0.03f, outlineW: 0.07f, outlineCol: new Color(0.07f, 0.07f, 0.22f, 0.90f),
            underlayCol: new Color(0.04f, 0.03f, 0.14f, 0.70f), uY: -0.55f, uDil: 0.08f, uSoft: 0.10f);

        // 3. Generate dedicated high-craft 9-slice UI sprites for Step 63A.7
        Color inkNavy = new Color(0.10f, 0.09f, 0.27f, 1f);

        // A. Redesigned FIGHTERS rounded-square glossy tile (blue -> violet gradient, inner cyan glow rim, 3D bevel)
        SaveTex(SpriteDir + "/UI_FightersTile.png", MakeGlossyPanel(256, 256, 44f,
            topCol: new Color(0.28f, 0.64f, 1.00f, 1f),
            botCol: new Color(0.36f, 0.22f, 0.86f, 1f),
            outerInk: inkNavy, outerW: 8f,
            innerRim: new Color(0.76f, 0.94f, 1.00f, 1f), innerW: 6f,
            bottomLip: new Color(0.20f, 0.12f, 0.60f, 1f), lipH: 18f,
            gloss: 0.34f));

        // B. Redesigned FIGHTERS Page Header Banner (distinct layered lavender-indigo banner with bright top highlight)
        SaveTex(SpriteDir + "/UI_HeaderTitleBanner.png", MakeGlossyPanel(256, 256, 36f,
            topCol: new Color(0.38f, 0.34f, 0.78f, 0.98f),
            botCol: new Color(0.22f, 0.20f, 0.56f, 0.99f),
            outerInk: inkNavy, outerW: 7f,
            innerRim: new Color(0.76f, 0.78f, 1.00f, 0.98f), innerW: 5f,
            bottomLip: new Color(0.14f, 0.12f, 0.38f, 1f), lipH: 12f,
            gloss: 0.20f));

        // C. Sleek Confirmed Emerald-Teal Button ("SELECTED" distinct state!)
        SaveTex(SpriteDir + "/UI_ButtonSelected.png", MakeGlossyPanel(256, 256, 44f,
            topCol: new Color(0.20f, 0.84f, 0.68f, 1f),
            botCol: new Color(0.10f, 0.56f, 0.52f, 1f),
            outerInk: new Color(0.05f, 0.22f, 0.26f, 1f), outerW: 7f,
            innerRim: new Color(0.76f, 1.00f, 0.92f, 1f), innerW: 5f,
            bottomLip: new Color(0.06f, 0.38f, 0.38f, 1f), lipH: 15f,
            gloss: 0.28f));

        // D. Zero-padding solid rounded fill bar for accurate 30% XP progress bar!
        SaveTex(SpriteDir + "/UI_SolidBarFill.png", MakeSolidFillBar(128, 64));

        // E. Subtle horizontal bottom card strip tray
        SaveTex(SpriteDir + "/UI_BottomStripTray.png", MakeGlossyPanel(256, 256, 38f,
            topCol: new Color(0.18f, 0.17f, 0.44f, 0.92f),
            botCol: new Color(0.12f, 0.11f, 0.32f, 0.95f),
            outerInk: inkNavy, outerW: 6f,
            innerRim: new Color(0.56f, 0.60f, 0.96f, 0.82f), innerW: 4f,
            bottomLip: new Color(0.08f, 0.08f, 0.24f, 1f), lipH: 8f,
            gloss: 0.08f));

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ImportSliced(SpriteDir + "/UI_FightersTile.png", 76);
        ImportSliced(SpriteDir + "/UI_HeaderTitleBanner.png", 70);
        ImportSliced(SpriteDir + "/UI_ButtonSelected.png", 76);
        ImportSliced(SpriteDir + "/UI_BottomStripTray.png", 70);
        ImportSliced(SpriteDir + "/UI_SolidBarFill.png", 0); // Simple filled horizontal bar!

        AssetDatabase.SaveAssets();
        return "PREP_63A7_OK beforeShots=2 sprites=5 tmpMats=2";
    }

    private static void CaptureSceneShot(string scenePath, string holderName, string idleState, string fileName)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var holder = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.scene.IsValid() && g.name == holderName);
        if (holder != null)
        {
            var anim = holder.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.fireEvents = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.Rebind();
                if (anim.layerCount > 1) anim.SetLayerWeight(1, 0f);
                if (anim.HasState(0, Animator.StringToHash(idleState))) anim.Play(idleState, 0, 0.25f);
                anim.Update(0.05f);
            }
        }
        Canvas.ForceUpdateCanvases();
        var cam = Camera.main;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, fileName), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
    }

    private static void CreateOrUpdateTmpMat(TMP_FontAsset font, string path, float faceDilate, float outlineW, Color outlineCol, Color underlayCol, float uY, float uDil, float uSoft)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(font.material); AssetDatabase.CreateAsset(mat, path); }
        else mat.CopyPropertiesFromMaterial(font.material);
        mat.SetFloat("_FaceDilate", faceDilate);
        mat.SetFloat("_OutlineWidth", outlineW);
        mat.SetColor("_OutlineColor", outlineCol);
        mat.SetFloat("_OutlineSoftness", 0.03f);
        mat.EnableKeyword("OUTLINE_ON");
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", underlayCol);
        mat.SetFloat("_UnderlayOffsetX", 0f);
        mat.SetFloat("_UnderlayOffsetY", uY);
        mat.SetFloat("_UnderlayDilate", uDil);
        mat.SetFloat("_UnderlaySoftness", uSoft);
        EditorUtility.SetDirty(mat);
    }

    private static void SaveTex(string path, Texture2D tex)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ImportSliced(string path, int border)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spriteBorder = border > 0 ? new Vector4(border, border, border, border) : Vector4.zero;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.alphaIsTransparency = true;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
    }

    private static float SdBox(Vector2 p, Vector2 b, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - r;
    }

    private static Texture2D MakeGlossyPanel(int w, int h, float r, Color topCol, Color botCol, Color outerInk, float outerW, Color innerRim, float innerW, Color bottomLip, float lipH, float gloss)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        float pad = 14f, shadowY = 8f;
        Vector2 half = new Vector2(w * 0.5f - pad, h * 0.5f - pad);
        Vector2 shift = new Vector2(0f, 4f);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Vector2 p = new Vector2(x - w * 0.5f + 0.5f, y - h * 0.5f + 0.5f) - shift;
            float d = SdBox(p, half, r);
            float bodyA = Mathf.Clamp01(0.5f - d);
            float ds = SdBox(p + new Vector2(0f, shadowY), half, r);
            Color res = new Color(0.05f, 0.04f, 0.16f, Mathf.Clamp01(1f - Mathf.Max(ds, 0f) / 11f) * 0.44f);
            if (bodyA > 0.001f)
            {
                float v = Mathf.Clamp01((p.y + half.y) / (half.y * 2f));
                Color fill = Color.Lerp(botCol, topCol, Mathf.SmoothStep(0.05f, 0.95f, v));
                float fromBot = (p.y + half.y) - (outerW + innerW);
                if (lipH > 0f && fromBot < lipH)
                    fill = Color.Lerp(fill, new Color(bottomLip.r, bottomLip.g, bottomLip.b, fill.a), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - fromBot / lipH)));
                if (gloss > 0f && v > 0.55f)
                    fill = Color.Lerp(fill, new Color(1f, 1f, 1f, fill.a), Mathf.SmoothStep(0.55f, 0.65f, v) * (1f - Mathf.SmoothStep(0.88f, 0.96f, v) * 0.35f) * gloss);
                float inRim = Mathf.Clamp01(0.5f - (d + outerW + innerW));
                Color col = Color.Lerp(innerRim, fill, inRim);
                float inOut = Mathf.Clamp01(0.5f - (d + outerW));
                col = Color.Lerp(outerInk, col, inOut);
                float srcA = col.a * bodyA;
                float outA = srcA + res.a * (1f - srcA);
                if (outA > 1e-4f)
                {
                    res.r = (col.r * srcA + res.r * res.a * (1f - srcA)) / outA;
                    res.g = (col.g * srcA + res.g * res.a * (1f - srcA)) / outA;
                    res.b = (col.b * srcA + res.b * res.a * (1f - srcA)) / outA;
                    res.a = outA;
                }
            }
            px[y * w + x] = res;
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakeSolidFillBar(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            Color c = Color.Lerp(new Color(0.82f, 0.82f, 0.92f, 1f), Color.white, Mathf.SmoothStep(0.15f, 0.85f, v));
            if (v > 0.62f) c = Color.Lerp(c, Color.white, 0.45f);
            for (int x = 0; x < w; x++) px[y * w + x] = c;
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }
}

return Step63A7PrepAndAssets.Run();
