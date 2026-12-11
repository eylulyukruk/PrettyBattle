using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEditor;

public static class Step63A1UpgradeUIAssets
{
    private const string RootDir = "Assets/UI/CrystalGardenUI";
    private const string SpriteDir = RootDir + "/Sprites";
    private const string IconDir = RootDir + "/Icons";
    private const string PortraitDir = RootDir + "/Portraits";
    private const string MatDir = RootDir + "/Materials";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    public static string Run()
    {
        Directory.CreateDirectory(SpriteDir);
        Directory.CreateDirectory(IconDir);
        Directory.CreateDirectory(PortraitDir);
        Directory.CreateDirectory(MatDir);

        // =====================================================================
        // 1. CHUNKY BRAWL-STARS-STYLE TMP MATERIAL PRESETS (Bold Outline + Shadow!)
        // =====================================================================
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) throw new Exception("LiberationSans SDF font missing!");

        CreateTmpMat(font, MatDir + "/TMP_PB_WhiteOutlined.mat",
            faceDilate: 0.14f,
            outlineWidth: 0.24f,
            outlineColor: new Color(0.09f, 0.08f, 0.26f, 1f),
            enableUnderlay: true,
            underlayColor: new Color(0.05f, 0.04f, 0.16f, 0.85f),
            underlayX: 0.0f, underlayY: -0.9f, underlayDilate: 0.25f, underlaySoftness: 0.15f);

        CreateTmpMat(font, MatDir + "/TMP_PB_LogoOutlined.mat",
            faceDilate: 0.20f,
            outlineWidth: 0.30f,
            outlineColor: new Color(0.18f, 0.10f, 0.44f, 1f),
            enableUnderlay: true,
            underlayColor: new Color(0.10f, 0.05f, 0.28f, 0.95f),
            underlayX: 0.0f, underlayY: -1.0f, underlayDilate: 0.35f, underlaySoftness: 0.08f);

        CreateTmpMat(font, MatDir + "/TMP_PB_DarkBold.mat",
            faceDilate: 0.10f,
            outlineWidth: 0.06f,
            outlineColor: new Color(0.06f, 0.08f, 0.22f, 0.65f),
            enableUnderlay: true,
            underlayColor: new Color(1.0f, 1.0f, 1.0f, 0.35f),
            underlayX: 0.0f, underlayY: -0.5f, underlayDilate: 0.0f, underlaySoftness: 0.1f);

        // =====================================================================
        // 2. UPGRADED 9-SLICE CASUAL-GAME SPRITES (Thick Ink Stroke + 3D Bevel + Gloss + Drop Shadow!)
        // =====================================================================
        Color inkNavy = new Color(0.11f, 0.10f, 0.28f, 1f);
        Color inkPurple = new Color(0.20f, 0.12f, 0.42f, 1f);
        Color inkAmber = new Color(0.32f, 0.16f, 0.02f, 1f);

        // Deep OPAQUE royal indigo panel (for Info Panel, Mode Bar, Profile Card, Settings)
        SaveSprite(SpriteDir + "/UI_PanelDarkBlue.png", MakeGamePanel(256, 256, 38f,
            topCol: new Color(0.24f, 0.25f, 0.56f, 0.97f),
            botCol: new Color(0.16f, 0.17f, 0.42f, 0.98f),
            outerInk: inkNavy, outerW: 7f,
            innerRim: new Color(0.56f, 0.66f, 0.98f, 0.95f), innerW: 5f,
            bottomLip: new Color(0.10f, 0.10f, 0.30f, 1f), lipH: 10f,
            gloss: 0.10f, dropShadow: true));

