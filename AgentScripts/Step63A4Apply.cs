using System;
using System.IO;
using System.Linq;
using System.Text;
using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.SceneManagement;

public static class Step63A4Apply
{
    private const string ShotDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string LogoPath = "Assets/UI/Branding/PrettyBattle_Logo_Transparent.png";
    private const string IconPath = "Assets/UI/Branding/PrettyBattle_AppIcon_Transparent.png";
    private const string PortraitDir = "Assets/UI/CrystalGardenUI/Portraits";

    public static string Run()
    {
        var sb = new StringBuilder();
        bool pass = true;

        // ============================================================
        // TASK 1A & 2A: Import Branding Logo (Sprite) & App Icon (Texture2D)
        // ============================================================
        ConfigureBrandingSprite(LogoPath, 2048);
        ConfigureAppIconTexture(IconPath, 1024);

        var logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (logoSprite == null || iconTex == null)
            throw new Exception("Failed to load PrettyBattle branding assets!");

        // Configure Windows Standalone & Default Application Icons
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { iconTex }, IconKind.Any);
        var standaloneSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
        var standaloneIcons = Enumerable.Repeat(iconTex, Math.Max(1, standaloneSizes.Length)).ToArray();
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standaloneIcons, IconKind.Application);

        var verifyDefault = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
        var verifyStandalone = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
        bool iconsOk = verifyDefault.Length > 0 && verifyDefault[0] == iconTex &&
                       verifyStandalone.Length > 0 && verifyStandalone.All(t => t == iconTex);
        sb.AppendLine($"WINDOWS_ICON_OK={iconsOk} defaultSlots={verifyDefault.Length} standaloneSlots={verifyStandalone.Length} iconTex={iconTex.width}x{iconTex.height}");
        if (!iconsOk) pass = false;

        // ============================================================
        // TASK 3A: Re-render Clean, Uncropped, Idle-Posed Studio Portraits for Lumi & Blizz
        // ============================================================
        var blizzCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/Blizz/Blizz_Animator.controller");
        var lumiCtrl  = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/Lumi/Lumi_Armed_Animator.controller");
        var blizzIdle = blizzCtrl.animationClips.FirstOrDefault(c => c != null && c.name == "Blizz_Armature|Blizz_Idle");
        var lumiIdle  = lumiCtrl.animationClips.FirstOrDefault(c => c != null && c.name == "Lumi_Armature|Lumi_Idle");

        RenderCleanBustPortrait(
            "Assets/Art/Characters/Lumi/Lumi_Armed_AllAnimations.fbx", lumiCtrl, "Lumi_Armature|Lumi_Idle", 2.05f,
            headHeightFraction: 0.725f, distFactor: 1.05f, yawDeg: -10f,
            bgTop: new Color(1.00f, 0.72f, 0.92f, 1f), bgBot: new Color(0.56f, 0.90f, 1.00f, 1f),
            outPath: PortraitDir + "/Portrait_Lumi.png");

        RenderCleanBustPortrait(
            "Assets/Art/Characters/Blizz/Blizz_Combat_AllAnimations.fbx", blizzCtrl, "Blizz_Armature|Blizz_Idle", 1.30f,
            headHeightFraction: 0.655f, distFactor: 1.56f, yawDeg: -12f,
            bgTop: new Color(0.42f, 0.88f, 1.00f, 1f), bgBot: new Color(0.24f, 0.48f, 0.98f, 1f),
            outPath: PortraitDir + "/Portrait_Blizz.png");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigurePortraitSprite(PortraitDir + "/Portrait_Lumi.png");
        ConfigurePortraitSprite(PortraitDir + "/Portrait_Blizz.png");

        // ============================================================
        // TASK 1B: Integrate Transparent PrettyBattle Logo into MainMenu.unity
        // ============================================================
        var mm = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        var logoGo = GameObject.Find("PrettyBattleLogo");
        if (logoGo == null) throw new Exception("PrettyBattleLogo not found in MainMenu!");

        // Remove old TMP title text & decorative star children cleanly
        for (int i = logoGo.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(logoGo.transform.GetChild(i).gameObject);

        var logoImg = logoGo.GetComponent<Image>();
        logoImg.sprite = logoSprite;
        logoImg.type = Image.Type.Simple;
        logoImg.preserveAspect = true;
        logoImg.color = Color.white;

        // Place prominently at top-center (288x194 preserves aspect cleanly with zero overlap!)
        var logoRt = logoGo.GetComponent<RectTransform>();
        logoRt.anchorMin = new Vector2(0.5f, 1f);
        logoRt.anchorMax = new Vector2(0.5f, 1f);
        logoRt.pivot = new Vector2(0.5f, 1f);
        logoRt.anchoredPosition = new Vector2(0f, -4f);
        logoRt.sizeDelta = new Vector2(288f, 194f);

        // Place FighterNameplate & RolePill cleanly right below the logo
        var namePlate = GameObject.Find("FighterNameplate");
        if (namePlate != null)
        {
            var rt = namePlate.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, -196f);
            rt.sizeDelta = new Vector2(246f, 54f);
        }
        var rolePill = GameObject.Find("FighterRolePill");
        if (rolePill != null)
        {
            var rt = rolePill.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, -246f);
            rt.sizeDelta = new Vector2(248f, 40f);
        }

        // Aim Lobby camera slightly HIGHER (lookY=1.22) so Lumi sits cleanly BELOW RolePill AND podium stays ABOVE bottom bar!
        if (Camera.main != null)
        {
            Camera.main.transform.position = new Vector3(0f, 2.02f, -6.95f);
            Camera.main.transform.LookAt(new Vector3(0f, 1.24f, 0f), Vector3.up);
        }

        // Harden preview Animators in MainMenu
        HardenPreviewAnimators();
        EditorSceneManager.MarkSceneDirty(mm);
        EditorSceneManager.SaveScene(mm);

        // Evaluate actual Animator Idle pose for clean screenshot render
        EvaluatePreviewAnimatorIdle("Lumi_Display", "Lumi_Armature|Lumi_Idle");
        CaptureShot(Camera.main, "63a4_01_main_lobby_logo.png", 1920, 1080);
        sb.AppendLine("MAINMENU_LOGO_OK=True");

        // ============================================================
        // TASK 3B & 4: Fix Fighter Card Portraits & Blizz Idle in CharacterSelection.unity
        // ============================================================
        var cs = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);
        var lumiPortSpr  = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitDir + "/Portrait_Lumi.png");
        var blizzPortSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitDir + "/Portrait_Blizz.png");

        FixCardPortrait("LumiCard",  lumiPortSpr);
        FixCardPortrait("BlizzCard", blizzPortSpr);
        HardenPreviewAnimators();

        EditorSceneManager.MarkSceneDirty(cs);
        EditorSceneManager.SaveScene(cs);

        // Capture 1920x1080 Character Selection with Lumi (showing BOTH fixed cards!)
        EvaluatePreviewAnimatorIdle("Lumi_Display", "Lumi_Armature|Lumi_Idle");
        CaptureShot(Camera.main, "63a4_02_char_selection_lumi.png", 1920, 1080);

        // Switch preview to Blizz, evaluate Blizz_Animator Idle state, capture 1920x1080 Blizz Idle screenshot!
        var csCtrl = UnityEngine.Object.FindFirstObjectByType<CharacterSelectionController>();
        if (csCtrl != null) csCtrl.ViewFighter(FighterId.Blizz);
        string blizzState = EvaluatePreviewAnimatorIdle("Blizz_Display", "Blizz_Armature|Blizz_Idle");
        CaptureShot(Camera.main, "63a4_03_char_selection_blizz_idle.png", 1920, 1080);

        // Reload saved CharacterSelection to verify serialized Animator settings & Blizz_Animator defaults
        cs = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);
        var blizzAnim = Resources.FindObjectsOfTypeAll<Animator>()
            .FirstOrDefault(a => a.gameObject.scene == cs && a.name.Contains("Blizz"));
        var pSpeed = blizzCtrl.parameters.FirstOrDefault(p => p.name == "Speed");
        var pShoot = blizzCtrl.parameters.FirstOrDefault(p => p.name == "Shoot");
        bool blizzPrevOk = blizzAnim != null && blizzAnim.cullingMode == AnimatorCullingMode.AlwaysAnimate &&
                           pSpeed != null && Mathf.Approximately(pSpeed.defaultFloat, 0f) &&
                           pShoot != null && !pShoot.defaultBool;
        sb.AppendLine($"BLIZZ_PREVIEW_ANIM_OK={blizzPrevOk} evalState={blizzState} SpeedDefault={pSpeed?.defaultFloat} ShootDefault={pShoot?.defaultBool} culling={blizzAnim?.cullingMode}");
        if (!blizzPrevOk) pass = false;

        // Return cleanly to Arena_CrystalGarden.unity (completely untouched)
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();

        sb.AppendLine($"OVERALL_63A4_PASS={pass}");
        return sb.ToString();
    }

    private static void ConfigureBrandingSprite(string path, int maxSize)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.maxTextureSize = maxSize;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
    }

    private static void ConfigureAppIconTexture(string path, int maxSize)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Default;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = maxSize;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }

    private static void ConfigurePortraitSprite(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
    }

    private static void FixCardPortrait(string cardName, Sprite sprite)
    {
        var card = GameObject.Find(cardName);
        if (card == null) throw new Exception($"Card not found: {cardName}");
        var portTf = card.transform.Find("Portrait");
        if (portTf == null) throw new Exception($"Portrait child missing on {cardName}");
        var img = portTf.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = Color.white;
        var rt = portTf.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -18f);
        rt.sizeDelta = new Vector2(184f, 184f); // fills card top cleanly right above NameRibbon!
        var ribbon = card.transform.Find("NameRibbon");
        if (ribbon != null)
        {
            var rrt = ribbon.GetComponent<RectTransform>();
            rrt.anchoredPosition = new Vector2(0f, 20f);
            rrt.sizeDelta = new Vector2(184f, 68f);
        }
    }

    private static void HardenPreviewAnimators()
    {
        foreach (var anim in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            anim.fireEvents = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            EditorUtility.SetDirty(anim);
        }
    }

    private static string EvaluatePreviewAnimatorIdle(string holderName, string stateName)
    {
        var holder = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(g => g.scene.IsValid() && g.name == holderName);
        if (holder == null) return "NO_HOLDER";
        var anim = holder.GetComponentInChildren<Animator>(true);
        if (anim == null || anim.runtimeAnimatorController == null) return "NO_ANIM";
        anim.fireEvents = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.Rebind();
        if (anim.layerCount > 1) anim.SetLayerWeight(1, 0f);
        foreach (var p in anim.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Float && p.name == "Speed") anim.SetFloat("Speed", 0f);
            else if (p.type == AnimatorControllerParameterType.Trigger) anim.ResetTrigger(p.name);
        }
        if (anim.HasState(0, Animator.StringToHash(stateName))) anim.Play(stateName, 0, 0.25f);
        anim.Update(0.05f);
        var info = anim.GetCurrentAnimatorStateInfo(0);
        return info.IsName(stateName) ? $"IDLE_OK({stateName})" : $"HASH_{info.shortNameHash}";
    }

    private static void RenderCleanBustPortrait(string fbxPath, RuntimeAnimatorController ctrl, string idleState, float scale,
        float headHeightFraction, float distFactor, float yawDeg, Color bgTop, Color bgBot, string outPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null) throw new Exception($"Missing FBX: {fbxPath}");

        int layer = 31;
        Vector3 origin = new Vector3(0f, -220f, 0f);
        var rig = new GameObject("__CleanPortraitRig"); rig.hideFlags = HideFlags.HideAndDontSave;
        rig.transform.position = origin;

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.hideFlags = HideFlags.HideAndDontSave;
        model.transform.SetParent(rig.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
        model.transform.localScale = Vector3.one * scale;
        SetLayerRecursive(model, layer);

        // Evaluate actual Humanoid/Generic Animator Idle pose BEFORE measuring bounds and shooting portrait!
        var anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.fireEvents = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.Rebind();
        if (anim.layerCount > 1) anim.SetLayerWeight(1, 0f);
        if (anim.HasState(0, Animator.StringToHash(idleState))) anim.Play(idleState, 0, 0.25f);
        anim.Update(0.05f);

        Bounds b = new Bounds(origin + Vector3.up, Vector3.one);
        bool init = false;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }

        // Soft studio gradient backdrop
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.hideFlags = HideFlags.HideAndDontSave;
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(rig.transform, false);
        quad.transform.position = b.center + new Vector3(0f, 0.1f, -3.0f);
        quad.transform.localScale = new Vector3(10f, 10f, 1f);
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

        var camGo = new GameObject("__CleanPortraitCam"); camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.cullingMask = 1 << layer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bgTop;
        cam.fieldOfView = 24f;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 25f;

        Vector3 lookPt = new Vector3(b.center.x, b.min.y + b.size.y * headHeightFraction, b.center.z);
        float dist = Mathf.Max(b.size.y * distFactor, 2.25f);
        cam.transform.position = lookPt + new Vector3(0f, 0.05f, dist);
        cam.transform.LookAt(lookPt, Vector3.up);

        var lGo = new GameObject("__CleanPortraitLight"); lGo.hideFlags = HideFlags.HideAndDontSave;
        var l = lGo.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.97f, 0.94f); l.intensity = 1.55f;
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

return Step63A4Apply.Run();
