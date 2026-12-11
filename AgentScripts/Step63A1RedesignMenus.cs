using System;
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

public static class Step63A1RedesignMenus
{
    private const string ShotDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string SpriteDir = "Assets/UI/CrystalGardenUI/Sprites";
    private const string IconDir = "Assets/UI/CrystalGardenUI/Icons";
    private const string PortraitDir = "Assets/UI/CrystalGardenUI/Portraits";
    private const string MatDir = "Assets/UI/CrystalGardenUI/Materials";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private static TMP_FontAsset font;
    private static Material matWhiteOut;
    private static Material matLogoOut;
    private static Material matDarkBold;

    public static string Run()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        matWhiteOut = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_PB_WhiteOutlined.mat");
        matLogoOut = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_PB_LogoOutlined.mat");
        matDarkBold = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_PB_DarkBold.mat");
        if (font == null || matWhiteOut == null || matLogoOut == null || matDarkBold == null)
            throw new Exception("Missing TMP font or upgraded Step 63A.1 materials!");

        BuildRedesignedMainLobby();
        BuildRedesignedCharacterSelection();

        // Return cleanly to Arena_CrystalGarden.unity (untouched!)
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        return "STEP63A1_REDESIGN_OK";
    }

    // =========================================================================
    // SHARED DREAMY FANTASY 3D STAGE (Pastel Pink / Lavender / Sky-Blue!)
    // =========================================================================
    private struct StageRefs
    {
        public Camera cam;
        public Canvas canvas;
        public CharacterPreviewStage previewStage;
    }

    private static StageRefs CreateFantasyStage(string canvasName, bool isLobby, Vector3 camPos, Vector3 camLook, Vector3 pedestalPos)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Dreamy Pastel Fantasy Skybox (derived from our own CG_StylizedDaytimeSky shader)
        var skyShader = Shader.Find("CrystalGarden/URP/StylizedDaytimeSky");
        string skyPath = isLobby ? MatDir + "/M_UI_LobbySky.mat" : MatDir + "/M_UI_CharSelSky.mat";
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (skyMat == null)
        {
            skyMat = new Material(skyShader);
            AssetDatabase.CreateAsset(skyMat, skyPath);
        }
        else skyMat.shader = skyShader;

        if (isLobby)
        {
            skyMat.SetColor("_ZenithColor",     new Color(0.28f, 0.56f, 0.98f, 1f));
            skyMat.SetColor("_MidSkyColor",     new Color(0.56f, 0.78f, 1.00f, 1f));
            skyMat.SetColor("_HorizonColor",    new Color(0.95f, 0.80f, 0.96f, 1f)); // soft rose-lavender horizon!
            skyMat.SetColor("_HorizonWarmTint", new Color(1.00f, 0.88f, 0.94f, 1f));
            skyMat.SetColor("_LowerMistColor",  new Color(0.76f, 0.72f, 0.96f, 1f));
            skyMat.SetColor("_NadirColor",      new Color(0.56f, 0.52f, 0.88f, 1f));
            skyMat.SetColor("_CloudLitColor",   new Color(1.00f, 0.96f, 0.99f, 1f));
            skyMat.SetColor("_CloudShadowColor",new Color(0.76f, 0.74f, 0.96f, 1f));
            skyMat.SetFloat("_CloudScale",      1.55f);
            skyMat.SetFloat("_CloudCoverage",   0.46f);
            skyMat.SetFloat("_CloudSoftness",   0.24f);
            skyMat.SetFloat("_CloudOpacity",    0.85f);
            skyMat.SetFloat("_SunHaloIntensity",0.30f);
        }
        else
        {
            // Reference Image 1: dreamy lavender-violet sanctuary sky!
            skyMat.SetColor("_ZenithColor",     new Color(0.42f, 0.38f, 0.92f, 1f));
            skyMat.SetColor("_MidSkyColor",     new Color(0.62f, 0.54f, 0.98f, 1f));
            skyMat.SetColor("_HorizonColor",    new Color(0.84f, 0.72f, 1.00f, 1f));
            skyMat.SetColor("_HorizonWarmTint", new Color(0.98f, 0.80f, 0.98f, 1f));
            skyMat.SetColor("_LowerMistColor",  new Color(0.66f, 0.58f, 0.96f, 1f));
            skyMat.SetColor("_NadirColor",      new Color(0.48f, 0.42f, 0.86f, 1f));
            skyMat.SetColor("_CloudLitColor",   new Color(0.98f, 0.94f, 1.00f, 1f));
            skyMat.SetColor("_CloudShadowColor",new Color(0.70f, 0.62f, 0.96f, 1f));
            skyMat.SetFloat("_CloudScale",      1.45f);
            skyMat.SetFloat("_CloudCoverage",   0.48f);
            skyMat.SetFloat("_CloudSoftness",   0.26f);
            skyMat.SetFloat("_CloudOpacity",    0.72f);
            skyMat.SetFloat("_SunHaloIntensity",0.22f);
        }
        EditorUtility.SetDirty(skyMat);
        RenderSettings.skybox = skyMat;

        // Bright soft studio ambient (zero dark mud!)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor     = new Color(0.42f, 0.52f, 0.78f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.56f, 0.50f, 0.68f, 1f);
        RenderSettings.ambientGroundColor  = new Color(0.44f, 0.38f, 0.58f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = isLobby ? new Color(0.84f, 0.78f, 0.96f, 1f) : new Color(0.72f, 0.64f, 0.96f, 1f);
        RenderSettings.fogStartDistance = isLobby ? 14f : 11f;
        RenderSettings.fogEndDistance = isLobby ? 34f : 24f;

        // Hero Studio Lighting (Key + Pink/Cyan Rim for crisp toy-like character pop!)
        var sunGo = new GameObject("Directional Light");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sunGo.transform.rotation = Quaternion.Euler(30f, 154f, 0f);
        sun.color = new Color(1.00f, 0.97f, 0.95f, 1f);
        sun.intensity = 1.50f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.48f;
        RenderSettings.sun = sun;

        var rimGo = new GameObject("HeroRimLight");
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Directional;
        rimGo.transform.rotation = Quaternion.Euler(18f, -38f, 0f);
        rim.color = new Color(0.58f, 0.92f, 1.00f, 1f);
        rim.intensity = 0.65f;
        rim.shadows = LightShadows.None;

        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Art/Environment/CrystalGarden/Atmosphere/VP_CrystalGarden_Daytime.asset");

        // Main Camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.cullingMask = ~0;
        cam.fieldOfView = isLobby ? 37f : 36f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 200f;
        cam.allowHDR = true;
        camGo.transform.position = camPos;
        camGo.transform.LookAt(camLook, Vector3.up);
        var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderType = CameraRenderType.Base;
        uacd.renderPostProcessing = true;

        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();

        // 2. Pastel Fantasy 3D Stage & Multi-Ring Holographic Podium
        var stageRoot = new GameObject(isLobby ? "Lobby3DStage" : "Selection3DStage").transform;

        var matPlaza    = MakeStageMat("M_UI_StagePlaza.mat",    isLobby ? new Color(0.76f, 0.72f, 0.94f, 1f) : new Color(0.68f, 0.60f, 0.94f, 1f), Color.black, 0.35f);
        var matStone    = MakeStageMat("M_UI_StageStone.mat",    new Color(0.84f, 0.80f, 0.96f, 1f), Color.black, 0.25f);
        var matBlossom  = MakeStageMat("M_UI_CherryBlossom.mat", new Color(1.00f, 0.58f, 0.82f, 1f), new Color(0.24f, 0.06f, 0.16f, 1f), 0.18f);
        var matBanner   = MakeStageMat("M_UI_StageBanner.mat",   new Color(0.96f, 0.42f, 0.78f, 1f), new Color(0.18f, 0.04f, 0.14f, 1f), 0.20f);
        var matPedRim   = MakeStageMat("M_UI_PedestalRim.mat",   new Color(0.32f, 0.28f, 0.62f, 1f), Color.black, 0.45f);
        var matPedGlow  = MakeStageMat("M_UI_PedestalGlow.mat",  new Color(0.44f, 0.96f, 1.00f, 1f), new Color(0.48f, 1.38f, 1.65f, 1f), 0.75f);
        var matPedWhite = MakeStageMat("M_UI_PedestalWhite.mat", Color.white, new Color(0.90f, 1.25f, 1.45f, 1f), 0.85f);
        var matPedCore  = MakeStageMat("M_UI_PedestalCore.mat",  new Color(0.56f, 0.62f, 0.98f, 1f), new Color(0.18f, 0.30f, 0.68f, 1f), 0.55f);

        // Smooth pastel plaza floor
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "PastelPlazaFloor";
        UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.SetParent(stageRoot, false);
        floor.transform.position = new Vector3(0f, -0.50f, 4f);
        floor.transform.localScale = new Vector3(36f, 0.50f, 36f);
        floor.GetComponent<Renderer>().sharedMaterial = matPlaza;

        // Sleek Multi-Ring Holographic Podium (compact height, crisp layered rings, ZERO Z-fighting!)
        var pedRoot = new GameObject("HeroPedestal").transform;
        pedRoot.SetParent(stageRoot, false);
        pedRoot.position = pedestalPos;

        MakePodiumDisc(pedRoot, "PodiumOuterBase",  0.040f, 0.040f, 2.66f, matPedRim);   // top 0.080
        var pedGlow = MakePodiumDisc(pedRoot, "PodiumCyanRing",   0.078f, 0.018f, 2.46f, matPedGlow);  // top 0.096
        MakePodiumDisc(pedRoot, "PodiumWhiteRing",  0.096f, 0.012f, 2.18f, matPedWhite); // top 0.108
        MakePodiumDisc(pedRoot, "PodiumInnerCore",  0.108f, 0.014f, 1.96f, matPedCore);  // top 0.122

        // Background Fantasy Architecture (tinted pastel so UI + 3D match Reference Images 1 & 2!)
        if (isLobby)
        {
            PlaceTintedDecor(stageRoot, "ViaductBridge",  new Vector3( 0.0f, -0.10f, 10.5f), new Vector3(0f,   0f, 0f), new Vector3(2.8f, 2.4f, 2.0f), matStone);
            PlaceTintedDecor(stageRoot, "AncientPillar",  new Vector3(-4.8f,  0.00f,  8.8f), new Vector3(0f,  24f, 0f), new Vector3(1.25f, 1.35f, 1.25f), matStone);
            PlaceTintedDecor(stageRoot, "AncientPillar",  new Vector3( 4.8f,  0.00f,  8.8f), new Vector3(0f, -24f, 0f), new Vector3(1.25f, 1.35f, 1.25f), matStone);
            PlaceTintedDecor(stageRoot, "BannerBlueCat",  new Vector3(-2.65f, 2.45f,  9.8f), new Vector3(0f, 180f, 0f), new Vector3(0.62f, 0.62f, 0.62f), matBanner);
            PlaceTintedDecor(stageRoot, "BannerRedCat",   new Vector3( 2.65f, 2.45f,  9.8f), new Vector3(0f, 180f, 0f), new Vector3(0.62f, 0.62f, 0.62f), matBanner);
            PlaceTintedDecor(stageRoot, "StoneParapet",   new Vector3(-6.4f,  0.00f,  6.2f), new Vector3(0f,  20f, 0f), new Vector3(1.8f, 1.15f, 1.1f), matStone);
            PlaceTintedDecor(stageRoot, "StoneParapet",   new Vector3( 6.4f,  0.00f,  6.2f), new Vector3(0f, -20f, 0f), new Vector3(1.8f, 1.15f, 1.1f), matStone);
            // Cherry-blossom pink framing canopies in upper-left & upper-right (matching Reference Image 2!)
            PlaceTintedDecor(stageRoot, "BroadleafTree",  new Vector3(-7.4f,  0.40f,  6.8f), new Vector3(0f,  35f, 0f), new Vector3(2.8f, 2.8f, 2.8f), matBlossom);
            PlaceTintedDecor(stageRoot, "BroadleafTree",  new Vector3( 7.4f,  0.40f,  6.8f), new Vector3(0f, -35f, 0f), new Vector3(2.8f, 2.8f, 2.8f), matBlossom);
            PlaceTintedDecor(stageRoot, "CrystalPedestalSmall", new Vector3(-4.4f, 0.00f, 4.4f), new Vector3(0f,  25f, 0f), new Vector3(1.15f, 1.15f, 1.15f), matStone);
            PlaceTintedDecor(stageRoot, "CrystalPedestalSmall", new Vector3( 4.4f, 0.00f, 4.4f), new Vector3(0f, -25f, 0f), new Vector3(1.15f, 1.15f, 1.15f), matStone);
        }
        else
        {
            // Reference Image 1: soft distant hazy pastel temple silhouette behind character (clean, uncluttered!)
            PlaceTintedDecor(stageRoot, "ViaductBridge",  new Vector3( 0.2f, -0.10f, 13.5f), new Vector3(0f,   0f, 0f), new Vector3(3.0f, 2.2f, 2.0f), matStone);
            PlaceTintedDecor(stageRoot, "BroadleafTree",  new Vector3(-6.8f,  0.00f, 12.0f), new Vector3(0f,  25f, 0f), new Vector3(2.4f, 2.4f, 2.4f), matBlossom);
            PlaceTintedDecor(stageRoot, "BroadleafTree",  new Vector3( 7.0f,  0.00f, 12.0f), new Vector3(0f, -25f, 0f), new Vector3(2.4f, 2.4f, 2.4f), matBlossom);
        }

        // Real 3D Fighter Display Turntable (Lumi + Blizz)
        var turntable = new GameObject("FighterTurntable").transform;
        turntable.SetParent(pedRoot, false);
        turntable.localPosition = new Vector3(0f, 0.125f, 0f);
        turntable.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var lumiDisplay = InstantiateFighter("Lumi_Display", turntable,
            "Assets/Art/Characters/Lumi/Lumi_Armed_AllAnimations.fbx",
            "Assets/Art/Characters/Lumi/Lumi_Armed_Animator.controller", 2.08f);

        var blizzDisplay = InstantiateFighter("Blizz_Display", turntable,
            "Assets/Art/Characters/Blizz/Blizz_Combat_AllAnimations.fbx",
            "Assets/Art/Characters/Blizz/Blizz_Animator.controller", 1.16f);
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

        // Canvas (ScreenSpaceCamera bound cleanly to Main Camera, 1920x1080)
        var canvasGo = new GameObject(canvasName);
        canvasGo.layer = 5;
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1.2f;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        DynamicGI.UpdateEnvironment();
        return new StageRefs { cam = cam, canvas = canvas, previewStage = previewStage };
    }

    private static GameObject MakePodiumDisc(Transform parent, string name, float y, float halfH, float diam, Material mat)
    {
        var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cyl.name = name;
        UnityEngine.Object.DestroyImmediate(cyl.GetComponent<Collider>());
        cyl.transform.SetParent(parent, false);
        cyl.transform.localPosition = new Vector3(0f, y, 0f);
        cyl.transform.localScale = new Vector3(diam, halfH, diam);
        cyl.GetComponent<Renderer>().sharedMaterial = mat;
        return cyl;
    }

    private static void PlaceTintedDecor(Transform parent, string prefabName, Vector3 pos, Vector3 euler, Vector3 scale, Material overrideMat)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Environment/CrystalGarden/{prefabName}.prefab");
        if (prefab == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = "Stage_" + prefabName;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.eulerAngles = euler;
        go.transform.localScale = scale;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        if (overrideMat != null)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = overrideMat;
        }
    }

    private static GameObject InstantiateFighter(string name, Transform parent, string fbxPath, string animPath, float scale)
    {
        var holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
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

        Bounds b = new Bounds(holder.transform.position, Vector3.zero);
        bool init = false;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
        if (init) inst.transform.localPosition = new Vector3(0f, holder.transform.position.y - b.min.y, 0f);
        return holder;
    }

    private static Material MakeStageMat(string fileName, Color baseCol, Color emCol, float smooth)
    {
        string path = MatDir + "/" + fileName;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", baseCol);
        mat.SetFloat("_Smoothness", smooth);
        if (emCol.maxColorComponent > 0.001f) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emCol); }
        else { mat.DisableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black); }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =========================================================================
    // 1. REDESIGNED MAIN LOBBY (Reference Image 2: "PrettyBattle_ Lumi ile Savaşa Başla")
    // =========================================================================
    private static void BuildRedesignedMainLobby()
    {
        // Camera framed cleanly so Lumi's antennas sit BELOW the Keskin Nişancı pill AND the ENTIRE podium sits ABOVE the bottom bar!
        var st = CreateFantasyStage("MainMenuCanvas", true, new Vector3(0f, 1.94f, -6.55f), new Vector3(0f, 0.82f, 0f), new Vector3(0f, 0f, 0f));
        var root = st.canvas.transform;

        // 1. TOP-LEFT: Strong Opaque Profile Card ("eyll", Lv. 1, 30 / 100)
        var prof = MakePanel(root, "ProfileCard", Spr("UI_PanelDarkBlue"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(38f, -28f), new Vector2(506f, 132f));
        var avatarBox = MakeImage(prof, "AvatarBox", Spr("UI_ButtonCyanGlow"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 2f), new Vector2(96f, 96f), Color.white, true);
        MakeImage(avatarBox.transform, "AvatarIcon", Icon("Icon_Mascot"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(58f, 58f), new Color(0.14f, 0.16f, 0.42f, 1f), false);

        var playerNameTmp = MakeOutlinedText(prof, "PlayerName", "eyll", 36, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -14f), new Vector2(240f, 46f), matWhiteOut);

        var lvlPill = MakePanel(prof, "LevelPill", Spr("UI_ButtonPurple"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(124f, 22f), new Vector2(106f, 46f));
        var playerLvlTmp = MakeOutlinedText(lvlPill, "LevelText", "Lv. 1", 23, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, matWhiteOut);

        var xpBg = MakeImage(prof, "XpBarBg", Spr("UI_PillWhite"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(240f, 27f), new Vector2(236f, 36f), new Color(0.10f, 0.10f, 0.28f, 1f), true);
        var xpFillGo = new GameObject("XpFill"); xpFillGo.layer = 5; xpFillGo.transform.SetParent(xpBg.transform, false);
        var xpFillRt = xpFillGo.AddComponent<RectTransform>();
        xpFillRt.anchorMin = new Vector2(0f, 0f); xpFillRt.anchorMax = new Vector2(1f, 1f); xpFillRt.pivot = new Vector2(0f, 0.5f);
        xpFillRt.offsetMin = new Vector2(8f, 6f); xpFillRt.offsetMax = new Vector2(-8f, -6f);
        var xpFill = xpFillGo.AddComponent<Image>();
        xpFill.sprite = Spr("UI_PillWhite"); xpFill.color = new Color(0.84f, 0.44f, 1.00f, 1f);
        xpFill.type = Image.Type.Filled; xpFill.fillMethod = Image.FillMethod.Horizontal; xpFill.fillAmount = 0.30f;
        var playerXpTmp = MakeOutlinedText(xpBg.transform, "XpText", "30 / 100", 21, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, matWhiteOut);

        // 2. TOP-CENTER: Prominent PrettyBattle Logo Emblem + Crisp Nameplate + Pink Role Pill
        var logoCrest = MakeImage(root, "PrettyBattleLogo", Spr("UI_LogoCrest"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(490f, 134f), Color.white, false);
        MakeOutlinedText(logoCrest.transform, "LogoText", "PrettyBattle", 56, Color.white, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), Vector2.zero, matLogoOut);
        MakeImage(logoCrest.transform, "LogoStar", Icon("Icon_Star"), new Vector2(0.68f, 1f), new Vector2(0.68f, 1f), new Vector2(0.5f, 0.5f), new Vector2(16f, -20f), new Vector2(46f, 46f), new Color(1.00f, 0.90f, 0.26f, 1f), false);

        var namePlate = MakePanel(root, "FighterNameplate", Spr("UI_WhitePillFramed"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(276f, 66f));
        var fighterNameTmp = MakeOutlinedText(namePlate, "FighterName", "LUMI", 40, new Color(0.12f, 0.12f, 0.28f, 1f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, matDarkBold);
        var nameSparks = MakeImage(namePlate, "NameSparks", Icon("Icon_SparkleTicks"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 8f), new Vector2(46f, 46f), new Color(1.00f, 0.90f, 0.26f, 1f), false);
        nameSparks.transform.localScale = new Vector3(-1f, 1f, 1f);

        var rolePill = MakePanel(root, "FighterRolePill", Spr("UI_ButtonPink"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(272f, 46f));
        MakeImage(rolePill, "RoleIcon", Icon("Icon_Target"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 2f), new Vector2(28f, 28f), Color.white, false);
        var fighterRoleTmp = MakeOutlinedText(rolePill, "FighterRole", "Keskin Nişancı", 22, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(14f, 2f), Vector2.zero, matWhiteOut);

        // 3. TOP-RIGHT: Glossy Circular Settings Button + Clean Quit Circle
        var settingsBtn = MakeGlossyCircleButton(root, "SettingsButton", Icon("Icon_Gear"), new Color(0.22f, 0.22f, 0.56f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-42f, -32f), 104f);
        var quitShortcutBtn = MakeGlossyCircleButton(root, "QuitShortcutButton", Icon("Icon_Quit"), new Color(0.82f, 0.20f, 0.36f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-160f, -42f), 82f);

        // 4. LEFT-MIDDLE: Large Polished "SAVAŞÇILAR" Button with Bursting Cards Emblem + Sparkles
        var fightersBtn = MakeJuicyButton(root, "FightersButton", Spr("UI_ButtonBlue"), "SAVAŞÇILAR", 34, Color.white, matWhiteOut,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 42f), new Vector2(334f, 128f), new Vector2(0f, -14f));
        var cardsBadge = MakeImage(fightersBtn.transform, "CardsBadge", Spr("UI_ButtonPink"), new Vector2(0.36f, 1f), new Vector2(0.36f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(96f, 96f), Color.white, true);
        cardsBadge.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
        MakeImage(cardsBadge.transform, "CardsIcon", Icon("Icon_Cards"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(56f, 56f), Color.white, false);
        MakeImage(fightersBtn.transform, "CardsSparks", Icon("Icon_SparkleTicks"), new Vector2(0.76f, 1f), new Vector2(0.76f, 1f), new Vector2(0.5f, 0.5f), new Vector2(10f, 26f), new Vector2(54f, 54f), new Color(1.00f, 0.90f, 0.26f, 1f), false);

        // 5. BOTTOM-LEFT / CENTER: Opaque Dark-Indigo Game Mode Bar ("OYUN MODU")
        var modeBar = MakePanel(root, "GameModeBar", Spr("UI_PanelDarkBlue"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(46f, 30f), new Vector2(1176f, 154f));
        MakeOutlinedText(modeBar, "ModeHeader", "OYUN MODU", 32, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 3f), new Vector2(246f, 64f), matWhiteOut);

        var knockoutBtn = MakeJuicyButton(modeBar, "KnockoutModeButton", Spr("UI_ButtonCyanGlow"), "Knockout", 36, new Color(0.10f, 0.14f, 0.36f, 1f), matDarkBold,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(288f, 3f), new Vector2(418f, 112f), new Vector2(28f, 2f));
        MakeImage(knockoutBtn.transform, "KnockoutIcon", Icon("Icon_Target"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 2f), new Vector2(58f, 58f), new Color(0.12f, 0.22f, 0.56f, 1f), false);
        var koCheck = MakeCheckBadge(knockoutBtn.transform, "KnockoutCheckBadge", new Vector2(1f, 1f), new Vector2(-12f, -10f), 46f);

        var gemBtn = MakeJuicyButton(modeBar, "GemCollectionButton", Spr("UI_ButtonLocked"), "", 24, Color.white, matWhiteOut,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(726f, 3f), new Vector2(418f, 112f), Vector2.zero);
        gemBtn.interactable = false;
        MakeImage(gemBtn.transform, "GemIcon", Icon("Icon_Gem"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 2f), new Vector2(56f, 56f), new Color(0.80f, 0.84f, 0.96f, 0.85f), false);
        MakeOutlinedText(gemBtn.transform, "GemTitle", "Gem Collection", 29, new Color(0.90f, 0.92f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -18f), new Vector2(296f, 40f), matWhiteOut);
        MakeImage(gemBtn.transform, "GemLock", Icon("Icon_Lock"), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(102f, 24f), new Vector2(28f, 28f), new Color(0.92f, 0.92f, 1f, 0.92f), false);
        MakeOutlinedText(gemBtn.transform, "GemSoon", "Yakında", 25, new Color(1.00f, 0.86f, 0.32f, 1f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(138f, 20f), new Vector2(200f, 36f), matWhiteOut);

        // 6. BOTTOM-RIGHT: Big Juicy Golden-Yellow "SAVAŞA BAŞLA" Button + Sparkle Ticks!
        var startBtn = MakeJuicyButton(root, "StartBattleButton", Spr("UI_ButtonYellow"), "SAVAŞA BAŞLA", 42, new Color(0.14f, 0.12f, 0.28f, 1f), matDarkBold,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-46f, 28f), new Vector2(616f, 158f), new Vector2(36f, 4f));
        MakeImage(startBtn.transform, "SwordsIcon", Icon("Icon_Swords"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 4f), new Vector2(74f, 74f), new Color(0.56f, 0.26f, 0.04f, 1f), false);
        MakeImage(startBtn.transform, "StartSparks", Icon("Icon_SparkleTicks"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-18f, 18f), new Vector2(66f, 66f), new Color(1.00f, 0.94f, 0.42f, 1f), false);

        // 7. SETTINGS MODAL OVERLAY (Opaque, Chunky, High-Contrast)
        var settingsOverlay = new GameObject("SettingsOverlay");
        settingsOverlay.layer = 5;
        settingsOverlay.transform.SetParent(root, false);
        var ovRt = settingsOverlay.AddComponent<RectTransform>();
        ovRt.anchorMin = Vector2.zero; ovRt.anchorMax = Vector2.one; ovRt.offsetMin = Vector2.zero; ovRt.offsetMax = Vector2.zero;
        var ovBg = settingsOverlay.AddComponent<Image>();
        ovBg.color = new Color(0.06f, 0.05f, 0.18f, 0.78f);

        var modal = MakePanel(settingsOverlay.transform, "SettingsPanel", Spr("UI_PanelDarkBlue"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 540f));
        var modalHdr = MakePanel(modal, "SettingsHeader", Spr("UI_ButtonPurple"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(380f, 84f));
        MakeOutlinedText(modalHdr, "SettingsTitle", "AYARLAR", 42, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, matWhiteOut);

        MakeOutlinedText(modal, "VolLabel", "Ana Ses Seviyesi", 30, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -126f), new Vector2(340f, 44f), matWhiteOut);
        var volPctTmp = MakeOutlinedText(modal, "VolPercent", "85%", 30, new Color(0.45f, 0.96f, 1f, 1f), TextAlignmentOptions.MidlineRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-62f, -126f), new Vector2(120f, 44f), matWhiteOut);
        var volSlider = MakeSlider(modal, "VolumeSlider", new Vector2(0.5f, 1f), new Vector2(0f, -194f), new Vector2(636f, 46f));

        MakeOutlinedText(modal, "FsLabel", "Tam Ekran Modu", 30, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -278f), new Vector2(340f, 48f), matWhiteOut);
        var fsToggle = MakeToggle(modal, "FullscreenToggle", new Vector2(1f, 1f), new Vector2(-108f, -276f));

        var modalQuitBtn = MakeJuicyButton(modal, "SettingsQuitButton", Spr("UI_ButtonPink"), "OYUNDAN ÇIK", 28, Color.white, matWhiteOut,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 44f), new Vector2(290f, 94f), new Vector2(0f, 2f));
        var modalCloseBtn = MakeJuicyButton(modal, "CloseSettingsButton", Spr("UI_ButtonBlue"), "KAPAT", 30, Color.white, matWhiteOut,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 44f), new Vector2(290f, 94f), new Vector2(0f, 2f));

        settingsOverlay.SetActive(false);

        // Wire existing MainLobbyController (ZERO logic changes!)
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

        CaptureShot(st.cam, "63a1_01_main_lobby_1920x1080.png", 1920, 1080);
        CaptureShot(st.cam, "63a1_01_main_lobby_1280x720.png",  1280, 720);
        settingsOverlay.SetActive(true);
        CaptureShot(st.cam, "63a1_01b_main_lobby_settings.png", 1920, 1080);
        settingsOverlay.SetActive(false);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/MainMenu.unity");
    }

    // =========================================================================
    // 2. REDESIGNED FIGHTER SELECTION (Reference Image 1: "Lumi'nin Savaşçı Seçim Ekranı")
    // =========================================================================
    private static void BuildRedesignedCharacterSelection()
    {
        // Camera aimed cleanly so Lumi/Blizz + ENTIRE glowing podium sit STRICTLY ABOVE the bottom confirmation button!
        var st = CreateFantasyStage("CharacterSelectionCanvas", false, new Vector3(0.18f, 1.80f, -6.10f), new Vector3(0.18f, 0.88f, 0f), new Vector3(0.18f, 0f, 0f));
        var root = st.canvas.transform;

        // 1. TOP-LEFT: Chunky Rounded-Square Back Button + "SAVAŞÇILAR" Header Ribbon
        var backBtn = MakeSquareIconButton(root, "BackButton", Icon("Icon_BackArrow"), Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -20f), new Vector2(96f, 92f));
        var hdr = MakePanel(root, "HeaderBar", Spr("UI_PanelDarkBlue"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(138f, -18f), new Vector2(510f, 98f));
        var hdrMascotBg = MakeImage(hdr, "HeaderMascotBg", Spr("UI_CircleGlossy"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 2f), new Vector2(70f, 70f), Color.white, false);
        MakeImage(hdrMascotBg.transform, "HeaderMascot", Icon("Icon_Mascot"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(44f, 44f), new Color(0.20f, 0.22f, 0.56f, 1f), false);
        MakeOutlinedText(hdr, "HeaderTitle", "SAVAŞÇILAR", 42, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(102f, -8f), new Vector2(380f, 52f), matWhiteOut);
        var countTmp = MakeOutlinedText(hdr, "FighterCount", "2 / 3 Savaşçı", 23, new Color(0.84f, 0.90f, 1f, 1f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(104f, 14f), new Vector2(300f, 30f), matWhiteOut);

        // 2. TOP-RIGHT: Star + Lv.1 + Bright Yellow XP Bar + Chunky Home Button
        var homeBtn = MakeSquareIconButton(root, "HomeButton", Icon("Icon_Home"), Color.white, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(96f, 92f));
        var xpBarPanel = MakePanel(root, "TopXpPill", Spr("UI_PanelDarkBlue"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-142f, -24f), new Vector2(446f, 84f));
        MakeImage(xpBarPanel, "StarIcon", Icon("Icon_Star"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 2f), new Vector2(56f, 56f), new Color(1.00f, 0.86f, 0.18f, 1f), false);
        var lvlTmp = MakeOutlinedText(xpBarPanel, "TopLevel", "Lv. 1", 30, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(82f, 2f), new Vector2(96f, 44f), matWhiteOut);
        var xpYellowBg = MakeImage(xpBarPanel, "TopXpYellow", Spr("UI_ButtonYellow"), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 2f), new Vector2(236f, 46f), Color.white, true);
        var xpTmp = MakeOutlinedText(xpYellowBg.transform, "TopXp", "30 / 100 XP", 23, new Color(0.14f, 0.12f, 0.28f, 1f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, matDarkBold);

        // 3. LEFT ROSTER TRAY (Opaque Soft Lavender-Violet Frame + High-Contrast Fighter Cards!)
        var roster = MakePanel(root, "RosterPanel", Spr("UI_PanelSoftCard"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, -34f), new Vector2(492f, 764f));

        var (lumiCardBtn, lumiBadge, lumiOutline) = MakeRichFighterCard(roster, "LumiCard", "LUMI", Portrait("Portrait_Lumi"),
            new Vector2(26f, -30f), new Vector2(212f, 304f), new Color(1.00f, 0.36f, 0.78f, 1f), true);

        var (blizzCardBtn, blizzBadge, blizzOutline) = MakeRichFighterCard(roster, "BlizzCard", "BLIZZ", Portrait("Portrait_Blizz"),
            new Vector2(252f, -30f), new Vector2(212f, 304f), new Color(0.24f, 0.32f, 0.64f, 1f), false);

        // Locked Coming Soon Card (matching cohesive border frame!)
        var lockedCard = MakePanel(roster, "ComingSoonCard", Spr("UI_ButtonLocked"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -354f), new Vector2(212f, 336f));
        var lockedBtn = lockedCard.gameObject.AddComponent<Button>();
        lockedBtn.interactable = false;
        MakeImage(lockedCard, "LockedPortrait", Portrait("Portrait_Locked"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(174f, 184f), Color.white, false);
        MakeImage(lockedCard, "LockIcon", Icon("Icon_Lock"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(58f, 58f), Color.white, false);
        MakeOutlinedText(lockedCard, "UnknownLabel", "???", 32, Color.white, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(180f, 38f), matWhiteOut);
        var soonPill = MakePanel(lockedCard, "SoonPill", Spr("UI_ButtonYellow"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(174f, 52f));
        MakeOutlinedText(soonPill, "SoonText", "YAKINDA!", 24, new Color(0.14f, 0.12f, 0.28f, 1f), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Vector2.zero, matDarkBold);
        var lockFrame = MakeImage(lockedCard, "LockedFrame", Spr("UI_CardFrame"), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f), new Color(0.24f, 0.30f, 0.58f, 1f), true);
        lockFrame.raycastTarget = false;

        // 4. CENTER STAGE CONTROLS: Flanking Arrows + ONE Prominent Bottom-Center Confirm Button (ZERO Podium Overlap!)
        var prevBtn = MakeGlossyCircleButton(root, "PrevFighterButton", Icon("Icon_BackArrow"), new Color(0.20f, 0.22f, 0.56f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, -20f), 82f);
        var nextBtn = MakeGlossyCircleButton(root, "NextFighterButton", Icon("Icon_BackArrow"), new Color(0.20f, 0.22f, 0.56f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(215f, -20f), 82f);
        nextBtn.transform.GetChild(0).localScale = new Vector3(-1f, 1f, 1f);

        var selectBtn = MakeJuicyButton(root, "SelectConfirmButton", Spr("UI_ButtonBlue"), "SEÇİLDİ", 38, Color.white, matWhiteOut,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-62f, 34f), new Vector2(390f, 114f), new Vector2(28f, 4f));
        var selectLbl = selectBtn.GetComponentInChildren<TMP_Text>();
        var selectCheck = MakeImage(selectBtn.transform, "SelectCheckIcon", Icon("Icon_Check"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 4f), new Vector2(48f, 48f), Color.white, false).gameObject;

        // 5. RIGHT OPAQUE FIGHTER INFO PANEL (Reference Image 1!) + Clean Direct Start Button docked right underneath!
        var info = MakePanel(root, "FighterInfoPanel", Spr("UI_PanelDarkBlue"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -134f), new Vector2(616f, 774f));

        // Vibrant Header Banner (magenta-pink for Lumi / ice-blue for Blizz!)
        var hdrAccent = MakeImage(info, "HeaderAccent", Spr("UI_WhitePillFramed"), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(-32f, 108f), new Color(0.95f, 0.25f, 0.64f, 1f), true);
        var roleCircle = MakeImage(hdrAccent.transform, "RoleBadgeBg", Spr("UI_CircleGlossy"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 2f), new Vector2(76f, 76f), Color.white, false);
        MakeImage(roleCircle.transform, "RoleBadge", Icon("Icon_Target"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(46f, 46f), new Color(0.20f, 0.14f, 0.44f, 1f), false);
        var fNameTmp = MakeOutlinedText(hdrAccent.transform, "InfoFighterName", "LUMI", 44, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(106f, -10f), new Vector2(-120f, 52f), matWhiteOut);
        var fRoleTmp = MakeOutlinedText(hdrAccent.transform, "InfoFighterRole", "Keskin Nişancı", 23, new Color(1f, 0.96f, 1f, 1f), TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(108f, 16f), new Vector2(-120f, 32f), matWhiteOut);

        // Description (High-Contrast White!)
        var fDescTmp = MakeOutlinedText(info, "InfoDescription", "Uzaktan isabetli atışlar yapan, hızlı ve etkili bir enerji savaşçısı.", 24, Color.white, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(-60f, 68f), matWhiteOut);
        fDescTmp.textWrappingMode = TextWrappingModes.Normal;

        // 5 Striped Verified Stat Rows (matching Reference Image 1!)
        var statHealthVal = MakeStripedStatRow(info, "StatHealth", Icon("Icon_Heart"),  new Color(0.22f, 0.84f, 0.34f, 1f), "Sağlık",            "100",    -220f, true);
        var statDamageVal = MakeStripedStatRow(info, "StatDamage", Icon("Icon_Burst"),  new Color(0.96f, 0.24f, 0.32f, 1f), "Hasar",             "25",     -282f, false);
        var statAmmoVal   = MakeStripedStatRow(info, "StatAmmo",   Icon("Icon_Ammo"),   new Color(0.22f, 0.62f, 1.00f, 1f), "Mermi Kapasitesi",  "6",      -344f, true);
        var statReloadVal = MakeStripedStatRow(info, "StatReload", Icon("Icon_Reload"), new Color(0.68f, 0.32f, 0.98f, 1f), "Doldurma Süresi",   "1.5 sn", -406f, false);

        // Range bar row
        var rangeRow = MakeImage(info, "StatRange", Spr("UI_PillWhite"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -468f), new Vector2(560f, 56f), new Color(0.11f, 0.12f, 0.34f, 0.92f), true);
        var rBadge = MakeImage(rangeRow.transform, "IconBg", Spr("UI_PillWhite"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(44f, 44f), new Color(0.98f, 0.68f, 0.12f, 1f), true);
        MakeImage(rBadge.transform, "Icon", Icon("Icon_Target"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f), Color.white, false);
        MakeOutlinedText(rangeRow.transform, "Label", "Menzil", 24, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(140f, 44f), matWhiteOut);
        var rangeSegs = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            rangeSegs[i] = MakeImage(rangeRow.transform, $"Seg_{i}", Spr("UI_PillWhite"), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-120f - (4 - i) * 48f, 0f), new Vector2(42f, 24f), new Color(1.00f, 0.82f, 0.16f, 1f), true);
        }
        var statRangeLbl = MakeOutlinedText(rangeRow.transform, "RangeLabel", "Uzun", 24, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(96f, 44f), matWhiteOut);

        // SALDIRI Card
        MakeOutlinedText(info, "AttackHeader", "SALDIRI", 30, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -540f), new Vector2(240f, 40f), matWhiteOut);
        var atkCard = MakePanel(info, "AttackCard", Spr("UI_PanelSoftCard"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(560f, 162f));
        atkCard.GetComponent<Image>().color = new Color(0.58f, 0.56f, 0.90f, 0.96f);
        var atkIconBg = MakeImage(atkCard, "AtkIconBg", Spr("UI_ButtonPurple"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 2f), new Vector2(106f, 106f), Color.white, true);
        MakeImage(atkIconBg.transform, "AtkIcon", Icon("Icon_Burst"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62f, 62f), new Color(1.00f, 0.86f, 0.98f, 1f), false);
        var atkNameTmp = MakeOutlinedText(atkCard, "AttackName", "Enerji Mermisi", 28, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(140f, -18f), new Vector2(-156f, 38f), matWhiteOut);
        var atkDescTmp = MakeOutlinedText(atkCard, "AttackDesc", "Düz ilerleyen, isabet ettiği rakibe 25 hasar veren hızlı enerji atışı.", 22, Color.white, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(140f, -60f), new Vector2(-156f, 86f), matWhiteOut);
        atkDescTmp.textWrappingMode = TextWrappingModes.Normal;

        // Clean Secondary Direct-Start Button neatly docked below Right Info Panel (ZERO podium crowding!)
        var startDirectBtn = MakeJuicyButton(root, "StartGameDirectButton", Spr("UI_ButtonYellow"), "SAVAŞA BAŞLA", 32, new Color(0.14f, 0.12f, 0.28f, 1f), matDarkBold,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 34f), new Vector2(616f, 114f), new Vector2(28f, 4f));
        MakeImage(startDirectBtn.transform, "SwordsSmall", Icon("Icon_Swords"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(128f, 4f), new Vector2(54f, 54f), new Color(0.54f, 0.24f, 0.04f, 1f), false);

        // Wire existing CharacterSelectionController (ZERO logic changes!)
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
        so.FindProperty("activeCardBorderColor").colorValue = new Color(1.00f, 0.36f, 0.78f, 1f);
        so.FindProperty("inactiveCardBorderColor").colorValue = new Color(0.24f, 0.32f, 0.64f, 1f);
        var segProp = so.FindProperty("rangeBarSegments");
        segProp.arraySize = 5;
        for (int i = 0; i < 5; i++) segProp.GetArrayElementAtIndex(i).objectReferenceValue = rangeSegs[i];
        so.FindProperty("attackNameText").objectReferenceValue = atkNameTmp;
        so.FindProperty("attackDescriptionText").objectReferenceValue = atkDescTmp;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/CharacterSelection.unity");

        CaptureShot(st.cam, "63a1_02_char_selection_lumi_1920x1080.png", 1920, 1080);
        CaptureShot(st.cam, "63a1_02_char_selection_lumi_1280x720.png",  1280, 720);

        ctrl.ViewFighter(FighterId.Blizz);
        CaptureShot(st.cam, "63a1_03_char_selection_blizz_1920x1080.png", 1920, 1080);

        ctrl.ViewFighter(FighterId.Lumi);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/CharacterSelection.unity");
    }

    // =========================================================================
    // POLISHED UI FACTORY HELPERS
    // =========================================================================
    private static Sprite Spr(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{n}.png");
    private static Sprite Icon(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{IconDir}/{n}.png");
    private static Sprite Portrait(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{PortraitDir}/{n}.png");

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

    private static TMP_Text MakeOutlinedText(Transform parent, string name, string text, float size, Color col, TextAlignmentOptions align,
        Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 sizeDelta, Material tmpMat)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSharedMaterial = tmpMat;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = col;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button MakeJuicyButton(Transform parent, string name, Sprite sprite, string label, float fontSize, Color textCol, Material tmpMat,
        Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 size, Vector2 textOffset)
    {
        var tf = MakePanel(parent, name, sprite, aMin, aMax, piv, pos, size);
        var btn = tf.gameObject.AddComponent<Button>();
        btn.targetGraphic = tf.GetComponent<Image>();
        var c = btn.colors;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
        c.pressedColor = new Color(0.88f, 0.88f, 0.92f, 1f);
        c.disabledColor = new Color(0.84f, 0.86f, 0.92f, 0.95f);
        btn.colors = c;
        tf.gameObject.AddComponent<UIButtonFeedback>();
        if (!string.IsNullOrEmpty(label))
            MakeOutlinedText(tf, "Label", label, fontSize, textCol, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), textOffset, Vector2.zero, tmpMat);
        return btn;
    }

    private static Button MakeGlossyCircleButton(Transform parent, string name, Sprite icon, Color tint, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, float diam)
    {
        var img = MakeImage(parent, name, Spr("UI_CircleGlossy"), aMin, aMax, piv, pos, new Vector2(diam, diam), Color.white, false);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        img.gameObject.AddComponent<UIButtonFeedback>();
        MakeImage(img.transform, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(diam * 0.50f, diam * 0.50f), tint, false);
        return btn;
    }

    private static Button MakeSquareIconButton(Transform parent, string name, Sprite icon, Color tint, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 size)
    {
        var tf = MakePanel(parent, name, Spr("UI_RoundedSquareBtn"), aMin, aMax, piv, pos, size);
        var btn = tf.gameObject.AddComponent<Button>();
        btn.targetGraphic = tf.GetComponent<Image>();
        tf.gameObject.AddComponent<UIButtonFeedback>();
        MakeImage(tf, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(size.x * 0.48f, size.y * 0.48f), tint, false);
        return btn;
    }

    private static GameObject MakeCheckBadge(Transform parent, string name, Vector2 anchor, Vector2 offset, float size)
    {
        var bg = MakeImage(parent, name, Spr("UI_CircleGlossy"), anchor, anchor, new Vector2(0.5f, 0.5f), offset, new Vector2(size, size), new Color(0.26f, 0.90f, 0.36f, 1f), false);
        MakeImage(bg.transform, "CheckIcon", Icon("Icon_Check"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(size * 0.52f, size * 0.52f), Color.white, false);
        return bg.gameObject;
    }

    private static (Button btn, GameObject checkBadge, Image outlineImg) MakeRichFighterCard(Transform parent, string name, string label, Sprite portrait, Vector2 pos, Vector2 size, Color outlineCol, bool selected)
    {
        var card = MakePanel(parent, name, Spr("UI_PanelDarkBlue"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
        var btn = card.gameObject.AddComponent<Button>();
        btn.targetGraphic = card.GetComponent<Image>();
        card.gameObject.AddComponent<UIButtonFeedback>();

        // Large bright portrait
        MakeImage(card, "Portrait", portrait, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(size.x - 28f, size.x - 16f), Color.white, false);

        // Dark bottom ribbon for high-contrast character name
        var bar = MakeImage(card, "NameRibbon", Spr("UI_PillWhite"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(size.x - 28f, 54f), new Color(0.11f, 0.12f, 0.32f, 0.95f), true);
        MakeOutlinedText(bar.transform, "NameLabel", label, 30, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, matWhiteOut);

        var outlineImg = MakeImage(card, "ActiveOutline", Spr("UI_CardFrame"), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f), outlineCol, true);
        outlineImg.raycastTarget = false;

        var check = MakeCheckBadge(card, "SelectedBadge", new Vector2(1f, 1f), new Vector2(-14f, -14f), 54f);
        check.SetActive(selected);
        return (btn, check, outlineImg);
    }

    private static TMP_Text MakeStripedStatRow(Transform parent, string name, Sprite icon, Color badgeCol, string label, string val, float yPos, bool darker)
    {
        var row = MakeImage(parent, name, Spr("UI_PillWhite"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(560f, 56f),
            darker ? new Color(0.11f, 0.12f, 0.34f, 0.92f) : new Color(0.16f, 0.18f, 0.44f, 0.85f), true);
        var badge = MakeImage(row.transform, "IconBg", Spr("UI_PillWhite"), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(44f, 44f), badgeCol, true);
        MakeImage(badge.transform, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f), Color.white, false);
        MakeOutlinedText(row.transform, "Label", label, 24, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(300f, 44f), matWhiteOut);
        return MakeOutlinedText(row.transform, "Value", val, 28, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(170f, 44f), matWhiteOut);
    }

    private static Slider MakeSlider(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name); go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
        var sl = go.AddComponent<Slider>();
        sl.minValue = 0f; sl.maxValue = 1f; sl.value = 0.85f;

        MakeImage(go.transform, "Background", Spr("UI_PillWhite"), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 22f), new Color(0.08f, 0.09f, 0.24f, 1f), true);
        var fillArea = new GameObject("Fill Area"); fillArea.layer = 5; fillArea.transform.SetParent(go.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>(); faRt.anchorMin = new Vector2(0f, 0.5f); faRt.anchorMax = new Vector2(1f, 0.5f); faRt.sizeDelta = new Vector2(-12f, 18f);
        var fill = MakeImage(fillArea.transform, "Fill", Spr("UI_PillWhite"), Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.32f, 0.90f, 1.00f, 1f), true);
        sl.fillRect = fill.rectTransform;

        var handleArea = new GameObject("Handle Slide Area"); handleArea.layer = 5; handleArea.transform.SetParent(go.transform, false);
        var haRt = handleArea.AddComponent<RectTransform>(); haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one; haRt.sizeDelta = new Vector2(-24f, 0f);
        var handle = MakeImage(handleArea.transform, "Handle", Spr("UI_CircleGlossy"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f), Color.white, false);
        sl.handleRect = handle.rectTransform;
        sl.targetGraphic = handle;
        return sl;
    }

    private static Toggle MakeToggle(Transform parent, string name, Vector2 anchor, Vector2 pos)
    {
        var bg = MakeImage(parent, name, Spr("UI_PillWhite"), anchor, anchor, new Vector2(0.5f, 1f), pos, new Vector2(94f, 52f), new Color(0.12f, 0.14f, 0.34f, 1f), true);
        var chk = MakeImage(bg.transform, "Checkmark", Spr("UI_PillWhite"), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f), new Color(0.24f, 0.90f, 0.42f, 1f), true);
        MakeImage(chk.transform, "CheckIcon", Icon("Icon_Check"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f), Color.white, false);
        var tog = bg.gameObject.AddComponent<Toggle>();
        tog.targetGraphic = bg; tog.graphic = chk; tog.isOn = true;
        return tog;
    }

    private static void CaptureShot(Camera cam, string fileName, int w, int h)
    {
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, fileName), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
    }
}

return Step63A1RedesignMenus.Run();