        // Soft lavender-violet roster tray (Reference 1 Left Panel)
        SaveSprite(SpriteDir + "/UI_PanelSoftCard.png", MakeGamePanel(256, 256, 40f,
            topCol: new Color(0.54f, 0.52f, 0.88f, 0.95f),
            botCol: new Color(0.38f, 0.38f, 0.74f, 0.96f),
            outerInk: inkPurple, outerW: 6f,
            innerRim: new Color(0.84f, 0.82f, 1.00f, 0.95f), innerW: 5f,
            bottomLip: new Color(0.26f, 0.24f, 0.58f, 1f), lipH: 10f,
            gloss: 0.14f, dropShadow: true));

        // Juicy Golden-Yellow 3D Button ("SAVAŞA BAŞLA" - Reference 2!)
        SaveSprite(SpriteDir + "/UI_ButtonYellow.png", MakeGamePanel(256, 256, 46f,
            topCol: new Color(1.00f, 0.94f, 0.34f, 1f),
            botCol: new Color(1.00f, 0.76f, 0.08f, 1f),
            outerInk: inkAmber, outerW: 7f,
            innerRim: new Color(1.00f, 0.99f, 0.82f, 1f), innerW: 6f,
            bottomLip: new Color(0.90f, 0.56f, 0.02f, 1f), lipH: 18f,
            gloss: 0.38f, dropShadow: true));

        // Electric Royal Blue-Violet 3D Button ("SAVAŞÇILAR", "SEÇİLDİ" - References 1 & 2!)
        SaveSprite(SpriteDir + "/UI_ButtonBlue.png", MakeGamePanel(256, 256, 44f,
            topCol: new Color(0.34f, 0.64f, 1.00f, 1f),
            botCol: new Color(0.28f, 0.32f, 0.88f, 1f),
            outerInk: inkNavy, outerW: 7f,
            innerRim: new Color(0.82f, 0.95f, 1.00f, 1f), innerW: 6f,
            bottomLip: new Color(0.17f, 0.18f, 0.62f, 1f), lipH: 16f,
            gloss: 0.32f, dropShadow: true));

        // Luminous Cyan-White Selected Mode Card ("Knockout" - Reference 2!)
        SaveSprite(SpriteDir + "/UI_ButtonCyanGlow.png", MakeGamePanel(256, 256, 36f,
            topCol: new Color(0.94f, 0.99f, 1.00f, 1f),
            botCol: new Color(0.68f, 0.92f, 1.00f, 1f),
            outerInk: new Color(0.22f, 0.78f, 1.00f, 1f), outerW: 8f,
            innerRim: Color.white, innerW: 6f,
            bottomLip: new Color(0.46f, 0.80f, 0.98f, 1f), lipH: 12f,
            gloss: 0.30f, dropShadow: true));

        // Vibrant Lavender-Purple Pill (Badges, Level, Confirm Secondary)
        SaveSprite(SpriteDir + "/UI_ButtonPurple.png", MakeGamePanel(256, 256, 42f,
            topCol: new Color(0.66f, 0.48f, 1.00f, 1f),
            botCol: new Color(0.42f, 0.28f, 0.88f, 1f),
            outerInk: inkPurple, outerW: 6f,
            innerRim: new Color(0.90f, 0.84f, 1.00f, 1f), innerW: 5f,
            bottomLip: new Color(0.28f, 0.16f, 0.68f, 1f), lipH: 14f,
            gloss: 0.28f, dropShadow: true));

        // Hot Magenta-Pink Banner (Lumi Role Pill, Lumi Info Header - References 1 & 2!)
        SaveSprite(SpriteDir + "/UI_ButtonPink.png", MakeGamePanel(256, 256, 40f,
            topCol: new Color(1.00f, 0.42f, 0.78f, 1f),
            botCol: new Color(0.88f, 0.18f, 0.62f, 1f),
            outerInk: new Color(0.42f, 0.06f, 0.28f, 1f), outerW: 6f,
            innerRim: new Color(1.00f, 0.86f, 0.96f, 1f), innerW: 5f,
            bottomLip: new Color(0.66f, 0.10f, 0.44f, 1f), lipH: 12f,
            gloss: 0.28f, dropShadow: true));

