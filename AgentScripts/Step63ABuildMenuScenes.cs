using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PrettyBattle.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Step63ABuildMenuScenes
{
    private const string ShotDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string SpriteDir = "Assets/UI/CrystalGardenUI/Sprites";
    private const string IconDir = "Assets/UI/CrystalGardenUI/Icons";
    private const string PortraitDir = "Assets/UI/CrystalGardenUI/Portraits";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private static TMP_FontAsset font;

    public static string BuildAll()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) throw new Exception("LiberationSans SDF font not found!");

        // 1. Build & Save MainMenu.unity
        BuildMainMenuScene();

        // 2. Build & Save CharacterSelection.unity
        BuildCharacterSelectionScene();

        // 3. Wire FighterSelectionBootstrap into Arena_CrystalGarden.unity (NON-INVASIVE)
        WireCrystalGardenBootstrap();

        // 4. Configure EditorBuildSettings
        ConfigureBuildSettings();

        AssetDatabase.SaveAssets();
        return "STEP63A_BUILD_ALL_OK scenes=[MainMenu, CharacterSelection, Arena_CrystalGarden]";
    }

    // =========================================================================
    // SHARED 3D STAGE & URP CAMERA STACK (Base 3D + Overlay Crisp UI)
    // =========================================================================
    private struct StageRefs
    {
        public Camera baseCam;
        public Camera uiCam;
        public Canvas canvas;
        public CharacterPreviewStage previewStage;
    }

    private static StageRefs CreateMenuBaseScene(string canvasName, Vector3 camPos, Vector3 camLook, Vector3 pedestalPos)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Atmosphere: reuse approved CrystalGarden daytime skybox & lighting mood!
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/CrystalGarden/Atmosphere/M_CG_StylizedDaytimeSky.mat");
        if (skyMat != null) RenderSettings.skybox = skyMat;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor     = new Color(0.32f, 0.48f, 0.68f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.44f, 0.46f, 1f);
        RenderSettings.ambientGroundColor  = new Color(0.32f, 0.28f, 0.26f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.89f, 0.98f, 1f);
        RenderSettings.fogStartDistance = 26f;
        RenderSettings.fogEndDistance = 90f;

        // Warm front-3/4 key directional light for cheerful hero look
        var sunGo = new GameObject("Directional Light");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sunGo.transform.rotation = Quaternion.Euler(34f, 152f, 0f);
        sun.color = new Color(1.00f, 0.96f, 0.91f, 1f);
        sun.intensity = 1.45f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.62f;
        RenderSettings.sun = sun;

        // Subtle cool-cyan rim light for crisp character silhouette separation
        var rimGo = new GameObject("HeroRimLight");
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Directional;
        rimGo.transform.rotation = Quaternion.Euler(22f, -35f, 0f);
        rim.color = new Color(0.65f, 0.90f, 1.00f, 1f);
        rim.intensity = 0.45f;
        rim.shadows = LightShadows.None;

        // Global Volume (dedicated approved CrystalGarden daytime profile)
        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Art/Environment/CrystalGarden/Atmosphere/VP_CrystalGarden_Daytime.asset");

        // Main Camera (renders 3D stage + ScreenSpaceCamera UI cleanly in 1 unified pass!)
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var baseCam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        baseCam.clearFlags = CameraClearFlags.Skybox;
        baseCam.cullingMask = ~0;
        baseCam.fieldOfView = 38f;
        baseCam.nearClipPlane = 0.2f;
        baseCam.farClipPlane = 250f;
        baseCam.allowHDR = true;
        camGo.transform.position = camPos;
        camGo.transform.LookAt(camLook, Vector3.up);
        var baseUacd = camGo.AddComponent<UniversalAdditionalCameraData>();
        baseUacd.renderType = CameraRenderType.Base;
        baseUacd.renderPostProcessing = true;

        // EventSystem with New Input System UI Module
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();

        // ---- 3D Fantasy Lobby Backdrop Stage ----
        var stageRoot = new GameObject("Lobby3DStage").transform;

        // Circular sandstone plaza floor
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/CrystalGarden/Materials/M_CG_Sandstone_Floor.mat");
        var trimMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/CrystalGarden/Materials/M_CG_Sandstone_Trim.mat");
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "PlazaFloor";
        UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.SetParent(stageRoot, false);
        floor.transform.position = new Vector3(0f, -0.50f, 3f);
        floor.transform.localScale = new Vector3(28f, 0.50f, 28f);
        if (floorMat != null) floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        // Glowing Holographic Hero Pedestal at pedestalPos
        var pedRoot = new GameObject("HeroPedestal").transform;
        pedRoot.SetParent(stageRoot, false);
        pedRoot.position = pedestalPos;

        var pedBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedBase.name = "PedestalBase";
        UnityEngine.Object.DestroyImmediate(pedBase.GetComponent<Collider>());
        pedBase.transform.SetParent(pedRoot, false);
        pedBase.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        pedBase.transform.localScale = new Vector3(2.85f, 0.06f, 2.85f);
        if (trimMat != null) pedBase.GetComponent<Renderer>().sharedMaterial = trimMat;

        var pedGlow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedGlow.name = "PedestalGlowRing";
        UnityEngine.Object.DestroyImmediate(pedGlow.GetComponent<Collider>());
        pedGlow.transform.SetParent(pedRoot, false);
        pedGlow.transform.localPosition = new Vector3(0f, 0.130f, 0f);
        pedGlow.transform.localScale = new Vector3(2.74f, 0.015f, 2.74f); // top = 0.145
        var glowMat = LoadOrCreateLobbyMat("M_Lobby_PedestalGlow.mat", new Color(0.28f, 0.94f, 1.00f, 1f), new Color(0.32f, 1.25f, 1.48f, 1f), 0.70f);
        pedGlow.GetComponent<Renderer>().sharedMaterial = glowMat;

        var pedTop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedTop.name = "PedestalTop";
        UnityEngine.Object.DestroyImmediate(pedTop.GetComponent<Collider>());
        pedTop.transform.SetParent(pedRoot, false);
        pedTop.transform.localPosition = new Vector3(0f, 0.144f, 0f);
        pedTop.transform.localScale = new Vector3(2.34f, 0.014f, 2.34f); // top = 0.158 (strictly 13mm above glow ring -> ZERO Z-fighting!)
        var pedTopMat = LoadOrCreateLobbyMat("M_Lobby_PedestalTop.mat", new Color(0.24f, 0.32f, 0.58f, 1f), new Color(0.08f, 0.18f, 0.40f, 1f), 0.45f);
        pedTop.GetComponent<Renderer>().sharedMaterial = pedTopMat;

        // Lightweight CrystalGarden sandstone archway & foliage backdrop (existing prefabs, colliders disabled)
        PlaceDecor(stageRoot, "ViaductBridge",    new Vector3( 0.0f, -0.10f,  9.2f), new Vector3(0f,   0f, 0f), new Vector3(2.6f, 2.3f, 2.0f));
        PlaceDecor(stageRoot, "AncientPillar",    new Vector3(-4.2f,  0.00f,  7.4f), new Vector3(0f,  25f, 0f), new Vector3(1.15f, 1.15f, 1.15f));
        PlaceDecor(stageRoot, "AncientPillar",    new Vector3( 4.2f,  0.00f,  7.4f), new Vector3(0f, -25f, 0f), new Vector3(1.15f, 1.15f, 1.15f));
        PlaceDecor(stageRoot, "BannerBlueCat",    new Vector3(-2.35f, 2.25f,  8.65f), new Vector3(0f, 180f, 0f), new Vector3(0.55f, 0.55f, 0.55f));
        PlaceDecor(stageRoot, "BannerRedCat",     new Vector3( 2.35f, 2.25f,  8.65f), new Vector3(0f, 180f, 0f), new Vector3(0.55f, 0.55f, 0.55f));
        PlaceDecor(stageRoot, "StoneParapet",     new Vector3(-5.6f,  0.00f,  4.8f), new Vector3(0f,  22f, 0f), new Vector3(1.5f, 1.1f, 1.1f));
        PlaceDecor(stageRoot, "StoneParapet",     new Vector3( 5.6f,  0.00f,  4.8f), new Vector3(0f, -22f, 0f), new Vector3(1.5f, 1.1f, 1.1f));
        PlaceDecor(stageRoot, "BroadleafTree",    new Vector3(-7.6f, -0.15f,  8.5f), new Vector3(0f,  40f, 0f), new Vector3(2.3f, 2.3f, 2.3f));
        PlaceDecor(stageRoot, "BroadleafTree",    new Vector3( 7.6f, -0.15f,  8.5f), new Vector3(0f, -40f, 0f), new Vector3(2.3f, 2.3f, 2.3f));
        PlaceDecor(stageRoot, "PineTree",         new Vector3(-6.2f, -0.15f, 12.2f), new Vector3(0f,  15f, 0f), new Vector3(2.5f, 2.5f, 2.5f));
        PlaceDecor(stageRoot, "PineTree",         new Vector3( 6.2f, -0.15f, 12.2f), new Vector3(0f, -15f, 0f), new Vector3(2.5f, 2.5f, 2.5f));
        PlaceDecor(stageRoot, "FloweringBush",    new Vector3(-4.0f,  0.00f,  4.2f), new Vector3(0f,  30f, 0f), new Vector3(1.25f, 1.25f, 1.25f));
        PlaceDecor(stageRoot, "FloweringBush",    new Vector3( 4.0f,  0.00f,  4.2f), new Vector3(0f, -30f, 0f), new Vector3(1.25f, 1.25f, 1.25f));
        PlaceDecor(stageRoot, "CrystalPedestalSmall", new Vector3(-5.0f, 0.00f, 2.4f), new Vector3(0f,  25f, 0f), new Vector3(1.05f, 1.05f, 1.05f));
        PlaceDecor(stageRoot, "CrystalPedestalSmall", new Vector3( 5.0f, 0.00f, 2.4f), new Vector3(0f, -25f, 0f), new Vector3(1.05f, 1.05f, 1.05f));

        // ---- Real 3D Fighter Display Turntable (Lumi + Blizz, display-only, zero gameplay scripts!) ----
        var turntable = new GameObject("FighterTurntable").transform;
        turntable.SetParent(pedRoot, false);
        turntable.localPosition = new Vector3(0f, 0.15f, 0f);
        // Camera is at -Z looking +Z, and models face +Z -> yaw 180 faces straight toward camera!
        turntable.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var lumiDisplay = InstantiateDisplayFighter(
            "Lumi_Display", turntable,
            "Assets/Art/Characters/Lumi/Lumi_Armed_AllAnimations.fbx",
            "Assets/Art/Characters/Lumi/Lumi_Armed_Animator.controller",
            2.05f);

        var blizzDisplay = InstantiateDisplayFighter(
            "Blizz_Display", turntable,
            "Assets/Art/Characters/Blizz/Blizz_Combat_AllAnimations.fbx",
            "Assets/Art/Characters/Blizz/Blizz_Animator.controller",
            1.15f);
        blizzDisplay.SetActive(false);

        var previewStage = pedRoot.gameObject.AddComponent<CharacterPreviewStage>();
        var soPrev = new SerializedObject(previewStage);
        soPrev.FindProperty("turntableRoot").objectReferenceValue = turntable;
        soPrev.FindProperty("lumiModelRoot").objectReferenceValue = lumiDisplay;
        soPrev.FindProperty("blizzModelRoot").objectReferenceValue = blizzDisplay;
        soPrev.FindProperty("pedestalGlowRenderer").objectReferenceValue = pedGlow.GetComponent<Renderer>();
        soPrev.FindProperty("allowDragRotate").boolValue = true;
        soPrev.FindProperty("defaultYaw").floatValue = 180f;
        soPrev.ApplyModifiedPropertiesWithoutUndo();

        // ---- UI Canvas (ScreenSpaceCamera bound directly to Main Camera at planeDistance=1.2m -> crisp 1920x1080 + 3D!) ----
        var canvasGo = new GameObject(canvasName);
        canvasGo.layer = 5;
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = baseCam;
        canvas.planeDistance = 1.2f;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        DynamicGI.UpdateEnvironment();

        return new StageRefs { baseCam = baseCam, uiCam = baseCam, canvas = canvas, previewStage = previewStage };
    }

    private static GameObject InstantiateDisplayFighter(string name, Transform parent, string fbxPath, string animPath, float scale)
    {
        var holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null) throw new Exception($"Missing character FBX: {fbxPath}");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        inst.transform.SetParent(holder.transform, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one * scale;
        var anim = inst.GetComponent<Animator>();
        if (anim == null) anim = inst.AddComponent<Animator>();
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(animPath);
        if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;

        // Ground feet cleanly at local Y = 0
        Bounds b = new Bounds(holder.transform.position, Vector3.zero);
        bool init = false;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }
        if (init)
        {
            float footOffset = holder.transform.position.y - b.min.y;
            inst.transform.localPosition = new Vector3(0f, footOffset, 0f);
        }
        return holder;
    }

    private static void PlaceDecor(Transform parent, string prefabName, Vector3 pos, Vector3 euler, Vector3 scale)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Environment/CrystalGarden/{prefabName}.prefab");
        if (prefab == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = "Decor_" + prefabName;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.eulerAngles = euler;
        go.transform.localScale = scale;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
    }

    private static Material LoadOrCreateLobbyMat(string fileName, Color baseCol, Color emCol, float smooth)
    {
        string path = "Assets/UI/CrystalGardenUI/" + fileName;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", baseCol);
        mat.SetFloat("_Smoothness", smooth);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emCol);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =========================================================================
    // SCENE 1: MAIN MENU / LOBBY (Matching Image 2 Reference)
    // =========================================================================
    private static void BuildMainMenuScene()
    {
        var st = CreateMenuBaseScene("MainMenuCanvas", new Vector3(0f, 1.95f, -5.6f), new Vector3(0f, 1.32f, 0f), new Vector3(0f, 0f, 0f));
        var root = st.canvas.transform;

        // 1. TOP-LEFT: Player Profile Card ("eyll", "Lv. 1", XP bar 30/100)
        var prof = MakePanel(root, "ProfileCard", Spr("UI_PanelDarkBlue"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -36f), new Vector2(470f, 118f));
        var avatarBg = MakeImage(prof, "AvatarBg", Spr("UI_ButtonCyanGlow"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(88f, 88f), Color.white, true);
        MakeImage(avatarBg.transform, "AvatarIcon", Icon("Icon_Mascot"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f), new Color(0.14f, 0.22f, 0.48f, 1f), false);
        var playerNameTmp = MakeText(prof, "PlayerName", "eyll", 34, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(122f, -14f), new Vector2(220f, 44f), true);
        var lvlPill = MakePanel(prof, "LevelPill", Spr("UI_ButtonPurple"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(120f, 18f), new Vector2(96f, 40f));
        var playerLvlTmp = MakeText(lvlPill, "LevelText", "Lv. 1", 22, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);

        var xpBg = MakeImage(prof, "XpBarBg", Spr("UI_PillWhite"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(226f, 22f), new Vector2(220f, 32f), new Color(0.12f, 0.14f, 0.30f, 0.95f), true);
        var xpFill = MakeImage(xpBg.transform, "XpFill", Spr("UI_PillWhite"), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.68f, 0.44f, 1.00f, 1f), false);
        xpFill.type = Image.Type.Filled; xpFill.fillMethod = Image.FillMethod.Horizontal; xpFill.fillAmount = 0.30f;
        var playerXpTmp = MakeText(xpBg.transform, "XpText", "30 / 100", 20, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);

        // 2. TOP-CENTER: PrettyBattle Title Logo + Fighter Nameplate
        var logoBg = MakePanel(root, "PrettyBattleLogo", Spr("UI_ButtonPurple"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(450f, 92f));
        MakeText(logoBg, "LogoText", "PrettyBattle", 52, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, true);
        MakeImage(logoBg, "LogoStar", Icon("Icon_Star"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-18f, -14f), new Vector2(44f, 44f), new Color(1.00f, 0.88f, 0.24f, 1f), false);

        var namePlate = MakePanel(root, "FighterNameplate", Spr("UI_PillWhite"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(260f, 64f));
        namePlate.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.94f);
        var fighterNameTmp = MakeText(namePlate, "FighterName", "LUMI", 38, FontStyles.Bold, new Color(0.11f, 0.14f, 0.28f, 1f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);

        var rolePill = MakePanel(root, "FighterRolePill", Spr("UI_ButtonPink"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(246f, 42f));
        MakeImage(rolePill, "RoleIcon", Icon("Icon_Target"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(26f, 26f), Color.white, false);
        var fighterRoleTmp = MakeText(rolePill, "FighterRole", "Keskin Nişancı", 21, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(12f, 0f), Vector2.zero, true);

        // 3. TOP-RIGHT: Circular Settings Button + Subtle Quit Button
        var settingsBtn = MakeCircleButton(root, "SettingsButton", Icon("Icon_Gear"), new Color(0.24f, 0.30f, 0.62f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -38f), 92f);
        var quitShortcutBtn = MakeCircleButton(root, "QuitShortcutButton", Icon("Icon_Quit"), new Color(0.76f, 0.22f, 0.34f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-152f, -46f), 74f);

        // 4. LEFT-MIDDLE: Fighters ("SAVAŞÇILAR") Button
        var fightersBtn = MakeStyledButton(root, "FightersButton", Spr("UI_ButtonBlue"), "SAVAŞÇILAR", 32, Color.white, true,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 36f), new Vector2(310f, 114f), new Vector2(0f, -14f));
        var cardsBadge = MakeImage(fightersBtn.transform, "CardsBadge", Spr("UI_ButtonPurple"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(78f, 78f), Color.white, true);
        MakeImage(cardsBadge.transform, "CardsIcon", Icon("Icon_Cards"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f), Color.white, false);

        // 5. BOTTOM-LEFT / CENTER: Game Mode Selector ("OYUN MODU" -> Knockout + Gem Collection Yakında)
        var modeBar = MakePanel(root, "GameModeBar", Spr("UI_PanelDarkBlue"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(64f, 40f), new Vector2(1150f, 142f));
        MakeText(modeBar, "ModeHeader", "OYUN MODU", 30, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(230f, 60f), true);

        // Knockout (Selected)
        var knockoutBtn = MakeStyledButton(modeBar, "KnockoutModeButton", Spr("UI_ButtonCyanGlow"), "Knockout", 34, new Color(0.10f, 0.16f, 0.36f, 1f), false,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(280f, 0f), new Vector2(410f, 104f), new Vector2(26f, 0f));
        MakeImage(knockoutBtn.transform, "KnockoutIcon", Icon("Icon_Target"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(56f, 56f), new Color(0.11f, 0.24f, 0.56f, 1f), false);
        var koCheck = MakeCheckBadge(knockoutBtn.transform, "KnockoutCheckBadge", new Vector2(1f, 1f), new Vector2(-8f, -6f), 42f);

        // Gem Collection (Coming Soon - Disabled)
        var gemBtn = MakeStyledButton(modeBar, "GemCollectionButton", Spr("UI_ButtonLocked"), "", 24, Color.white, false,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(716f, 0f), new Vector2(404f, 104f), Vector2.zero);
        gemBtn.interactable = false;
        MakeImage(gemBtn.transform, "GemIcon", Icon("Icon_Gem"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(54f, 54f), new Color(0.76f, 0.80f, 0.90f, 0.72f), false);
        MakeText(gemBtn.transform, "GemTitle", "Gem Collection", 28, FontStyles.Bold, new Color(0.84f, 0.87f, 0.95f, 0.85f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -14f), new Vector2(290f, 40f), true);
        MakeImage(gemBtn.transform, "GemLock", Icon("Icon_Lock"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(98f, 18f), new Vector2(26f, 26f), new Color(0.88f, 0.88f, 0.96f, 0.82f), false);
        MakeText(gemBtn.transform, "GemSoon", "Yakında", 23, FontStyles.Bold, new Color(0.95f, 0.85f, 0.42f, 0.95f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(132f, 14f), new Vector2(200f, 34f), true);

        // 6. BOTTOM-RIGHT: Prominent Yellow "SAVAŞA BAŞLA" Button
        var startBtn = MakeStyledButton(root, "StartBattleButton", Spr("UI_ButtonYellow"), "SAVAŞA BAŞLA", 40, new Color(0.12f, 0.14f, 0.28f, 1f), false,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-54f, 38f), new Vector2(590f, 146f), new Vector2(36f, 0f));
        MakeImage(startBtn.transform, "SwordsIcon", Icon("Icon_Swords"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(68f, 68f), new Color(0.45f, 0.22f, 0.04f, 1f), false);

        // 7. SETTINGS MODAL OVERLAY (hidden by default)
        var settingsOverlay = new GameObject("SettingsOverlay");
        settingsOverlay.layer = 5;
        settingsOverlay.transform.SetParent(root, false);
        var ovRt = settingsOverlay.AddComponent<RectTransform>();
        ovRt.anchorMin = Vector2.zero; ovRt.anchorMax = Vector2.one; ovRt.offsetMin = Vector2.zero; ovRt.offsetMax = Vector2.zero;
        var ovBg = settingsOverlay.AddComponent<Image>();
        ovBg.color = new Color(0.05f, 0.08f, 0.18f, 0.72f);

        var modal = MakePanel(settingsOverlay.transform, "SettingsPanel", Spr("UI_PanelDarkBlue"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 520f));
        MakeText(modal, "SettingsTitle", "AYARLAR", 42, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(400f, 56f), true);

        // Volume row
        MakeText(modal, "VolLabel", "Ana Ses Seviyesi", 28, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -124f), new Vector2(300f, 40f), true);
        var volPctTmp = MakeText(modal, "VolPercent", "85%", 28, FontStyles.Bold, new Color(0.45f, 0.94f, 1f, 1f), TextAlignmentOptions.MidlineRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -124f), new Vector2(120f, 40f), true);
        var volSlider = MakeSlider(modal, "VolumeSlider", new Vector2(0.5f, 1f), new Vector2(0f, -186f), new Vector2(608f, 42f));

        // Fullscreen toggle row
        MakeText(modal, "FsLabel", "Tam Ekran Modu", 28, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -264f), new Vector2(320f, 46f), true);
        var fsToggle = MakeToggle(modal, "FullscreenToggle", new Vector2(1f, 1f), new Vector2(-100f, -264f));

        // Modal Bottom Buttons: Quit + Close
        var modalQuitBtn = MakeStyledButton(modal, "SettingsQuitButton", Spr("UI_ButtonPink"), "OYUNDAN ÇIK", 26, Color.white, true,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(56f, 44f), new Vector2(276f, 84f), Vector2.zero);
        var modalCloseBtn = MakeStyledButton(modal, "CloseSettingsButton", Spr("UI_ButtonBlue"), "KAPAT", 28, Color.white, true,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-56f, 44f), new Vector2(276f, 84f), Vector2.zero);

        settingsOverlay.SetActive(false);

        // Wire MainLobbyController
        var ctrl = st.canvas.gameObject.AddComponent<MainLobbyController>();
        var so = new SerializedObject(ctrl);
        so.FindProperty("previewStage").objectReferenceValue = st.previewStage;
        so.FindProperty("playerNameText").objectReferenceValue = playerNameTmp;
        so.FindProperty("playerLevelText").objectReferenceValue = playerLvlTmp;
        so.FindProperty("playerXpText").objectReferenceValue = playerXpTmp;
        so.FindProperty("xpFillImage").objectReferenceValue = xpFill;
        so.FindProperty("fighterNameText").objectReferenceValue = fighterNameTmp;
        so.FindProperty("fighterRoleText").objectReferenceValue = fighterRoleTmp;
        so.FindProperty("fightersButton").objectReferenceValue = fightersBtn;
        so.FindProperty("startBattleButton").objectReferenceValue = startBtn;
        so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
        so.FindProperty("quitShortcutButton").objectReferenceValue = quitShortcutBtn;
        so.FindProperty("knockoutModeButton").objectReferenceValue = knockoutBtn;
        so.FindProperty("gemCollectionModeButton").objectReferenceValue = gemBtn;
        so.FindProperty("knockoutCheckmark").objectReferenceValue = koCheck;
        so.FindProperty("settingsOverlay").objectReferenceValue = settingsOverlay;
        so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
        so.FindProperty("volumePercentText").objectReferenceValue = volPctTmp;
        so.FindProperty("fullscreenToggle").objectReferenceValue = fsToggle;
        so.FindProperty("closeSettingsButton").objectReferenceValue = modalCloseBtn;
        so.FindProperty("settingsQuitButton").objectReferenceValue = modalQuitBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/MainMenu.unity");

        // Capture 1920x1080 Main Lobby + Settings Modal screenshots!
        CaptureCameraStack(st.baseCam, "63a_01_main_lobby_1920x1080.png", 1920, 1080);
        settingsOverlay.SetActive(true);
        Canvas.ForceUpdateCanvases();
        CaptureCameraStack(st.baseCam, "63a_01b_main_lobby_settings.png", 1920, 1080);
        settingsOverlay.SetActive(false);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/MainMenu.unity");
    }

    // =========================================================================
    // SCENE 2: CHARACTER SELECTION (Matching Image 1 Reference)
    // =========================================================================
    private static void BuildCharacterSelectionScene()
    {
        var st = CreateMenuBaseScene("CharacterSelectionCanvas", new Vector3(0.05f, 1.85f, -5.15f), new Vector3(0.05f, 1.25f, 0f), new Vector3(0.05f, 0f, 0f));
        var root = st.canvas.transform;

        // 1. TOP-LEFT: Back Arrow + "SAVAŞÇILAR" Header + "2 / 3 Savaşçı"
        var backBtn = MakeCircleButton(root, "BackButton", Icon("Icon_BackArrow"), new Color(0.22f, 0.28f, 0.62f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -26f), 84f);
        var hdr = MakePanel(root, "HeaderBar", Spr("UI_PanelDarkBlue"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(138f, -24f), new Vector2(460f, 92f));
        MakeImage(hdr, "HeaderMascot", Icon("Icon_Mascot"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(56f, 56f), new Color(0.60f, 0.94f, 1.00f, 1f), false);
        MakeText(hdr, "HeaderTitle", "SAVAŞÇILAR", 38, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -8f), new Vector2(340f, 48f), true);
        var countTmp = MakeText(hdr, "FighterCount", "2 / 3 Savaşçı", 22, FontStyles.Bold, new Color(0.76f, 0.88f, 1.00f, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(94f, 8f), new Vector2(280f, 30f), true);

        // 2. TOP-RIGHT: Level/XP Pill + Home Button
        var homeBtn = MakeCircleButton(root, "HomeButton", Icon("Icon_Home"), new Color(0.22f, 0.28f, 0.62f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -26f), 84f);
        var xpPill = MakePanel(root, "TopXpPill", Spr("UI_PanelDarkBlue"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-138f, -30f), new Vector2(360f, 76f));
        MakeImage(xpPill, "StarIcon", Icon("Icon_Star"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(46f, 46f), new Color(1.00f, 0.86f, 0.22f, 1f), false);
        var lvlTmp = MakeText(xpPill, "TopLevel", "Lv. 1", 26, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(90f, 40f), true);
        var xpTmp = MakeText(xpPill, "TopXp", "30 / 100 XP", 23, FontStyles.Bold, new Color(1.00f, 0.88f, 0.34f, 1f), TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(180f, 40f), true);

        // 3. LEFT ROSTER PANEL: Lumi Card, Blizz Card, Coming Soon Card
        var roster = MakePanel(root, "RosterPanel", Spr("UI_PanelSoftCard"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, -24f), new Vector2(476f, 690f));

        var (lumiCardBtn, lumiBadge, lumiOutline) = MakeFighterCard(roster, "LumiCard", "LUMI", Portrait("Portrait_Lumi"),
            new Vector2(24f, -28f), new Vector2(204f, 274f), new Color(0.24f, 0.92f, 0.96f, 1f), true);

        var (blizzCardBtn, blizzBadge, blizzOutline) = MakeFighterCard(roster, "BlizzCard", "BLIZZ", Portrait("Portrait_Blizz"),
            new Vector2(246f, -28f), new Vector2(204f, 274f), new Color(0.22f, 0.30f, 0.52f, 1f), false);

        // Locked Coming Soon Card
        var lockedCard = MakePanel(roster, "ComingSoonCard", Spr("UI_ButtonLocked"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -330f), new Vector2(204f, 294f));
        var lockedBtn = lockedCard.gameObject.AddComponent<Button>();
        lockedBtn.interactable = false;
        MakeImage(lockedCard, "LockedPortrait", Portrait("Portrait_Locked"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(174f, 174f), Color.white, false);
        MakeImage(lockedCard, "LockIcon", Icon("Icon_Lock"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(54f, 54f), Color.white, false);
        MakeText(lockedCard, "UnknownLabel", "???", 30, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(180f, 38f), true);
        var soonPill = MakePanel(lockedCard, "SoonPill", Spr("UI_ButtonYellow"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(168f, 44f));
        MakeText(soonPill, "SoonText", "YAKINDA!", 22, FontStyles.Bold, new Color(0.14f, 0.14f, 0.26f, 1f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);

        // 4. CENTER STAGE ARROWS & CONFIRMATION BUTTONS
        var prevBtn = MakeCircleButton(root, "PrevFighterButton", Icon("Icon_BackArrow"), new Color(0.20f, 0.26f, 0.58f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-310f, -10f), 74f);
        var nextBtn = MakeCircleButton(root, "NextFighterButton", Icon("Icon_BackArrow"), new Color(0.20f, 0.26f, 0.58f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(215f, -10f), 74f);
        nextBtn.transform.GetChild(0).localScale = new Vector3(-1f, 1f, 1f); // mirror arrow to point right!

        var selectBtn = MakeStyledButton(root, "SelectConfirmButton", Spr("UI_ButtonBlue"), "SEÇİLDİ", 34, Color.white, true,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 38f), new Vector2(310f, 106f), new Vector2(22f, 0f));
        var selectLbl = selectBtn.GetComponentInChildren<TMP_Text>();
        var selectCheck = MakeImage(selectBtn.transform, "SelectCheckIcon", Icon("Icon_Check"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(44f, 44f), Color.white, false).gameObject;

        var startDirectBtn = MakeStyledButton(root, "StartGameDirectButton", Spr("UI_ButtonYellow"), "SAVAŞA BAŞLA", 26, new Color(0.12f, 0.14f, 0.28f, 1f), false,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(194f, 38f), new Vector2(336f, 106f), new Vector2(28f, 0f));
        MakeImage(startDirectBtn.transform, "SwordsSmall", Icon("Icon_Swords"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(42f, 42f), new Color(0.45f, 0.22f, 0.04f, 1f), false);

        // 5. RIGHT INFO PANEL (Verified Code Stats Only!)
        var info = MakePanel(root, "FighterInfoPanel", Spr("UI_PanelDarkBlue"), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, -24f), new Vector2(586f, 756f));

        // Header banner
        var hdrAccent = MakeImage(info, "HeaderAccent", Spr("UI_PillWhite"), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-28f, 94f), new Color(0.14f, 0.72f, 0.80f, 1f), true);
        MakeImage(hdrAccent.transform, "RoleBadge", Icon("Icon_Target"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(56f, 56f), Color.white, false);
        var fNameTmp = MakeText(hdrAccent.transform, "InfoFighterName", "LUMI", 44, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(92f, -6f), new Vector2(-110f, 52f), true);
        var fRoleTmp = MakeText(hdrAccent.transform, "InfoFighterRole", "Keskin Nişancı", 24, FontStyles.Bold, new Color(0.95f, 0.98f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(94f, 8f), new Vector2(-110f, 32f), true);

        // Description
        var fDescTmp = MakeText(info, "InfoDescription", "Uzaktan isabetli atışlar yapan, hızlı ve etkili bir enerji savaşçısı.", 22, FontStyles.Normal, new Color(0.90f, 0.94f, 1f, 1f), TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(-56f, 68f), false);
        fDescTmp.textWrappingMode = TextWrappingModes.Normal;

        // Verified Stat Rows
        var statHealthVal = MakeStatRow(info, "StatHealth", Icon("Icon_Heart"),  new Color(0.22f, 0.82f, 0.36f, 1f), "Sağlık",            "100",    -204f);
        var statDamageVal = MakeStatRow(info, "StatDamage", Icon("Icon_Burst"),  new Color(0.96f, 0.28f, 0.34f, 1f), "Hasar",             "25",     -268f);
        var statAmmoVal   = MakeStatRow(info, "StatAmmo",   Icon("Icon_Ammo"),   new Color(0.24f, 0.62f, 0.98f, 1f), "Mermi Kapasitesi",  "6",      -332f);
        var statReloadVal = MakeStatRow(info, "StatReload", Icon("Icon_Reload"), new Color(0.68f, 0.38f, 0.98f, 1f), "Doldurma Süresi",   "1.5 sn", -396f);

        // Range bar row
        var rangeRow = MakePanel(info, "StatRange", Spr("UI_PillWhite"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -460f), new Vector2(532f, 54f));
        rangeRow.GetComponent<Image>().color = new Color(0.10f, 0.13f, 0.30f, 0.72f);
        var rBadge = MakeImage(rangeRow, "IconBg", Spr("UI_CircleWhite"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(40f, 40f), new Color(0.98f, 0.70f, 0.14f, 1f), false);
        MakeImage(rBadge.transform, "Icon", Icon("Icon_Target"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f), Color.white, false);
        MakeText(rangeRow, "Label", "Menzil", 23, FontStyles.Bold, new Color(0.88f, 0.92f, 1f, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(140f, 40f), false);
        var rangeSegs = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            rangeSegs[i] = MakeImage(rangeRow, $"Seg_{i}", Spr("UI_PillWhite"), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-116f - (4 - i) * 44f, 0f), new Vector2(38f, 20f), new Color(1.00f, 0.80f, 0.16f, 1f), true);
        }
        var statRangeLbl = MakeText(rangeRow, "RangeLabel", "Uzun", 22, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(92f, 40f), false);

        // Attack Card at bottom of Info Panel
        MakeText(info, "AttackHeader", "SALDIRI", 26, FontStyles.Bold, new Color(0.70f, 0.92f, 1f, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -532f), new Vector2(200f, 36f), true);
        var atkCard = MakePanel(info, "AttackCard", Spr("UI_PanelSoftCard"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(532f, 152f));
        var atkIconBg = MakeImage(atkCard, "AtkIconBg", Spr("UI_ButtonPurple"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(100f, 100f), Color.white, true);
        MakeImage(atkIconBg.transform, "AtkIcon", Icon("Icon_Burst"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f), new Color(0.56f, 0.96f, 1f, 1f), false);
        var atkNameTmp = MakeText(atkCard, "AttackName", "Enerji Mermisi", 26, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(136f, -16f), new Vector2(-156f, 38f), true);
        var atkDescTmp = MakeText(atkCard, "AttackDesc", "Düz ilerleyen, isabet ettiği rakibe 25 hasar veren hızlı enerji atışı.", 20, FontStyles.Normal, new Color(0.88f, 0.93f, 1f, 1f), TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(136f, -58f), new Vector2(-156f, 82f), false);
        atkDescTmp.textWrappingMode = TextWrappingModes.Normal;

        // Wire CharacterSelectionController
        var ctrl = st.canvas.gameObject.AddComponent<CharacterSelectionController>();
        var so = new SerializedObject(ctrl);
        so.FindProperty("previewStage").objectReferenceValue = st.previewStage;
        so.FindProperty("backButton").objectReferenceValue = backBtn;
        so.FindProperty("homeButton").objectReferenceValue = homeBtn;
        so.FindProperty("fighterCountText").objectReferenceValue = countTmp;
        so.FindProperty("levelText").objectReferenceValue = lvlTmp;
        so.FindProperty("xpText").objectReferenceValue = xpTmp;
        so.FindProperty("lumiCardButton").objectReferenceValue = lumiCardBtn;
        so.FindProperty("lumiSelectedBadge").objectReferenceValue = lumiBadge;
        so.FindProperty("lumiCardOutline").objectReferenceValue = lumiOutline;
        so.FindProperty("blizzCardButton").objectReferenceValue = blizzCardBtn;
        so.FindProperty("blizzSelectedBadge").objectReferenceValue = blizzBadge;
        so.FindProperty("blizzCardOutline").objectReferenceValue = blizzOutline;
        so.FindProperty("comingSoonCardButton").objectReferenceValue = lockedBtn;
        so.FindProperty("prevFighterButton").objectReferenceValue = prevBtn;
        so.FindProperty("nextFighterButton").objectReferenceValue = nextBtn;
        so.FindProperty("selectConfirmButton").objectReferenceValue = selectBtn;
        so.FindProperty("selectConfirmLabel").objectReferenceValue = selectLbl;
        so.FindProperty("selectCheckIcon").objectReferenceValue = selectCheck;
        so.FindProperty("startGameDirectButton").objectReferenceValue = startDirectBtn;
        so.FindProperty("fighterNameText").objectReferenceValue = fNameTmp;
        so.FindProperty("fighterRoleText").objectReferenceValue = fRoleTmp;
        so.FindProperty("fighterDescriptionText").objectReferenceValue = fDescTmp;
        so.FindProperty("headerAccentImage").objectReferenceValue = hdrAccent;
        so.FindProperty("statHealthValue").objectReferenceValue = statHealthVal;
        so.FindProperty("statDamageValue").objectReferenceValue = statDamageVal;
        so.FindProperty("statAmmoValue").objectReferenceValue = statAmmoVal;
        so.FindProperty("statReloadValue").objectReferenceValue = statReloadVal;
        so.FindProperty("statRangeLabel").objectReferenceValue = statRangeLbl;
        var segProp = so.FindProperty("rangeBarSegments");
        segProp.arraySize = 5;
        for (int i = 0; i < 5; i++) segProp.GetArrayElementAtIndex(i).objectReferenceValue = rangeSegs[i];
        so.FindProperty("attackNameText").objectReferenceValue = atkNameTmp;
        so.FindProperty("attackDescriptionText").objectReferenceValue = atkDescTmp;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/CharacterSelection.unity");

        // Capture 1920x1080 Character Selection screenshots (BOTH Lumi AND Blizz!)
        CaptureCameraStack(st.baseCam, "63a_02_character_selection_lumi.png", 1920, 1080);

        // Temporarily switch preview to Blizz for Blizz verification shot, then restore Lumi default!
        ctrl.ViewFighter(FighterId.Blizz);
        Canvas.ForceUpdateCanvases();
        CaptureCameraStack(st.baseCam, "63a_02b_character_selection_blizz.png", 1920, 1080);

        ctrl.ViewFighter(FighterId.Lumi);
        Canvas.ForceUpdateCanvases();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/CharacterSelection.unity");
    }

    // =========================================================================
    // NON-INVASIVE CRYSTAL GARDEN BOOTSTRAP + BUILD SETTINGS
    // =========================================================================
    private static void WireCrystalGardenBootstrap()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var lumi = roots.FirstOrDefault(g => g.name == "Player_Lumi");
        var blizz = roots.FirstOrDefault(g => g.name == "Player");
        var marker = roots.FirstOrDefault(g => g.name == "BlizzLandingMarker");
        var camGo = roots.FirstOrDefault(g => g.name == "Main Camera");
        var tpsCam = camGo != null ? camGo.GetComponent<ThirdPersonCamera>() : null;

        if (lumi == null || blizz == null || tpsCam == null)
            throw new Exception("Missing Player_Lumi, Player (Blizz), or ThirdPersonCamera in Arena_CrystalGarden!");

        var boot = roots.FirstOrDefault(g => g.name == "FighterSelectionBootstrap");
        if (boot == null) boot = new GameObject("FighterSelectionBootstrap");
        var applier = boot.GetComponent<FighterSelectionApplier>();
        if (applier == null) applier = boot.AddComponent<FighterSelectionApplier>();

        var so = new SerializedObject(applier);
        so.FindProperty("lumiPlayer").objectReferenceValue = lumi;
        so.FindProperty("blizzPlayer").objectReferenceValue = blizz;
        so.FindProperty("blizzLandingMarker").objectReferenceValue = marker;
        so.FindProperty("thirdPersonCamera").objectReferenceValue = tpsCam;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/CharacterSelection.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Arena_CrystalGarden.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/KnockoutArena.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
        };
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // =========================================================================
    // UI FACTORY HELPERS
    // =========================================================================
    private static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{name}.png");
    private static Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{IconDir}/{name}.png");
    private static Sprite Portrait(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{PortraitDir}/{name}.png");

    private static Transform MakePanel(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Sliced; img.color = Color.white;
        return go.transform;
    }

    private static Image MakeImage(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool sliced)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = !sliced;
        img.color = color;
        return img;
    }

    private static TMP_Text MakeText(Transform parent, string name, string text, float size, FontStyles style, Color color, TextAlignmentOptions align,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta, bool outline)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        if (outline)
        {
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.07f, 0.18f, 0.85f);
            sh.effectDistance = new Vector2(2f, -3f);
        }
        return tmp;
    }

    private static Button MakeStyledButton(Transform parent, string name, Sprite sprite, string label, float fontSize, Color textCol, bool textShadow,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Vector2 textOffset)
    {
        var tf = MakePanel(parent, name, sprite, anchorMin, anchorMax, pivot, pos, size);
        var btn = tf.gameObject.AddComponent<Button>();
        btn.targetGraphic = tf.GetComponent<Image>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
        colors.pressedColor = new Color(0.88f, 0.88f, 0.92f, 1f);
        colors.disabledColor = new Color(0.75f, 0.78f, 0.86f, 0.85f);
        btn.colors = colors;
        tf.gameObject.AddComponent<UIButtonFeedback>();

        if (!string.IsNullOrEmpty(label))
            MakeText(tf, "Label", label, fontSize, FontStyles.Bold, textCol, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), textOffset, Vector2.zero, textShadow);
        return btn;
    }

    private static Button MakeCircleButton(Transform parent, string name, Sprite icon, Color iconTint, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, float diameter)
    {
        var img = MakeImage(parent, name, Spr("UI_CircleBadge"), anchorMin, anchorMax, pivot, pos, new Vector2(diameter, diameter), new Color(0.96f, 0.98f, 1f, 1f), false);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        img.gameObject.AddComponent<UIButtonFeedback>();
        MakeImage(img.transform, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diameter * 0.54f, diameter * 0.54f), iconTint, false);
        return btn;
    }

    private static GameObject MakeCheckBadge(Transform parent, string name, Vector2 anchor, Vector2 offset, float size)
    {
        var bg = MakeImage(parent, name, Spr("UI_CircleBadge"), anchor, anchor, new Vector2(0.5f, 0.5f), offset, new Vector2(size, size), new Color(0.24f, 0.86f, 0.34f, 1f), false);
        MakeImage(bg.transform, "CheckIcon", Icon("Icon_Check"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.56f, size * 0.56f), Color.white, false);
        return bg.gameObject;
    }

    private static (Button btn, GameObject checkBadge, Image outlineImg) MakeFighterCard(Transform parent, string name, string label, Sprite portrait, Vector2 pos, Vector2 size, Color outlineCol, bool selected)
    {
        var card = MakePanel(parent, name, Spr("UI_PanelDarkBlue"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
        var btn = card.gameObject.AddComponent<Button>();
        btn.targetGraphic = card.GetComponent<Image>();
        card.gameObject.AddComponent<UIButtonFeedback>();

        MakeImage(card, "Portrait", portrait, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(size.x - 24f, size.x - 24f), Color.white, false);
        MakeText(card, "NameLabel", label, 30, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(size.x - 16f, 44f), true);

        var outlineImg = MakeImage(card, "ActiveOutline", Spr("UI_CardFrame"), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, outlineCol, true);
        outlineImg.raycastTarget = false;

        var check = MakeCheckBadge(card, "SelectedBadge", new Vector2(1f, 1f), new Vector2(-10f, -10f), 46f);
        check.SetActive(selected);
        return (btn, check, outlineImg);
    }

    private static TMP_Text MakeStatRow(Transform parent, string name, Sprite icon, Color badgeCol, string label, string val, float yPos)
    {
        var row = MakePanel(parent, name, Spr("UI_PillWhite"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(532f, 54f));
        row.GetComponent<Image>().color = new Color(0.10f, 0.13f, 0.30f, 0.72f);
        var badge = MakeImage(row, "IconBg", Spr("UI_CircleWhite"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(40f, 40f), badgeCol, false);
        MakeImage(badge.transform, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f), Color.white, false);
        MakeText(row, "Label", label, 23, FontStyles.Bold, new Color(0.88f, 0.92f, 1f, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(280f, 40f), false);
        return MakeText(row, "Value", val, 26, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(160f, 40f), false);
    }

    private static Slider MakeSlider(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var sl = go.AddComponent<Slider>();
        sl.minValue = 0f; sl.maxValue = 1f; sl.value = 0.85f;

        MakeImage(go.transform, "Background", Spr("UI_PillWhite"), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 18f), new Color(0.10f, 0.12f, 0.26f, 1f), true);

        var fillArea = new GameObject("Fill Area"); fillArea.layer = 5; fillArea.transform.SetParent(go.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>(); faRt.anchorMin = new Vector2(0f, 0.5f); faRt.anchorMax = new Vector2(1f, 0.5f); faRt.sizeDelta = new Vector2(-12f, 18f);
        var fill = MakeImage(fillArea.transform, "Fill", Spr("UI_PillWhite"), Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.28f, 0.88f, 0.98f, 1f), true);
        sl.fillRect = fill.rectTransform;

        var handleArea = new GameObject("Handle Slide Area"); handleArea.layer = 5; handleArea.transform.SetParent(go.transform, false);
        var haRt = handleArea.AddComponent<RectTransform>(); haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one; haRt.sizeDelta = new Vector2(-24f, 0f);
        var handle = MakeImage(handleArea.transform, "Handle", Spr("UI_CircleBadge"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f), Color.white, false);
        sl.handleRect = handle.rectTransform;
        sl.targetGraphic = handle;
        return sl;
    }

    private static Toggle MakeToggle(Transform parent, string name, Vector2 anchor, Vector2 pos)
    {
        var bg = MakeImage(parent, name, Spr("UI_PillWhite"), anchor, anchor, new Vector2(0.5f, 1f), pos, new Vector2(84f, 46f), new Color(0.16f, 0.20f, 0.42f, 1f), true);
        var chk = MakeImage(bg.transform, "Checkmark", Spr("UI_PillWhite"), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f), new Color(0.24f, 0.88f, 0.44f, 1f), true);
        MakeImage(chk.transform, "CheckIcon", Icon("Icon_Check"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f), Color.white, false);
        var tog = bg.gameObject.AddComponent<Toggle>();
        tog.targetGraphic = bg;
        tog.graphic = chk;
        tog.isOn = true;
        return tog;
    }

    private static void CaptureCameraStack(Camera baseCam, string fileName, int w, int h)
    {
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        baseCam.targetTexture = rt;
        baseCam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, fileName), tex.EncodeToPNG());
        baseCam.targetTexture = null;
        RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
    }
}

return Step63ABuildMenuScenes.BuildAll();
