using System;
using System.IO;
using System.Linq;
using System.Text;
using PrettyBattle.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Step63A7Redesign
{
    private const string ShotDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string SpriteDir = "Assets/UI/CrystalGardenUI/Sprites";
    private const string IconDir = "Assets/UI/CrystalGardenUI/Icons";
    private const string CustomPortraitDir = "Assets/UI/CrystalGardenUI/Portraits/Custom";
    private const string MatDir = "Assets/UI/CrystalGardenUI/Materials";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const int HeroPreviewLayer = 30;

    private static TMP_FontAsset font;
    private static Material matWhiteOut;
    private static Material matBodyCrisp;
    private static Material matDarkBold;

    public static string Run()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        matWhiteOut = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_PB_WhiteOutlined.mat");
        matBodyCrisp = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_PB_BodyCrisp.mat");
        matDarkBold = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_PB_DarkBold.mat");

        var sb = new StringBuilder();
        bool pass = true;

        pass &= UpgradeMainLobby(sb);
        pass &= UpgradeFighterSelection(sb);

        // Return cleanly to Arena_CrystalGarden.unity (100% UNTOUCHED!)
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();

        sb.AppendLine($"OVERALL_63A7_PASS={pass}");
        return sb.ToString();
    }

    // =========================================================================
    // ISOLATED 3-POINT HERO STUDIO LIGHTING (Layer 30 ONLY — zero environment washout!)
    // =========================================================================
    private static void SetupIsolatedThreePointHeroLighting(bool isCharSel)
    {
        // Put FighterTurntable (Lumi & Blizz display models) onto Layer 30
        var turntable = GameObject.Find("FighterTurntable");
        if (turntable != null) SetLayerRecursive(turntable, HeroPreviewLayer);

        // Exclude Layer 30 from existing environment directional lights & soften background brightness so hero POPS!
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.name.StartsWith("HeroStudio_")) continue;
            l.cullingMask &= ~(1 << HeroPreviewLayer);
            if (l.name == "Directional Light")
            {
                l.intensity = isCharSel ? 1.05f : 1.15f;
                l.shadowStrength = 0.45f;
            }
            else if (l.name == "HeroRimLight")
            {
                l.intensity = 0.35f;
            }
            EditorUtility.SetDirty(l);
        }

        // Remove any prior HeroStudio_* lights cleanly (idempotent)
        var oldRig = GameObject.Find("HeroStudioLightingRig");
        if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig);

        var rig = new GameObject("HeroStudioLightingRig").transform;
        int heroMask = 1 << HeroPreviewLayer;

        // 1. KEY LIGHT: Soft warm-white from front & slightly above-left (flattering hero face, suit & weapon)
        AddStudioLight(rig, "HeroStudio_KeyLight",
            rot: Quaternion.Euler(22f, 160f, 0f),
            col: new Color(1.00f, 0.97f, 0.93f, 1f),
            intensity: 1.55f,
            mask: heroMask);

        // 2. FILL LIGHT: Gentle cool cyan/turquoise from opposite front-right (lifts face & chin shadows!)
        AddStudioLight(rig, "HeroStudio_FillLight",
            rot: Quaternion.Euler(14f, -142f, 0f),
            col: new Color(0.72f, 0.95f, 1.00f, 1f),
            intensity: 0.72f,
            mask: heroMask);

        // 3. RIM LIGHT: Subtle lavender-pink backlight (clean silhouette separation from pastel backdrop!)
        AddStudioLight(rig, "HeroStudio_RimLight",
            rot: Quaternion.Euler(18f, -16f, 0f),
            col: new Color(0.96f, 0.74f, 1.00f, 1f),
            intensity: 0.85f,
            mask: heroMask);

        // Ensure Main Camera renders Layer 30
        if (Camera.main != null) Camera.main.cullingMask |= heroMask;
    }

    private static void AddStudioLight(Transform parent, string name, Quaternion rot, Color col, float intensity, int mask)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.rotation = rot;
        var l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = col;
        l.intensity = intensity;
        l.shadows = LightShadows.None; // Zero realtime shadow cost!
        l.cullingMask = mask;
    }

    // =========================================================================
    // PART 2, 3, 4: MAIN LOBBY UPGRADES (Lighting + Profile Widget + FIGHTERS Tile)
    // =========================================================================
    private static bool UpgradeMainLobby(StringBuilder sb)
    {
        var mm = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        var canvas = GameObject.Find("MainMenuCanvas")?.transform;
        var lobby = canvas?.GetComponent<MainLobbyController>();
        if (canvas == null || lobby == null) throw new Exception("MainMenuCanvas or MainLobbyController missing!");

        // 1. Apply 3-Point Isolated Studio Lighting + slightly richer pastel backdrop contrast
        SetupIsolatedThreePointHeroLighting(false);
        var plaza = GameObject.Find("PastelPlazaFloor")?.GetComponent<Renderer>();
        if (plaza != null && plaza.sharedMaterial != null)
        {
            plaza.sharedMaterial.SetColor("_BaseColor", new Color(0.68f, 0.65f, 0.90f, 1f));
            EditorUtility.SetDirty(plaza.sharedMaterial);
        }

        // 2. PART 3 — REDESIGN PLAYER PROFILE WIDGET (Top-Left, Compact, Cohesive, Integrated!)
        var oldProf = canvas.Find("ProfileCard");
        if (oldProf != null) UnityEngine.Object.DestroyImmediate(oldProf.gameObject);

        var prof = MakePanel(canvas, "ProfileCard", Spr("UI_PanelDarkBlue"),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(34f, -26f), new Vector2(464f, 118f));

        // Left: Crisp cyan-framed avatar portrait box
        var avatarBox = MakeImage(prof, "AvatarBox", Spr("UI_ButtonCyanGlow"),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(18f, 2f), new Vector2(84f, 84f), Color.white, true);
        MakeImage(avatarBox.transform, "AvatarIcon", Icon("Icon_Mascot"),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 2f), new Vector2(50f, 50f), new Color(0.14f, 0.16f, 0.42f, 1f), false);

        // Right-Top Row: Username "eyll" + sleek integrated "LV. 1" pill badge
        var playerNameTmp = MakeTmp(prof, "PlayerName", "eyll", 32, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(118f, -18f), new Vector2(196f, 40f), matWhiteOut);

        var lvlPill = MakePanel(prof, "LevelPill", Spr("UI_ButtonPurple"),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -18f), new Vector2(104f, 40f));
        var playerLvlTmp = MakeTmp(lvlPill, "LevelText", "LV. 1", 20, Color.white, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, matWhiteOut);

        // Right-Bottom Row: Clean dark framed XP Progress Bar with solid accurate 30% fill + "30 / 100 XP"
        var xpFrame = MakeImage(prof, "XpBarBg", Spr("UI_PillWhite"),
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(116f, 22f), new Vector2(326f, 34f), new Color(0.08f, 0.09f, 0.26f, 1f), true);

        // Inner mask container so solid fill never bleeds past rounded edges
        var xpMaskGo = new GameObject("XpFillMask"); xpMaskGo.layer = 5; xpMaskGo.transform.SetParent(xpFrame.transform, false);
        var xpMaskRt = xpMaskGo.AddComponent<RectTransform>();
        xpMaskRt.anchorMin = Vector2.zero; xpMaskRt.anchorMax = Vector2.one;
        xpMaskRt.offsetMin = new Vector2(5f, 5f); xpMaskRt.offsetMax = new Vector2(-5f, -5f);
        var xpMaskImg = xpMaskGo.AddComponent<Image>();
        xpMaskImg.sprite = Spr("UI_PillWhite"); xpMaskImg.type = Image.Type.Sliced; xpMaskImg.color = Color.white;
        var maskComp = xpMaskGo.AddComponent<Mask>(); maskComp.showMaskGraphic = false;

        var xpFillGo = new GameObject("XpFill"); xpFillGo.layer = 5; xpFillGo.transform.SetParent(xpMaskGo.transform, false);
        var xpFillRt = xpFillGo.AddComponent<RectTransform>();
        xpFillRt.anchorMin = Vector2.zero; xpFillRt.anchorMax = Vector2.one; xpFillRt.offsetMin = Vector2.zero; xpFillRt.offsetMax = Vector2.zero;
        var xpFill = xpFillGo.AddComponent<Image>();
        xpFill.sprite = Spr("UI_SolidBarFill");
        xpFill.color = new Color(0.46f, 0.78f, 1.00f, 1f);
        xpFill.type = Image.Type.Filled; xpFill.fillMethod = Image.FillMethod.Horizontal; xpFill.fillAmount = 0.30f;

        var playerXpTmp = MakeTmp(xpFrame.transform, "XpText", "30 / 100 XP", 18, Color.white, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, matBodyCrisp);

        // 3. PART 4 — REDESIGN FIGHTERS BUTTON (Cohesive Rounded-Square Tile with Integrated Icon!)
        var oldFighters = canvas.Find("FightersButton");
        if (oldFighters != null) UnityEngine.Object.DestroyImmediate(oldFighters.gameObject);

        var fightersTf = MakePanel(canvas, "FightersButton", Spr("UI_FightersTile"),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(44f, 26f), new Vector2(218f, 206f));
        var fightersBtn = fightersTf.gameObject.AddComponent<Button>();
        fightersBtn.targetGraphic = fightersTf.GetComponent<Image>();
        SetupButtonColors(fightersBtn);
        fightersTf.gameObject.AddComponent<UIButtonFeedback>();

        // Subtle inner soft glow circle behind the integrated Fighters icon
        var iconHalo = MakeImage(fightersTf, "IconHalo", Spr("UI_CircleWhite"),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 30f), new Vector2(98f, 98f), new Color(0.75f, 0.92f, 1.00f, 0.22f), false);
        MakeImage(iconHalo.transform, "FightersIcon", Icon("Icon_Cards"),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(68f, 68f), Color.white, false);

        MakeTmp(fightersTf, "Label", "FIGHTERS", 25, Color.white, TextAlignmentOptions.Center,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 32f), new Vector2(-28f, 36f), matWhiteOut);

        // Re-bind updated Profile & FightersButton refs on existing MainLobbyController
        var so = new SerializedObject(lobby);
        so.FindProperty("playerNameText").objectReferenceValue = playerNameTmp;
        so.FindProperty("playerLevelText").objectReferenceValue = playerLvlTmp;
        so.FindProperty("playerXpText").objectReferenceValue = playerXpTmp;
        so.FindProperty("xpFillImage").objectReferenceValue = xpFill;
        so.FindProperty("fightersButton").objectReferenceValue = fightersBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Keep Settings modal crisp with refined body material
        RefineSceneBodyText(mm, new[] { "VolLabel", "FsLabel", "GemTitle", "GemSoon" });

        EditorSceneManager.MarkSceneDirty(mm);
        EditorSceneManager.SaveScene(mm);

        bool refsOk = CheckNoNullRefs(lobby, sb, "MainLobbyController");
        bool logoOk = GameObject.Find("PrettyBattleLogo")?.GetComponent<Image>()?.sprite?.name == "PrettyBattle_Logo_Transparent";
        bool topRightOk = GameObject.Find("SettingsButton") != null && GameObject.Find("QuitShortcutButton") == null;
        sb.AppendLine($"MAINLOBBY_63A7_OK={refsOk && logoOk && topRightOk} refs={refsOk} logo={logoOk} topRightOnlySettings={topRightOk}");

        // Capture 1920x1080 & 1280x720 Main Lobby AFTER screenshots!
        EvaluateIdle("Lumi_Display", "Lumi_Armature|Lumi_Idle");
        CaptureShot(Camera.main, "63a7_01_main_lobby_1920x1080.png", 1920, 1080);
        CaptureShot(Camera.main, "63a7_05_main_lobby_1280x720.png",  1280, 720);

        return refsOk && logoOk && topRightOk;
    }

    // =========================================================================
    // PART 5, 6, 7, 8, 9, 10: FIGHTER SELECTION COMPLETE BOTTOM-STRIP REDESIGN
    // =========================================================================
    private static bool UpgradeFighterSelection(StringBuilder sb)
    {
        var cs = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);
        var canvas = GameObject.Find("CharacterSelectionCanvas")?.transform;
        var ctrl = canvas?.GetComponent<CharacterSelectionController>();
        if (canvas == null || ctrl == null) throw new Exception("CharacterSelectionCanvas or Controller missing!");

        // 1. PART 10 — REFINED BACKGROUND & CONTRAST (Less washed-out, richer violet-pink-blue depth!)
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_UI_CharSelSky.mat");
        if (skyMat != null)
        {
            skyMat.SetColor("_ZenithColor",     new Color(0.24f, 0.19f, 0.62f, 1f)); // rich royal twilight-violet
            skyMat.SetColor("_MidSkyColor",     new Color(0.44f, 0.36f, 0.84f, 1f)); // luminous periwinkle
            skyMat.SetColor("_HorizonColor",    new Color(0.92f, 0.68f, 0.90f, 1f)); // soft pastel rose-pink
            skyMat.SetColor("_HorizonWarmTint", new Color(0.62f, 0.84f, 1.00f, 1f)); // gentle sky-blue glow!
            skyMat.SetColor("_LowerMistColor",  new Color(0.46f, 0.38f, 0.78f, 1f));
            skyMat.SetColor("_NadirColor",      new Color(0.26f, 0.22f, 0.56f, 1f));
            skyMat.SetColor("_CloudLitColor",   new Color(1.00f, 0.92f, 0.98f, 1f));
            skyMat.SetColor("_CloudShadowColor",new Color(0.52f, 0.44f, 0.82f, 1f));
            skyMat.SetFloat("_CloudOpacity",    0.76f);
            EditorUtility.SetDirty(skyMat);
        }
        RenderSettings.fogColor = new Color(0.54f, 0.44f, 0.82f, 1f);
        RenderSettings.fogStartDistance = 12f;
        RenderSettings.fogEndDistance = 30f;

        var floor = GameObject.Find("PastelPlazaFloor")?.GetComponent<Renderer>();
        if (floor != null && floor.sharedMaterial != null)
        {
            // Dedicated deeper floor material for CharacterSelection so MainMenu's pastel plaza stays bright!
            var csFloorMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_UI_CharSelPlaza.mat");
            if (csFloorMat == null)
            {
                csFloorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(csFloorMat, MatDir + "/M_UI_CharSelPlaza.mat");
            }
            csFloorMat.SetColor("_BaseColor", new Color(0.36f, 0.31f, 0.66f, 1f));
            csFloorMat.SetFloat("_Smoothness", 0.42f);
            EditorUtility.SetDirty(csFloorMat);
            floor.sharedMaterial = csFloorMat;
        }

        // Apply 3-Point Isolated Hero Studio Lighting!
        SetupIsolatedThreePointHeroLighting(true);

        // 2. REFRAME 3D HERO + PODIUM INTO LEFT-CENTER HERO COLUMN (X = ~34% of screen, strictly ABOVE SELECT & BOTTOM CARDS!)
        // Hero pedestal at (0, 0, 0). Shifting camera & look target to +X (+1.18) puts the hero cleanly at left-center!
        var ped = GameObject.Find("HeroPedestal");
        if (ped != null) ped.transform.position = new Vector3(0f, 0f, 0f);
        if (Camera.main != null)
        {
            Camera.main.fieldOfView = 38f;
            // Looking at X=+1.22 puts X=0 hero cleanly at left-center (~34.5% of 1920px = 662px!),
            // and looking at Y=0.42 shifts hero+podium UPWARD so podium ends cleanly ABOVE SELECT button & bottom cards!
            Camera.main.transform.position = new Vector3(1.22f, 1.85f, -6.55f);
            Camera.main.transform.LookAt(new Vector3(1.22f, 0.42f, 0f), Vector3.up);
        }

        // 3. PART 5 — REDESIGN TOP-LEFT HEADER (Distinct Lavender-Indigo Page Header, NOT a Profile Bar!)
        var backBtn = GameObject.Find("BackButton")?.GetComponent<Button>();
        if (backBtn != null)
        {
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchoredPosition = new Vector2(28f, -20f);
            brt.sizeDelta = new Vector2(88f, 88f);
        }

        var oldHdr = canvas.Find("HeaderBar");
        if (oldHdr != null) UnityEngine.Object.DestroyImmediate(oldHdr.gameObject);

        var hdr = MakePanel(canvas, "HeaderBar", Spr("UI_HeaderTitleBanner"),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(128f, -14f), new Vector2(374f, 104f));
        // Subtle glowing accent bar on left inner edge
        MakeImage(hdr, "TitleAccentBar", Spr("UI_PillWhite"),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(22f, 2f), new Vector2(8f, 54f), new Color(0.36f, 0.92f, 1.00f, 1f), true);

        MakeTmp(hdr, "HeaderTitle", "FIGHTERS", 36, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(44f, -14f), new Vector2(-58f, 42f), matWhiteOut);
        var countTmp = MakeTmp(hdr, "FighterCount", "2 OF 3 AVAILABLE", 17.5f, new Color(0.68f, 0.94f, 1.00f, 1f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
            new Vector2(46f, 22f), new Vector2(-58f, 26f), matBodyCrisp);

        // Update Top-Right XP Pill label cleanly ("LV. 1")
        var topLvl = GameObject.Find("TopXpPill/TopLevel")?.GetComponent<TMP_Text>();
        if (topLvl != null) topLvl.text = "LV. 1";

        // 4. REMOVE OLD VERTICAL LEFT ROSTER PANEL COMPLETELY!
        var oldRoster = canvas.Find("RosterPanel");
        if (oldRoster != null) UnityEngine.Object.DestroyImmediate(oldRoster.gameObject);

        // 5. RIGHT-SIDE FIGHTER INFO PANEL (Clean, Unobstructed, Crisp Typography!)
        var infoPanel = canvas.Find("FighterInfoPanel");
        if (infoPanel != null)
        {
            var irt = infoPanel.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(1f, 0.5f);
            irt.anchorMax = new Vector2(1f, 0.5f);
            irt.pivot = new Vector2(1f, 0.5f);
            irt.anchoredPosition = new Vector2(-34f, -34f);
            irt.sizeDelta = new Vector2(588f, 774f);
            RefineInfoPanelTypography(infoPanel);
        }

        // 6. CENTER COLUMN ANCHOR (~34.5% of screen width -> centered dead on the 3D Hero, ~662px in 1920x1080!)
        // Using relative X anchor (0.345f) guarantees perfect alignment at BOTH 1920x1080 AND 1280x720!
        var heroCol = new Vector2(0.345f, 0f);
        var heroMid = new Vector2(0.345f, 0.5f);

        // Flanking Left/Right Carousel Arrows beside the 3D hero!
        var prevBtn = GameObject.Find("PrevFighterButton")?.GetComponent<Button>();
        var nextBtn = GameObject.Find("NextFighterButton")?.GetComponent<Button>();
        if (prevBtn != null)
        {
            var rt = prevBtn.GetComponent<RectTransform>();
            rt.anchorMin = heroMid; rt.anchorMax = heroMid; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-285f, 90f);
            rt.sizeDelta = new Vector2(78f, 78f);
        }
        if (nextBtn != null)
        {
            var rt = nextBtn.GetComponent<RectTransform>();
            rt.anchorMin = heroMid; rt.anchorMax = heroMid; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(285f, 90f);
            rt.sizeDelta = new Vector2(78f, 78f);
        }

        // 7. PART 9 — SELECT / SELECTED BUTTON (Centered BELOW 3D Podium & ABOVE Bottom Cards!)
        var selectBtn = GameObject.Find("SelectConfirmButton")?.GetComponent<Button>();
        if (selectBtn != null)
        {
            var rt = selectBtn.GetComponent<RectTransform>();
            rt.anchorMin = heroCol; rt.anchorMax = heroCol; rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 256f); // strictly ABOVE bottom tray (top=236) & BELOW podium!
            rt.sizeDelta = new Vector2(336f, 88f);
            var lbl = selectBtn.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
            {
                lbl.fontSize = 32f;
                lbl.fontSharedMaterial = matWhiteOut;
                lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(22f, 3f);
            }
            var chk = selectBtn.transform.Find("SelectCheckIcon");
            if (chk != null)
            {
                var crt = chk.GetComponent<RectTransform>();
                crt.anchoredPosition = new Vector2(34f, 3f);
                crt.sizeDelta = new Vector2(40f, 40f);
            }
        }

        // 8. PART 6 & 7 — HORIZONTAL BOTTOM FIGHTER STRIP: [ LUMI ]  [ BLIZZ ]  [ NYX ]
        var oldStrip = canvas.Find("BottomFighterStrip");
        if (oldStrip != null) UnityEngine.Object.DestroyImmediate(oldStrip.gameObject);

        var stripTray = MakePanel(canvas, "BottomFighterStrip", Spr("UI_BottomStripTray"),
            heroCol, heroCol, new Vector2(0.5f, 0f),
            new Vector2(0f, 18f), new Vector2(686f, 218f));

        var lumiSpr  = AssetDatabase.LoadAssetAtPath<Sprite>(CustomPortraitDir + "/lumi.png");
        var blizzSpr = AssetDatabase.LoadAssetAtPath<Sprite>(CustomPortraitDir + "/blizz.png");
        var nyxSpr   = AssetDatabase.LoadAssetAtPath<Sprite>(CustomPortraitDir + "/nyx.png");
        if (lumiSpr == null || blizzSpr == null || nyxSpr == null)
            throw new Exception("Custom portrait PNGs missing!");

        // 3 Equal Square Cards (192x192) with equal 26px spacing -> centered symmetrically at X = -218, 0, +218!
        var (lumiCardBtn, lumiBadge, lumiOutline) = MakeSquareFighterCard(
            stripTray, "LumiCard", "LUMI", lumiSpr,
            xPos: -218f, cardSize: 192f,
            borderCol: new Color(1.00f, 0.36f, 0.80f, 1f),
            isConfirmed: true, isLocked: false);

        var (blizzCardBtn, blizzBadge, blizzOutline) = MakeSquareFighterCard(
            stripTray, "BlizzCard", "BLIZZ", blizzSpr,
            xPos: 0f, cardSize: 192f,
            borderCol: new Color(0.24f, 0.30f, 0.60f, 1f),
            isConfirmed: false, isLocked: false);

        var (nyxCardBtn, _, _) = MakeSquareFighterCard(
            stripTray, "ComingSoonCard", "NYX", nyxSpr,
            xPos: 218f, cardSize: 192f,
            borderCol: new Color(0.24f, 0.24f, 0.48f, 1f),
            isConfirmed: false, isLocked: true);

        // Wire updated references onto existing CharacterSelectionController!
        var so = new SerializedObject(ctrl);
        so.FindProperty("fighterCountText").objectReferenceValue = countTmp;
        so.FindProperty("lumiCardButton").objectReferenceValue = lumiCardBtn;
        so.FindProperty("lumiSelectedBadge").objectReferenceValue = lumiBadge;
        so.FindProperty("lumiCardOutline").objectReferenceValue = lumiOutline;
        so.FindProperty("blizzCardButton").objectReferenceValue = blizzCardBtn;
        so.FindProperty("blizzSelectedBadge").objectReferenceValue = blizzBadge;
        so.FindProperty("blizzCardOutline").objectReferenceValue = blizzOutline;
        so.FindProperty("comingSoonCardButton").objectReferenceValue = nyxCardBtn;
        so.FindProperty("lumiActiveBorderColor").colorValue = new Color(1.00f, 0.36f, 0.80f, 1f);
        so.FindProperty("blizzActiveBorderColor").colorValue = new Color(0.20f, 0.86f, 1.00f, 1f);
        so.FindProperty("inactiveCardBorderColor").colorValue = new Color(0.24f, 0.30f, 0.60f, 1f);
        so.FindProperty("selectButtonSprite").objectReferenceValue = Spr("UI_ButtonBlue");
        so.FindProperty("selectedButtonSprite").objectReferenceValue = Spr("UI_ButtonSelected");
        so.ApplyModifiedPropertiesWithoutUndo();

        // Sync initial SELECTED button look & Lumi preview
        ctrl.ViewFighter(FighterId.Lumi);

        EditorSceneManager.MarkSceneDirty(cs);
        EditorSceneManager.SaveScene(cs);

        bool refsOk = CheckNoNullRefs(ctrl, sb, "CharacterSelectionController");
        bool oldRemoved = canvas.Find("RosterPanel") == null;
        bool nyxLocked = nyxCardBtn != null && !nyxCardBtn.interactable && Enum.GetNames(typeof(FighterId)).Length == 2;
        bool navClean = backBtn != null && GameObject.Find("HomeButton") == null && GameObject.Find("StartGameDirectButton") == null;
        sb.AppendLine($"CHARSEL_63A7_OK={refsOk && oldRemoved && nyxLocked && navClean} refs={refsOk} oldVerticalRemoved={oldRemoved} nyxLocked={nyxLocked} navClean={navClean}");

        // Capture ALL required Fighter Selection screenshots (Lumi 1080p, Lumi 720p, Bottom Strip Close-Up, Blizz 1080p!)
        EvaluateIdle("Lumi_Display", "Lumi_Armature|Lumi_Idle");
        CaptureShot(Camera.main, "63a7_02_fighter_selection_lumi_1920x1080.png", 1920, 1080);
        CaptureShot(Camera.main, "63a7_06_fighter_selection_1280x720.png",       1280, 720);

        // Close-up crop of the bottom horizontal 3-card strip (LUMI | BLIZZ | NYX) + SELECT button above it!
        CropFromFile("63a7_02_fighter_selection_lumi_1920x1080.png", "63a7_04_bottom_cards_closeup.png", 280, 710, 770, 360);

        // Switch preview to Blizz (distinct: Lumi keeps green confirmed checkmark, Blizz gets bright cyan preview border + SELECT button!)
        ctrl.ViewFighter(FighterId.Blizz);
        EvaluateIdle("Blizz_Display", "Blizz_Armature|Blizz_Idle");
        CaptureShot(Camera.main, "63a7_03_fighter_selection_blizz_1920x1080.png", 1920, 1080);

        // Reload clean saved CharacterSelection (Lumi default)
        EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);
        return refsOk && oldRemoved && nyxLocked && navClean;
    }

    private static (Button btn, GameObject checkBadge, Image outlineImg) MakeSquareFighterCard(
        Transform parent, string name, string label, Sprite portrait, float xPos, float cardSize, Color borderCol, bool isConfirmed, bool isLocked)
    {
        var card = MakePanel(parent, name, Spr(isLocked ? "UI_ButtonLocked" : "UI_PanelDarkBlue"),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(xPos, 2f), new Vector2(cardSize, cardSize));

        var btn = card.gameObject.AddComponent<Button>();
        btn.targetGraphic = card.GetComponent<Image>();
        SetupButtonColors(btn);
        btn.interactable = !isLocked;
        if (!isLocked) card.gameObject.AddComponent<UIButtonFeedback>();

        // Rounded-square inner mask so square custom portraits clip smoothly INSIDE the rounded border (ZERO corner poke-out!)
        var maskGo = new GameObject("PortraitClipMask"); maskGo.layer = 5; maskGo.transform.SetParent(card, false);
        var mRt = maskGo.AddComponent<RectTransform>();
        mRt.anchorMin = new Vector2(0.5f, 0.5f); mRt.anchorMax = new Vector2(0.5f, 0.5f); mRt.pivot = new Vector2(0.5f, 0.5f);
        mRt.anchoredPosition = new Vector2(0f, 0f);
        mRt.sizeDelta = new Vector2(cardSize - 16f, cardSize - 16f);
        var mImg = maskGo.AddComponent<Image>();
        mImg.sprite = Spr("UI_PillWhite"); mImg.type = Image.Type.Sliced; mImg.color = Color.white;
        var maskComp = maskGo.AddComponent<Mask>(); maskComp.showMaskGraphic = false;

        // Square custom portrait filling the rounded mask cleanly (preserving pastel background & aspect ratio!)
        MakeImage(maskGo.transform, "Portrait", portrait,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 0f), new Vector2(cardSize - 14f, cardSize - 14f),
            isLocked ? new Color(0.58f, 0.55f, 0.72f, 1f) : Color.white, false);

        if (!isLocked)
        {
            // Clean dark nameplate bar along bottom inside rounded mask (never blocks face!)
            var nameBar = MakeImage(maskGo.transform, "NameRibbon", Spr("UI_SolidBarFill"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 0f), new Vector2(cardSize - 12f, 44f), new Color(0.09f, 0.10f, 0.28f, 0.94f), false);
            MakeTmp(nameBar.transform, "NameLabel", label, 23, Color.white, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, matWhiteOut);
        }
        else
        {
            // Locked NYX card: sleek bottom band with crisp "NYX" + fully visible golden "COMING SOON" pill!
            var darkBand = MakeImage(maskGo.transform, "LockedFooter", Spr("UI_SolidBarFill"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 0f), new Vector2(cardSize - 12f, 64f), new Color(0.09f, 0.08f, 0.26f, 0.92f), false);
            MakeTmp(darkBand.transform, "NameLabel", label, 21, new Color(0.94f, 0.90f, 1f, 1f), TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -2f), new Vector2(0f, 26f), matWhiteOut);
            var soonPill = MakePanel(darkBand.transform, "SoonPill", Spr("UI_ButtonYellow"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 7f), new Vector2(cardSize - 38f, 28f));
            MakeTmp(soonPill, "SoonText", "COMING SOON", 12.5f, new Color(0.14f, 0.12f, 0.28f, 1f), TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), Vector2.zero, matDarkBold);
        }

        // Crisp highlighted rounded-square outer frame
        var outlineImg = MakeImage(card, "ActiveOutline", Spr("UI_CardFrame"),
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-4f, -4f), borderCol, true);
        outlineImg.raycastTarget = false;

        GameObject badge = null;
        if (!isLocked)
        {
            var bg = MakeImage(card, "SelectedBadge", Spr("UI_CircleGlossy"),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-12f, -12f), new Vector2(44f, 44f), new Color(0.24f, 0.90f, 0.36f, 1f), false);
            MakeImage(bg.transform, "CheckIcon", Icon("Icon_Check"),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 1f), new Vector2(22f, 22f), Color.white, false);
            badge = bg.gameObject;
            badge.SetActive(isConfirmed);
        }
        else
        {
            var lockBg = MakeImage(card, "NyxLockBadge", Spr("UI_CircleGlossy"),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-12f, -12f), new Vector2(42f, 42f), new Color(0.22f, 0.20f, 0.48f, 1f), false);
            MakeImage(lockBg.transform, "LockIcon", Icon("Icon_Lock"),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 1f), new Vector2(21f, 21f), Color.white, false);
        }

        return (btn, badge, outlineImg);
    }

    private static void RefineInfoPanelTypography(Transform infoPanel)
    {
        foreach (var tmp in infoPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp.name == "InfoDescription" || tmp.name == "AttackDesc" || tmp.name == "Label" || tmp.name == "InfoFighterRole")
                tmp.fontSharedMaterial = matBodyCrisp;
            else
                tmp.fontSharedMaterial = matWhiteOut;
            EditorUtility.SetDirty(tmp);
        }
    }

    private static void RefineSceneBodyText(Scene sc, string[] names)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (t.gameObject.scene != sc) continue;
            if (names.Contains(t.name))
            {
                t.fontSharedMaterial = matBodyCrisp;
                EditorUtility.SetDirty(t);
            }
        }
    }

    // ---- Shared Helpers ----
    private static Sprite Spr(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{n}.png");
    private static Sprite Icon(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{IconDir}/{n}.png");

    private static Transform MakePanel(Transform parent, string name, Sprite sprite, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Sliced; img.color = Color.white;
        return go.transform;
    }

    private static Image MakeImage(Transform parent, string name, Sprite sprite, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 size, Color col, bool sliced)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = sprite; img.type = sliced ? Image.Type.Sliced : Image.Type.Simple; img.preserveAspect = !sliced; img.color = col;
        return img;
    }

    private static TMP_Text MakeTmp(Transform parent, string name, string text, float size, Color col, TextAlignmentOptions align,
        Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 sizeDelta, Material mat)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = font; tmp.fontSharedMaterial = mat; tmp.text = text;
        tmp.fontSize = size; tmp.fontStyle = FontStyles.Bold; tmp.color = col;
        tmp.alignment = align; tmp.textWrappingMode = TextWrappingModes.NoWrap; tmp.raycastTarget = false;
        return tmp;
    }

    private static void SetupButtonColors(Button btn)
    {
        var c = btn.colors;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(1.07f, 1.07f, 1.07f, 1f);
        c.pressedColor = new Color(0.88f, 0.88f, 0.94f, 1f);
        c.disabledColor = Color.white;
        btn.colors = c;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform ch in go.transform) SetLayerRecursive(ch.gameObject, layer);
    }

    private static bool CheckNoNullRefs(MonoBehaviour mb, StringBuilder sb, string tag)
    {
        bool ok = true;
        var so = new SerializedObject(mb);
        var it = so.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter))
        {
            enter = false;
            if (it.propertyType == SerializedPropertyType.ObjectReference && it.name != "m_Script" && it.objectReferenceValue == null)
            {
                sb.AppendLine($"NULL_REF [{tag}]: {it.name}");
                ok = false;
            }
        }
        return ok;
    }

    private static void EvaluateIdle(string holderName, string stateName)
    {
        var holder = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.scene.IsValid() && g.name == holderName);
        if (holder == null) return;
        var anim = holder.GetComponentInChildren<Animator>(true);
        if (anim == null || anim.runtimeAnimatorController == null) return;
        anim.fireEvents = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.Rebind();
        if (anim.layerCount > 1) anim.SetLayerWeight(1, 0f);
        if (anim.HasState(0, Animator.StringToHash(stateName))) anim.Play(stateName, 0, 0.25f);
        anim.Update(0.05f);
    }

    private static void CaptureShot(Camera cam, string fileName, int w, int h)
    {
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, fileName), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
    }

    private static void CropFromFile(string srcName, string dstName, int x, int yFromTop, int cropW, int cropH)
    {
        var bytes = File.ReadAllBytes(Path.Combine(ShotDir, srcName));
        var src = new Texture2D(2, 2, TextureFormat.RGB24, false);
        src.LoadImage(bytes);
        int yFromBot = Mathf.Clamp(src.height - yFromTop - cropH, 0, src.height - 1);
        cropW = Mathf.Min(cropW, src.width - x);
        cropH = Mathf.Min(cropH, src.height - yFromBot);
        var dst = new Texture2D(cropW, cropH, TextureFormat.RGB24, false);
        dst.SetPixels(src.GetPixels(x, yFromBot, cropW, cropH)); dst.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, dstName), dst.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(src); UnityEngine.Object.DestroyImmediate(dst);
    }
}

return Step63A7Redesign.Run();