        // Vibrant Ice-Cyan Banner (Blizz Info Header!)
        SaveSprite(SpriteDir + "/UI_ButtonIce.png", MakeGamePanel(256, 256, 40f,
            topCol: new Color(0.28f, 0.86f, 1.00f, 1f),
            botCol: new Color(0.14f, 0.56f, 0.96f, 1f),
            outerInk: inkNavy, outerW: 6f,
            innerRim: new Color(0.84f, 0.98f, 1.00f, 1f), innerW: 5f,
            bottomLip: new Color(0.08f, 0.36f, 0.72f, 1f), lipH: 12f,
            gloss: 0.28f, dropShadow: true));

        // Sleek Locked Slate-Indigo Card (Gem Collection / Coming Soon)
        SaveSprite(SpriteDir + "/UI_ButtonLocked.png", MakeGamePanel(256, 256, 36f,
            topCol: new Color(0.35f, 0.37f, 0.58f, 0.95f),
            botCol: new Color(0.22f, 0.24f, 0.44f, 0.97f),
            outerInk: inkNavy, outerW: 6f,
            innerRim: new Color(0.56f, 0.58f, 0.80f, 0.85f), innerW: 4f,
            bottomLip: new Color(0.14f, 0.15f, 0.30f, 1f), lipH: 10f,
            gloss: 0.08f, dropShadow: true));

        // Clean White Pill with subtle border (Nameplate, Stat bars)
        SaveSprite(SpriteDir + "/UI_WhitePillFramed.png", MakeGamePanel(256, 256, 48f,
            topCol: Color.white,
            botCol: new Color(0.92f, 0.95f, 1.00f, 1f),
            outerInk: new Color(0.28f, 0.30f, 0.62f, 0.95f), outerW: 6f,
            innerRim: Color.white, innerW: 4f,
            bottomLip: new Color(0.80f, 0.86f, 0.96f, 1f), lipH: 10f,
            gloss: 0.15f, dropShadow: true));

        // Chunky Rounded-Square Icon Button (Back, Home, Stat Icon Boxes)
        SaveSprite(SpriteDir + "/UI_RoundedSquareBtn.png", MakeGamePanel(192, 192, 42f,
            topCol: new Color(0.32f, 0.36f, 0.72f, 1f),
            botCol: new Color(0.20f, 0.22f, 0.54f, 1f),
            outerInk: inkNavy, outerW: 7f,
            innerRim: new Color(0.68f, 0.76f, 1.00f, 1f), innerW: 5f,
            bottomLip: new Color(0.13f, 0.14f, 0.38f, 1f), lipH: 12f,
            gloss: 0.22f, dropShadow: true));

        // Glossy White Circle Button with Bold Outline & Shadow (Settings, Carousel Arrows)
        SaveSprite(SpriteDir + "/UI_CircleGlossy.png", MakeGlossyCircle(160,
            topCol: Color.white, botCol: new Color(0.88f, 0.93f, 1.00f, 1f),
            outerInk: inkNavy, outerW: 8f, innerRim: Color.white, innerW: 4f));

        // Thick Fighter Card Active Glow Frame
        SaveSprite(SpriteDir + "/UI_CardFrame.png", MakeThickCardFrame(256, 256, 38f, 16f));

        // Bespoke Fantasy Ribbon Emblem behind "PrettyBattle" Logo (rainbow-lavender arc + sparkle crest!)
        SaveSprite(SpriteDir + "/UI_LogoCrest.png", MakePrettyBattleLogoCrest(768, 224));

        // Cute decorative sparkle burst (for logo, Fighters button, Start Battle button!)
        SaveSprite(IconDir + "/Icon_SparkleTicks.png", MakeSparkleTicksIcon(128));

