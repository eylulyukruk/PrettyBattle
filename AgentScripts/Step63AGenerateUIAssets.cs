using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static class Step63AGenerateUIAssets
{
    private const string RootDir = "Assets/UI/CrystalGardenUI";
    private const string SpriteDir = RootDir + "/Sprites";
    private const string IconDir = RootDir + "/Icons";
    private const string PortraitDir = RootDir + "/Portraits";

    public static string Run()
    {
        Directory.CreateDirectory(SpriteDir);
        Directory.CreateDirectory(IconDir);
        Directory.CreateDirectory(PortraitDir);

        // 1. Crisp 9-sliced Rounded UI Sprites (256x256, border = 68px)
        Save9Slice("UI_PanelDarkBlue.png",  MakeGlossyRoundedRect(256, 256, 44f, 6f,
            new Color(0.16f, 0.21f, 0.44f, 0.90f), new Color(0.10f, 0.13f, 0.30f, 0.94f),
            new Color(0.42f, 0.56f, 0.95f, 0.95f), new Color(0.28f, 0.38f, 0.72f, 0.45f), 0.12f), 68);

        Save9Slice("UI_PanelSoftCard.png",  MakeGlossyRoundedRect(256, 256, 40f, 5f,
            new Color(0.23f, 0.27f, 0.52f, 0.88f), new Color(0.16f, 0.19f, 0.40f, 0.92f),
            new Color(0.56f, 0.64f, 0.98f, 0.85f), new Color(0.35f, 0.40f, 0.72f, 0.30f), 0.10f), 64);

        Save9Slice("UI_ButtonYellow.png",   MakeGlossyRoundedRect(256, 256, 52f, 8f,
            new Color(1.00f, 0.91f, 0.28f, 1f), new Color(1.00f, 0.69f, 0.08f, 1f),
            new Color(1.00f, 0.98f, 0.82f, 1f), new Color(0.84f, 0.46f, 0.02f, 0.55f), 0.32f), 72);

        Save9Slice("UI_ButtonBlue.png",     MakeGlossyRoundedRect(256, 256, 48f, 7f,
            new Color(0.26f, 0.58f, 0.99f, 1f), new Color(0.25f, 0.28f, 0.82f, 1f),
            new Color(0.76f, 0.92f, 1.00f, 1f), new Color(0.14f, 0.16f, 0.56f, 0.50f), 0.26f), 68);

        Save9Slice("UI_ButtonCyanGlow.png", MakeGlossyRoundedRect(256, 256, 40f, 8f,
            new Color(0.84f, 0.97f, 1.00f, 1f), new Color(0.54f, 0.87f, 0.99f, 1f),
            new Color(1.00f, 1.00f, 1.00f, 1f), new Color(0.18f, 0.68f, 0.95f, 0.40f), 0.25f), 64);

        Save9Slice("UI_ButtonPurple.png",   MakeGlossyRoundedRect(256, 256, 48f, 7f,
            new Color(0.62f, 0.44f, 0.98f, 1f), new Color(0.39f, 0.26f, 0.84f, 1f),
            new Color(0.88f, 0.82f, 1.00f, 1f), new Color(0.24f, 0.14f, 0.60f, 0.45f), 0.25f), 68);

        Save9Slice("UI_ButtonPink.png",     MakeGlossyRoundedRect(256, 256, 44f, 6f,
            new Color(0.98f, 0.34f, 0.72f, 1f), new Color(0.84f, 0.18f, 0.58f, 1f),
            new Color(1.00f, 0.84f, 0.94f, 1f), new Color(0.55f, 0.08f, 0.35f, 0.40f), 0.24f), 64);

        Save9Slice("UI_ButtonLocked.png",   MakeGlossyRoundedRect(256, 256, 40f, 6f,
            new Color(0.36f, 0.40f, 0.55f, 0.88f), new Color(0.24f, 0.27f, 0.40f, 0.92f),
            new Color(0.56f, 0.60f, 0.76f, 0.75f), new Color(0.16f, 0.18f, 0.28f, 0.40f), 0.08f), 64);

        Save9Slice("UI_PillWhite.png",      MakeGlossyRoundedRect(128, 128, 36f, 0f,
            Color.white, Color.white, Color.white, Color.clear, 0f), 42);

        Save9Slice("UI_CardFrame.png",      MakeHollowRoundedBorder(256, 256, 44f, 14f), 64);

        SaveSimpleSprite(SpriteDir + "/UI_CircleWhite.png", MakeCircle(128, 0f, Color.white, Color.clear));
        SaveSimpleSprite(SpriteDir + "/UI_CircleBadge.png", MakeCircle(128, 8f, Color.white, new Color(0.12f, 0.16f, 0.34f, 1f)));

        // 2. Crisp Vector Icons (128x128)
        SaveSimpleSprite(IconDir + "/Icon_Gear.png",      MakeGearIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Swords.png",    MakeSwordsIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Cards.png",     MakeCardsIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Target.png",    MakeTargetIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Gem.png",       MakeGemIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Lock.png",      MakeLockIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Check.png",     MakeCheckIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_BackArrow.png", MakeBackArrowIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Home.png",      MakeHomeIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Quit.png",      MakeQuitIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Heart.png",     MakeHeartIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Burst.png",     MakeBurstIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Ammo.png",      MakeAmmoIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Reload.png",    MakeReloadIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Star.png",      MakeStarIcon(128));
        SaveSimpleSprite(IconDir + "/Icon_Mascot.png",    MakeMascotIcon(128));

        // 3. Render REAL 3D Fighter Portraits from actual Unity models!
        RenderCharacterPortrait(
            "Assets/Art/Characters/Lumi/Lumi_Armed_AllAnimations.fbx",
            "Assets/Art/Characters/Lumi/Lumi_Armed_Animator.controller",
            2.05f,
            new Color(0.55f, 0.90f, 0.98f, 1f),
            new Color(0.96f, 0.58f, 0.85f, 1f),
            PortraitDir + "/Portrait_Lumi.png");

        RenderCharacterPortrait(
            "Assets/Art/Characters/Blizz/Blizz_Combat_AllAnimations.fbx",
            "Assets/Art/Characters/Blizz/Blizz_Animator.controller",
            1.30f,
            new Color(0.40f, 0.84f, 1.00f, 1f),
            new Color(0.24f, 0.44f, 0.92f, 1f),
            PortraitDir + "/Portrait_Blizz.png");

        SaveSimpleSprite(PortraitDir + "/Portrait_Locked.png", MakeLockedPortrait(256));

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureImports();
        AssetDatabase.SaveAssets();
        return "UI_ASSETS_GENERATED_OK sprites=12 icons=16 portraits=3";
    }

    private static void Save9Slice(string fileName, Texture2D tex, int border)
    {
        string path = SpriteDir + "/" + fileName;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        // Border configured in ConfigureImports
    }

    private static void SaveSimpleSprite(string path, Texture2D tex)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ConfigureImports()
    {
        var borders = new (string file, int b)[] {
            ("UI_PanelDarkBlue.png", 68), ("UI_PanelSoftCard.png", 64),
            ("UI_ButtonYellow.png", 72), ("UI_ButtonBlue.png", 68),
            ("UI_ButtonCyanGlow.png", 64), ("UI_ButtonPurple.png", 68),
            ("UI_ButtonPink.png", 64), ("UI_ButtonLocked.png", 64),
            ("UI_PillWhite.png", 42), ("UI_CardFrame.png", 64)
        };
        foreach (var (f, b) in borders)
            ImportAsSprite(SpriteDir + "/" + f, new Vector4(b, b, b, b));

        ImportAsSprite(SpriteDir + "/UI_CircleWhite.png", Vector4.zero);
        ImportAsSprite(SpriteDir + "/UI_CircleBadge.png", Vector4.zero);

        foreach (var f in Directory.GetFiles(IconDir, "*.png"))
            ImportAsSprite(f.Replace("\\", "/"), Vector4.zero);

        foreach (var f in Directory.GetFiles(PortraitDir, "*.png"))
            ImportAsSprite(f.Replace("\\", "/"), Vector4.zero);
    }

    private static void ImportAsSprite(string assetPath, Vector4 border)
    {
        var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        imp.spriteBorder = border;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.alphaIsTransparency = true;
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();
    }

    private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - r;
    }

    private static Texture2D MakeGlossyRoundedRect(int w, int h, float r, float borderW, Color topCol, Color botCol, Color borderCol, Color bevelCol, float glossAmt)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        Vector2 half = new Vector2(w * 0.5f - 4f, h * 0.5f - 4f);
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x - w * 0.5f + 0.5f, y - h * 0.5f + 0.5f);
                float d = SdRoundedBox(p, half, r);
                float outerAlpha = Mathf.Clamp01(0.5f - d);
                if (outerAlpha <= 0.001f) { px[y * w + x] = Color.clear; continue; }

                Color fill = Color.Lerp(botCol, topCol, Mathf.SmoothStep(0f, 1f, v));
                // Subtle bottom bevel inside
                if (v < 0.14f) fill = Color.Lerp(fill, bevelCol, (1f - v / 0.14f) * bevelCol.a);
                // Glossy top band
                if (glossAmt > 0f && v > 0.58f)
                {
                    float g = Mathf.SmoothStep(0.58f, 0.92f, v) * glossAmt;
                    fill = Color.Lerp(fill, new Color(1f, 1f, 1f, fill.a), g);
                }

                if (borderW > 0f)
                {
                    float inner = Mathf.Clamp01(0.5f - (d + borderW));
                    fill = Color.Lerp(borderCol, fill, inner);
                }
                fill.a *= outerAlpha;
                px[y * w + x] = fill;
            }
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakeHollowRoundedBorder(int w, int h, float r, float thickness)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Vector2 p = new Vector2(x - w * 0.5f + 0.5f, y - h * 0.5f + 0.5f);
            float d = SdRoundedBox(p, half, r);
            float aOut = Mathf.Clamp01(0.5f - d);
            float aIn = Mathf.Clamp01(0.5f - (d + thickness));
            float a = Mathf.Clamp01(aOut - aIn);
            px[y * w + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakeCircle(int s, float borderW, Color fillCol, Color borderCol)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        float r = s * 0.5f - 2f;
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = new Vector2(x - s * 0.5f + 0.5f, y - s * 0.5f + 0.5f).magnitude - r;
            float a = Mathf.Clamp01(0.5f - d);
            if (a <= 0.001f) { px[y * s + x] = Color.clear; continue; }
            Color c = fillCol;
            if (borderW > 0f)
            {
                float inner = Mathf.Clamp01(0.5f - (d + borderW));
                c = Color.Lerp(borderCol, fillCol, inner);
            }
            c.a *= a;
            px[y * s + x] = c;
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    // ---- Crisp SDF Icon Generators (all white so UI Image.color tints cleanly!) ----
    private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(Vector2.Dot(ba, ba), 1e-6f));
        return (pa - ba * h).magnitude;
    }

    private static Texture2D RenderSDF(int s, Func<Vector2, float> sdf)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            Vector2 p = new Vector2((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f);
            float d = sdf(p) * (s * 0.5f);
            float a = Mathf.Clamp01(0.5f - d);
            px[y * s + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static Texture2D MakeGearIcon(int s) => RenderSDF(s, p =>
    {
        float r = p.magnitude;
        float ang = Mathf.Atan2(p.y, p.x);
        float teeth = 0.58f + 0.14f * Mathf.Clamp(Mathf.Cos(ang * 8f) * 2.2f, -1f, 1f);
        float outer = r - teeth;
        float hole = 0.26f - r;
        return Mathf.Max(outer, hole);
    });

    private static Texture2D MakeSwordsIcon(int s) => RenderSDF(s, p =>
    {
        float b1 = SdSegment(p, new Vector2(-0.55f, -0.55f), new Vector2(0.60f, 0.60f)) - 0.11f;
        float g1 = SdSegment(p, new Vector2(-0.48f, -0.10f), new Vector2(-0.10f, -0.48f)) - 0.08f;
        float b2 = SdSegment(p, new Vector2(0.55f, -0.55f), new Vector2(-0.60f, 0.60f)) - 0.11f;
        float g2 = SdSegment(p, new Vector2(0.48f, -0.10f), new Vector2(0.10f, -0.48f)) - 0.08f;
        return Mathf.Min(Mathf.Min(b1, g1), Mathf.Min(b2, g2));
    });

    private static Texture2D MakeCardsIcon(int s) => RenderSDF(s, p =>
    {
        // Back tilted card
        float c1 = Mathf.Cos(0.25f), s1 = Mathf.Sin(0.25f);
        Vector2 p1 = new Vector2(p.x * c1 - p.y * s1 + 0.18f, p.x * s1 + p.y * c1 - 0.05f);
        float card1 = SdRoundedBox(p1, new Vector2(0.36f, 0.50f), 0.10f);
        // Front card with inner cutout
        Vector2 p2 = new Vector2(p.x - 0.12f, p.y + 0.04f);
        float card2 = SdRoundedBox(p2, new Vector2(0.38f, 0.52f), 0.10f);
        float inner = -(SdRoundedBox(p2, new Vector2(0.25f, 0.38f), 0.06f));
        float dot = (p2 - new Vector2(0f, 0.06f)).magnitude - 0.14f;
        return Mathf.Min(card1, Mathf.Min(Mathf.Max(card2, inner), dot));
    });

    private static Texture2D MakeTargetIcon(int s) => RenderSDF(s, p =>
    {
        float r = p.magnitude;
        float ring = Mathf.Abs(r - 0.52f) - 0.09f;
        float dot = r - 0.18f;
        float h1 = SdSegment(p, new Vector2(-0.78f, 0f), new Vector2(-0.34f, 0f)) - 0.07f;
        float h2 = SdSegment(p, new Vector2(0.34f, 0f), new Vector2(0.78f, 0f)) - 0.07f;
        float v1 = SdSegment(p, new Vector2(0f, -0.78f), new Vector2(0f, -0.34f)) - 0.07f;
        float v2 = SdSegment(p, new Vector2(0f, 0.34f), new Vector2(0f, 0.78f)) - 0.07f;
        return Mathf.Min(Mathf.Min(ring, dot), Mathf.Min(Mathf.Min(h1, h2), Mathf.Min(v1, v2)));
    });

    private static Texture2D MakeGemIcon(int s) => RenderSDF(s, p =>
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), p.y);
        float top = q.y - 0.56f;
        float upperSide = Vector2.Dot(q - new Vector2(0.70f, 0.16f), new Vector2(0.8f, 0.6f).normalized);
        float lowerSide = Vector2.Dot(q - new Vector2(0.0f, -0.70f), new Vector2(0.76f, -0.65f).normalized);
        return Mathf.Max(top, Mathf.Max(upperSide, lowerSide));
    });

    private static Texture2D MakeLockIcon(int s) => RenderSDF(s, p =>
    {
        float body = SdRoundedBox(p - new Vector2(0f, -0.22f), new Vector2(0.46f, 0.40f), 0.10f);
        float shackle = Mathf.Max(Mathf.Abs((p - new Vector2(0f, 0.22f)).magnitude - 0.30f) - 0.09f, -(p.y - 0.14f));
        float keyHole = (p - new Vector2(0f, -0.18f)).magnitude - 0.10f;
        return Mathf.Max(Mathf.Min(body, shackle), -keyHole);
    });

    private static Texture2D MakeCheckIcon(int s) => RenderSDF(s, p =>
    {
        float s1 = SdSegment(p, new Vector2(-0.56f, -0.02f), new Vector2(-0.14f, -0.44f)) - 0.14f;
        float s2 = SdSegment(p, new Vector2(-0.14f, -0.44f), new Vector2(0.60f, 0.44f)) - 0.14f;
        return Mathf.Min(s1, s2);
    });

    private static Texture2D MakeBackArrowIcon(int s) => RenderSDF(s, p =>
    {
        float s1 = SdSegment(p, new Vector2(0.28f, 0.50f), new Vector2(-0.28f, 0.0f)) - 0.14f;
        float s2 = SdSegment(p, new Vector2(-0.28f, 0.0f), new Vector2(0.28f, -0.50f)) - 0.14f;
        return Mathf.Min(s1, s2);
    });

    private static Texture2D MakeHomeIcon(int s) => RenderSDF(s, p =>
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), p.y);
        float roof = Mathf.Max(Vector2.Dot(q - new Vector2(0f, 0.68f), new Vector2(0.68f, 0.73f).normalized), 0.02f - p.y);
        float body = SdRoundedBox(p - new Vector2(0f, -0.24f), new Vector2(0.46f, 0.36f), 0.06f);
        float door = SdRoundedBox(p - new Vector2(0f, -0.42f), new Vector2(0.14f, 0.20f), 0.04f);
        return Mathf.Max(Mathf.Min(roof, body), -door);
    });

    private static Texture2D MakeQuitIcon(int s) => RenderSDF(s, p =>
    {
        float r = p.magnitude;
        float ang = Mathf.Atan2(p.x, p.y);
        float ring = Mathf.Max(Mathf.Abs(r - 0.50f) - 0.11f, 0.48f - Mathf.Abs(ang));
        float bar = SdSegment(p, new Vector2(0f, 0.08f), new Vector2(0f, 0.70f)) - 0.11f;
        return Mathf.Min(ring, bar);
    });

    private static Texture2D MakeHeartIcon(int s) => RenderSDF(s, p =>
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), p.y + 0.12f);
        float c = (q - new Vector2(0.28f, 0.28f)).magnitude - 0.34f;
        float tri = Mathf.Max(Vector2.Dot(q - new Vector2(0f, -0.52f), new Vector2(0.74f, -0.67f).normalized), q.y - 0.28f);
        return Mathf.Min(c, tri);
    });

    private static Texture2D MakeBurstIcon(int s) => RenderSDF(s, p =>
    {
        float r = p.magnitude;
        float ang = Mathf.Atan2(p.y, p.x);
        float star = 0.44f + 0.28f * Mathf.Cos(ang * 7f);
        return r - star;
    });

    private static Texture2D MakeAmmoIcon(int s) => RenderSDF(s, p =>
    {
        float b1 = SdRoundedBox(p - new Vector2(-0.42f, -0.02f), new Vector2(0.13f, 0.46f), 0.11f);
        float b2 = SdRoundedBox(p - new Vector2( 0.00f, -0.02f), new Vector2(0.13f, 0.46f), 0.11f);
        float b3 = SdRoundedBox(p - new Vector2( 0.42f, -0.02f), new Vector2(0.13f, 0.46f), 0.11f);
        return Mathf.Min(b1, Mathf.Min(b2, b3));
    });

    private static Texture2D MakeReloadIcon(int s) => RenderSDF(s, p =>
    {
        float r = p.magnitude;
        float ang = Mathf.Atan2(p.y, p.x);
        float arc = Mathf.Max(Mathf.Abs(r - 0.48f) - 0.10f, -(Mathf.Abs(ang - 0.6f) - 0.45f));
        float tip = SdSegment(p, new Vector2(0.32f, 0.56f), new Vector2(0.62f, 0.34f)) - 0.09f;
        float tip2 = SdSegment(p, new Vector2(0.32f, 0.56f), new Vector2(0.38f, 0.22f)) - 0.09f;
        return Mathf.Min(arc, Mathf.Min(tip, tip2));
    });

    private static Texture2D MakeStarIcon(int s) => RenderSDF(s, p =>
    {
        float r = p.magnitude;
        float ang = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
        float star = 0.46f + 0.28f * Mathf.Cos(ang * 5f);
        return r - star;
    });

    private static Texture2D MakeMascotIcon(int s) => RenderSDF(s, p =>
    {
        // Cute cat/bear silhouette face
        float head = (p - new Vector2(0f, -0.08f)).magnitude - 0.56f;
        float earL = (p - new Vector2(-0.42f, 0.42f)).magnitude - 0.24f;
        float earR = (p - new Vector2( 0.42f, 0.42f)).magnitude - 0.24f;
        float eyeL = (p - new Vector2(-0.20f, -0.04f)).magnitude - 0.11f;
        float eyeR = (p - new Vector2( 0.20f, -0.04f)).magnitude - 0.11f;
        float body = Mathf.Min(head, Mathf.Min(earL, earR));
        return Mathf.Max(body, -Mathf.Min(eyeL, eyeR));
    });

    private static Texture2D MakeLockedPortrait(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            Vector2 p = new Vector2((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f);
            Color bg = Color.Lerp(new Color(0.14f, 0.18f, 0.36f, 1f), new Color(0.24f, 0.30f, 0.56f, 1f), (y / (float)s));
            // Cute cat/hero silhouette
            float head = (p - new Vector2(0f, 0.16f)).magnitude - 0.42f;
            float earL = (p - new Vector2(-0.32f, 0.54f)).magnitude - 0.18f;
            float earR = (p - new Vector2( 0.32f, 0.54f)).magnitude - 0.18f;
            float body = (p - new Vector2(0f, -0.58f)).magnitude - 0.58f;
            float sil = Mathf.Min(Mathf.Min(head, body), Mathf.Min(earL, earR));
            float mask = Mathf.Clamp01(0.5f - sil * (s * 0.5f));
            px[y * s + x] = Color.Lerp(bg, new Color(0.08f, 0.10f, 0.22f, 1f), mask * 0.92f);
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    private static void RenderCharacterPortrait(string fbxPath, string animPath, float scale, Color bgTop, Color bgBot, string outPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null) throw new Exception($"Portrait FBX missing: {fbxPath}");

        // Render in isolated far-off coordinates (Y = -200) on Layer 31 so nothing in active scene interferes!
        int layer = 31;
        Vector3 origin = new Vector3(0f, -200f, 0f);
        var rig = new GameObject("__PortraitRig"); rig.hideFlags = HideFlags.HideAndDontSave;
        rig.transform.position = origin;

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.hideFlags = HideFlags.HideAndDontSave;
        model.transform.SetParent(rig.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, -12f, 0f); // faces +Z toward studio camera!
        model.transform.localScale = Vector3.one * scale;
        SetLayerRecursive(model, layer);

        // Evaluate bounds
        Bounds b = new Bounds(origin + Vector3.up * 1.0f, Vector3.one);
        bool init = false;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }

        // Studio backdrop quad behind model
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

        // Studio camera focused tightly on head + upper torso
        var camGo = new GameObject("__PortraitCam"); camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.cullingMask = 1 << layer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bgTop;
        cam.fieldOfView = 28f;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 20f;
        Vector3 headCenter = new Vector3(b.center.x, b.min.y + b.size.y * 0.68f, b.center.z);
        float dist = Mathf.Max(b.size.y * 1.48f, 2.40f);
        cam.transform.position = headCenter + new Vector3(0f, 0.06f, dist);
        cam.transform.LookAt(headCenter, Vector3.up);
        // Studio light shining from camera front-top-right
        var lGo = new GameObject("__PortraitLight"); lGo.hideFlags = HideFlags.HideAndDontSave;
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.97f, 0.93f); l.intensity = 1.45f;
        l.cullingMask = 1 << layer;
        l.transform.rotation = Quaternion.Euler(22f, 160f, 0f);

        int res = 512;
        var rt = new RenderTexture(res, res, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(res, res, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, res, res), 0, 0); tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());

        cam.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(bgMat);
        UnityEngine.Object.DestroyImmediate(bgTex);
        UnityEngine.Object.DestroyImmediate(lGo);
        UnityEngine.Object.DestroyImmediate(camGo);
        UnityEngine.Object.DestroyImmediate(rig);
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform ch in go.transform) SetLayerRecursive(ch.gameObject, layer);
    }
}

return Step63AGenerateUIAssets.Run();