        // =====================================================================
        // 3. RE-RENDER BRIGHT PASTEL STUDIO PORTRAITS FOR LUMI & BLIZZ (Closer, Bigger, Pink/Cyan Glow!)
        // =====================================================================
        RenderStudioPortrait(
            "Assets/Art/Characters/Lumi/Lumi_Armed_AllAnimations.fbx", 2.05f,
            new Color(1.00f, 0.72f, 0.92f, 1f), new Color(0.60f, 0.90f, 1.00f, 1f),
            PortraitDir + "/Portrait_Lumi.png");

        RenderStudioPortrait(
            "Assets/Art/Characters/Blizz/Blizz_Combat_AllAnimations.fbx", 1.30f,
            new Color(0.42f, 0.88f, 1.00f, 1f), new Color(0.24f, 0.48f, 0.98f, 1f),
            PortraitDir + "/Portrait_Blizz.png");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureNewImports();
        AssetDatabase.SaveAssets();
        return "STEP63A1_ASSETS_UPGRADED_OK";
    }

    private static void CreateTmpMat(TMP_FontAsset font, string path, float faceDilate, float outlineWidth, Color outlineColor,
        bool enableUnderlay, Color underlayColor, float underlayX, float underlayY, float underlayDilate, float underlaySoftness)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.CopyPropertiesFromMaterial(font.material);
        }
        mat.SetFloat("_FaceDilate", faceDilate);
        mat.SetFloat("_OutlineWidth", outlineWidth);
        mat.SetColor("_OutlineColor", outlineColor);
        mat.SetFloat("_OutlineSoftness", 0.04f);
        mat.EnableKeyword("OUTLINE_ON");
        if (enableUnderlay)
        {
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", underlayColor);
            mat.SetFloat("_UnderlayOffsetX", underlayX);
            mat.SetFloat("_UnderlayOffsetY", underlayY);
            mat.SetFloat("_UnderlayDilate", underlayDilate);
            mat.SetFloat("_UnderlaySoftness", underlaySoftness);
        }
        EditorUtility.SetDirty(mat);
    }

    private static void SaveSprite(string path, Texture2D tex)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ConfigureNewImports()
    {
        var sliced = new (string p, int b)[] {
            (SpriteDir + "/UI_PanelDarkBlue.png", 72),
            (SpriteDir + "/UI_PanelSoftCard.png", 72),
            (SpriteDir + "/UI_ButtonYellow.png", 78),
            (SpriteDir + "/UI_ButtonBlue.png", 76),
            (SpriteDir + "/UI_ButtonCyanGlow.png", 70),
            (SpriteDir + "/UI_ButtonPurple.png", 74),
            (SpriteDir + "/UI_ButtonPink.png", 72),
            (SpriteDir + "/UI_ButtonIce.png", 72),
            (SpriteDir + "/UI_ButtonLocked.png", 70),
            (SpriteDir + "/UI_WhitePillFramed.png", 76),
            (SpriteDir + "/UI_RoundedSquareBtn.png", 64),
            (SpriteDir + "/UI_CardFrame.png", 68)
        };
        foreach (var (p, b) in sliced) ImportSprite(p, new Vector4(b, b, b, b));

        ImportSprite(SpriteDir + "/UI_CircleGlossy.png", Vector4.zero);
        ImportSprite(SpriteDir + "/UI_LogoCrest.png", Vector4.zero);
        ImportSprite(IconDir + "/Icon_SparkleTicks.png", Vector4.zero);
        ImportSprite(PortraitDir + "/Portrait_Lumi.png", Vector4.zero);
        ImportSprite(PortraitDir + "/Portrait_Blizz.png", Vector4.zero);
    }

    private static void ImportSprite(string path, Vector4 border)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        imp.spriteBorder = border;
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

    private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - r;
    }

    private static Texture2D MakeGamePanel(int w, int h, float r, Color topCol, Color botCol, Color outerInk, float outerW, Color innerRim, float innerW, Color bottomLip, float lipH, float gloss, bool dropShadow)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        float pad = dropShadow ? 14f : 4f;
        float shadowY = 8f;
        Vector2 half = new Vector2(w * 0.5f - pad, h * 0.5f - pad);
        Vector2 centerShift = new Vector2(0f, dropShadow ? 4f : 0f);

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Vector2 p = new Vector2(x - w * 0.5f + 0.5f, y - h * 0.5f + 0.5f) - centerShift;
            float d = SdRoundedBox(p, half, r);
            float bodyA = Mathf.Clamp01(0.5f - d);

            // Soft outer drop shadow underneath
            Color result = Color.clear;
            if (dropShadow)
            {
                float ds = SdRoundedBox(p + new Vector2(0f, shadowY), half, r);
                float sA = Mathf.Clamp01(1f - Mathf.Max(ds, 0f) / 11f) * 0.42f;
                result = new Color(0.05f, 0.04f, 0.16f, sA);
            }

            if (bodyA > 0.001f)
            {
                float localV = Mathf.Clamp01((p.y + half.y) / (half.y * 2f));
                Color fill = Color.Lerp(botCol, topCol, Mathf.SmoothStep(0.05f, 0.95f, localV));

                // 3D bottom lip bevel inside inner rim
                float distFromBottom = (p.y + half.y) - (outerW + innerW);
                if (lipH > 0f && distFromBottom < lipH)
                {
                    float t = Mathf.Clamp01(1f - distFromBottom / lipH);
                    fill = Color.Lerp(fill, new Color(bottomLip.r, bottomLip.g, bottomLip.b, fill.a), Mathf.SmoothStep(0f, 1f, t));
                }

                // Crisp curved top glossy sheen (casual-game candy shine!)
                if (gloss > 0f && localV > 0.54f)
                {
                    float sheen = Mathf.SmoothStep(0.54f, 0.62f, localV) * (1f - Mathf.SmoothStep(0.88f, 0.96f, localV) * 0.35f) * gloss;
                    fill = Color.Lerp(fill, new Color(1f, 1f, 1f, fill.a), sheen);
                }

                // Inner rim highlight
                float insideRim = Mathf.Clamp01(0.5f - (d + outerW + innerW));
                Color col = Color.Lerp(innerRim, fill, insideRim);

                // Thick outer dark cartoon ink stroke
                float insideOuter = Mathf.Clamp01(0.5f - (d + outerW));
                col = Color.Lerp(outerInk, col, insideOuter);

                // Composite over drop shadow
                float srcA = col.a * bodyA;
                float outA = srcA + result.a * (1f - srcA);
                if (outA > 1e-4f)
                {
                    result.r = (col.r * srcA + result.r * result.a * (1f - srcA)) / outA;
                    result.g = (col.g * srcA + result.g * result.a * (1f - srcA)) / outA;
                    result.b = (col.b * srcA + result.b * result.a * (1f - srcA)) / outA;
                    result.a = outA;
                }
            }
            px[y * w + x] = result;
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakeGlossyCircle(int s, Color topCol, Color botCol, Color outerInk, float outerW, Color innerRim, float innerW)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        float r = s * 0.5f - 12f;
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            Vector2 p = new Vector2(x - s * 0.5f + 0.5f, y - s * 0.5f + 0.5f - 3f);
            float d = p.magnitude - r;
            float a = Mathf.Clamp01(0.5f - d);
            float ds = (p + new Vector2(0f, 6f)).magnitude - r;
            float sA = Mathf.Clamp01(1f - Mathf.Max(ds, 0f) / 9f) * 0.40f;
            Color res = new Color(0.06f, 0.05f, 0.20f, sA);
            if (a > 0.001f)
            {
                float v = Mathf.Clamp01((p.y + r) / (2f * r));
                Color fill = Color.Lerp(botCol, topCol, v);
                if (v > 0.58f) fill = Color.Lerp(fill, Color.white, Mathf.SmoothStep(0.58f, 0.90f, v) * 0.35f);
                float inRim = Mathf.Clamp01(0.5f - (d + outerW + innerW));
                Color col = Color.Lerp(innerRim, fill, inRim);
                float inOut = Mathf.Clamp01(0.5f - (d + outerW));
                col = Color.Lerp(outerInk, col, inOut);
                float srcA = col.a * a;
                float outA = srcA + res.a * (1f - srcA);
                if (outA > 1e-4f)
                {
                    res.r = (col.r * srcA + res.r * res.a * (1f - srcA)) / outA;
                    res.g = (col.g * srcA + res.g * res.a * (1f - srcA)) / outA;
                    res.b = (col.b * srcA + res.b * res.a * (1f - srcA)) / outA;
                    res.a = outA;
                }
            }
            px[y * s + x] = res;
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakeThickCardFrame(int w, int h, float r, float thickness)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        Vector2 half = new Vector2(w * 0.5f - 6f, h * 0.5f - 6f);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Vector2 p = new Vector2(x - w * 0.5f + 0.5f, y - h * 0.5f + 0.5f);
            float d = SdRoundedBox(p, half, r);
            float aOut = Mathf.Clamp01(0.5f - d);
            float aIn = Mathf.Clamp01(0.5f - (d + thickness));
            float a = Mathf.Clamp01(aOut - aIn);
            // Bright glossy rim with crisp outer white glow
            float mid = Mathf.Clamp01(1f - Mathf.Abs(d + thickness * 0.5f) / (thickness * 0.55f));
            Color col = Color.Lerp(new Color(0.85f, 0.85f, 1f, 1f), Color.white, mid * 0.5f);
            px[y * w + x] = new Color(col.r, col.g, col.b, a);
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakePrettyBattleLogoCrest(int w, int h)
    {
        // Stylized fantasy rainbow-pink-violet-cyan arched crest with golden shooting star!
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Vector2 uv = new Vector2((x + 0.5f) / w * 2f - 1f, (y + 0.5f) / h * 2f - 1f);
            // Main soft arched banner pill
            float archY = uv.y - (1f - uv.x * uv.x) * 0.14f + 0.12f;
            float dBanner = SdRoundedBox(new Vector2(uv.x, archY), new Vector2(0.84f, 0.50f), 0.36f);
            float bannerA = Mathf.Clamp01(0.5f - dBanner * (h * 0.5f));

            // Rainbow top halo arc peeking above center
            Vector2 rp = new Vector2(uv.x * 1.6f, (uv.y - 0.05f) * 1.1f);
            float rDist = rp.magnitude;
            float arcMask = Mathf.Clamp01(0.5f - (Mathf.Abs(rDist - 0.68f) - 0.12f) * (h * 0.35f)) * Mathf.SmoothStep(0.05f, 0.25f, uv.y);

            Color col = Color.clear;
            if (arcMask > 0.001f)
            {
                Color arcCol = Color.Lerp(new Color(1.00f, 0.45f, 0.86f, 1f), new Color(0.45f, 0.90f, 1.00f, 1f), Mathf.Clamp01((rDist - 0.56f) / 0.24f));
                col = new Color(arcCol.r, arcCol.g, arcCol.b, arcMask * 0.92f);
            }

            if (bannerA > 0.001f)
            {
                float t = Mathf.Clamp01((uv.x + 0.84f) / 1.68f);
                Color grad = Color.Lerp(new Color(0.46f, 0.34f, 0.96f, 1f), new Color(0.76f, 0.30f, 0.92f, 1f), t);
                Color fill = Color.Lerp(grad * 0.72f, grad * 1.15f, Mathf.Clamp01((archY + 0.5f)));
                fill.a = 1f;
                float inRim = Mathf.Clamp01(0.5f - (dBanner + 0.08f) * (h * 0.5f));
                Color bCol = Color.Lerp(new Color(0.95f, 0.90f, 1.00f, 1f), fill, inRim);
                float inInk = Mathf.Clamp01(0.5f - (dBanner + 0.04f) * (h * 0.5f));
                bCol = Color.Lerp(new Color(0.18f, 0.10f, 0.42f, 1f), bCol, inInk);
                col = Color.Lerp(col, bCol, bannerA);
            }
            px[y * w + x] = col;
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakeSparkleTicksIcon(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            Vector2 p = new Vector2((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f);
            float d1 = SdSeg(p, new Vector2(-0.20f, 0.18f), new Vector2(-0.55f, 0.68f)) - 0.11f;
            float d2 = SdSeg(p, new Vector2( 0.14f, 0.24f), new Vector2( 0.55f, 0.72f)) - 0.11f;
            float d3 = SdSeg(p, new Vector2( 0.24f, -0.08f), new Vector2( 0.72f, 0.10f)) - 0.10f;
            float d = Mathf.Min(d1, Mathf.Min(d2, d3));
            float a = Mathf.Clamp01(0.5f - d * (s * 0.5f));
            px[y * s + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static float SdSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(Vector2.Dot(ba, ba), 1e-6f));
        return (pa - ba * h).magnitude;
    }

    private static void RenderStudioPortrait(string fbxPath, float scale, Color bgTop, Color bgBot, string outPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null) return;
        int layer = 31;
        Vector3 origin = new Vector3(0f, -200f, 0f);
        var rig = new GameObject("__PortraitRig2"); rig.hideFlags = HideFlags.HideAndDontSave;
        rig.transform.position = origin;

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.hideFlags = HideFlags.HideAndDontSave;
        model.transform.SetParent(rig.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
        model.transform.localScale = Vector3.one * scale;
        SetLayerRecursive(model, layer);

        Bounds b = new Bounds(origin + Vector3.up, Vector3.one);
        bool init = false;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.hideFlags = HideFlags.HideAndDontSave;
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(rig.transform, false);
        quad.transform.position = b.center + new Vector3(0f, 0.1f, -2.5f);
        quad.transform.localScale = new Vector3(8f, 8f, 1f);
        quad.layer = layer;
        var bgTex = new Texture2D(2, 64, TextureFormat.RGB24, false);
        for (int y = 0; y < 64; y++)
        {
            Color c = Color.Lerp(bgBot, bgTop, y / 63f);
            bgTex.SetPixel(0, y, c); bgTex.SetPixel(1, y, c);
        }
        bgTex.Apply();
        var bgMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        bgMat.SetTexture("_BaseMap", bgTex);
        quad.GetComponent<Renderer>().sharedMaterial = bgMat;

        var camGo = new GameObject("__PortraitCam2"); camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.cullingMask = 1 << layer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bgTop;
        cam.fieldOfView = 26f;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 20f;
        Vector3 headCenter = new Vector3(b.center.x, b.min.y + b.size.y * 0.69f, b.center.z);
        float dist = Mathf.Max(b.size.y * 1.32f, 2.15f); // tighter hero close-up!
        cam.transform.position = headCenter + new Vector3(0f, 0.05f, dist);
        cam.transform.LookAt(headCenter, Vector3.up);

        var lGo = new GameObject("__PortraitLight2"); lGo.hideFlags = HideFlags.HideAndDontSave;
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.96f, 0.94f); l.intensity = 1.50f;
        l.cullingMask = 1 << layer;
        l.transform.rotation = Quaternion.Euler(20f, 158f, 0f);

        int res = 512;
        var rt = new RenderTexture(res, res, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(res, res, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, res, res), 0, 0); tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());

        cam.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(bgMat); UnityEngine.Object.DestroyImmediate(bgTex);
        UnityEngine.Object.DestroyImmediate(lGo); UnityEngine.Object.DestroyImmediate(camGo); UnityEngine.Object.DestroyImmediate(rig);
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform ch in go.transform) SetLayerRecursive(ch.gameObject, layer);
    }
}

return Step63A1UpgradeUIAssets.Run();
