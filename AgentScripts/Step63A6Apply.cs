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

public static class Step63A6Apply
{
    private const string ShotDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string CustomDir = "Assets/UI/CrystalGardenUI/Portraits/Custom";
    private const string LumiPath  = CustomDir + "/lumi.png";
    private const string BlizzPath = CustomDir + "/blizz.png";
    private const string NyxPath   = CustomDir + "/nyx.png";

    public static string Run()
    {
        var sb = new StringBuilder();
        bool pass = true;

        // ============================================================
        // 1. Configure Exact Custom Portrait PNGs as High-Quality UI Sprites
        //    (Preserving original pastel backgrounds, resolution & aspect ratio!)
        // ============================================================
        ImportCustomPortrait(LumiPath);
        ImportCustomPortrait(BlizzPath);
        ImportCustomPortrait(NyxPath);

        var lumiSpr  = AssetDatabase.LoadAssetAtPath<Sprite>(LumiPath);
        var blizzSpr = AssetDatabase.LoadAssetAtPath<Sprite>(BlizzPath);
        var nyxSpr   = AssetDatabase.LoadAssetAtPath<Sprite>(NyxPath);
        if (lumiSpr == null || blizzSpr == null || nyxSpr == null)
            throw new Exception($"Custom portrait Sprite load failed! lumi={lumiSpr != null} blizz={blizzSpr != null} nyx={nyxSpr != null}");

        sb.AppendLine($"CUSTOM_SPRITES_OK=True lumi={lumiSpr.texture.width}x{lumiSpr.texture.height} blizz={blizzSpr.texture.width}x{blizzSpr.texture.height} nyx={nyxSpr.texture.width}x{nyxSpr.texture.height}");

        // ============================================================
        // 2. MAIN MENU: English UI Conversion (Preserve Logo, Layout, Skybox & Flow!)
        // ============================================================
        var mm = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

        var rolePillGo = GameObject.Find("FighterRolePill");
        if (rolePillGo != null)
        {
            var rRt = rolePillGo.GetComponent<RectTransform>();
            rRt.sizeDelta = new Vector2(280f, 42f);
        }
        var roleTmp = SetTmp("FighterRolePill/FighterRole", "SHARPSHOOTER");
        if (roleTmp != null)
        {
            roleTmp.fontSize = 19.5f;
            roleTmp.GetComponent<RectTransform>().anchoredPosition = new Vector2(18f, 2f);
        }
        SetTmp("FightersButton/Label", "FIGHTERS");
        SetTmp("GameModeBar/ModeHeader", "GAME MODE");
        SetTmp("KnockoutModeButton/Label", "Knockout");
        SetTmp("GemCollectionButton/GemTitle", "Gem Collection");
        var gemSoon = SetTmp("GemCollectionButton/GemSoon", "COMING SOON");
        if (gemSoon != null)
        {
            gemSoon.fontSize = 21f;
            var rt = gemSoon.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(240f, 36f);
        }
        SetTmp("StartBattleButton/Label", "BATTLE!");

        // Settings Modal (inactive in hierarchy — find via Resources!)
        var mmTmps = Resources.FindObjectsOfTypeAll<TMP_Text>().Where(t => t.gameObject.scene == mm).ToList();
        SetTmpInList(mmTmps, "SettingsTitle", "SETTINGS");
        SetTmpInList(mmTmps, "VolLabel", "MASTER VOLUME");
        SetTmpInList(mmTmps, "FsLabel", "FULLSCREEN");
        var quitBtnGo = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.scene == mm && g.name == "SettingsQuitButton");
        if (quitBtnGo != null) { var t = quitBtnGo.GetComponentInChildren<TMP_Text>(true); if (t != null) t.text = "QUIT GAME"; }
        var closeBtnGo = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.scene == mm && g.name == "CloseSettingsButton");
        if (closeBtnGo != null) { var t = closeBtnGo.GetComponentInChildren<TMP_Text>(true); if (t != null) t.text = "CLOSE"; }

        // Verify zero Turkish strings remain in MainMenu
        var mmTurkish = FindRemainingTurkish(mm);
        sb.AppendLine($"MAINMENU_ENGLISH_OK={(mmTurkish.Length == 0)} remaining={mmTurkish}");
        if (mmTurkish.Length > 0) pass = false;

        // Verify Logo unchanged & Settings-only top-right
        var logoImg = GameObject.Find("PrettyBattleLogo")?.GetComponent<Image>();
        bool logoPreserved = logoImg != null && logoImg.sprite != null && AssetDatabase.GetAssetPath(logoImg.sprite).EndsWith("PrettyBattle_Logo_Transparent.png");
        bool topRightClean = GameObject.Find("SettingsButton") != null && GameObject.Find("QuitShortcutButton") == null;
        sb.AppendLine($"MAINMENU_LOGO_PRESERVED={logoPreserved} TOP_RIGHT_SETTINGS_ONLY={topRightClean}");
        if (!logoPreserved || !topRightClean) pass = false;

        EditorSceneManager.MarkSceneDirty(mm);
        EditorSceneManager.SaveScene(mm);

        // Capture 1920x1080 & 1280x720 Main Lobby + Settings Modal!
        EvaluateIdle("Lumi_Display", "Lumi_Armature|Lumi_Idle");
        CaptureShot(Camera.main, "63a6_01_main_lobby_english_1920x1080.png", 1920, 1080);
        CaptureShot(Camera.main, "63a6_01b_main_lobby_english_1280x720.png", 1280, 720);

        var settingsOv = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.scene == mm && g.name == "SettingsOverlay");
        if (settingsOv != null)
        {
            settingsOv.SetActive(true);
            CaptureShot(Camera.main, "63a6_05_settings_english.png", 1920, 1080);
            settingsOv.SetActive(false);
        }

        // ============================================================
        // 3. CHARACTER SELECTION: Custom Lumi/Blizz Portraits, Nyx Locked Card & English UI
        // ============================================================
        var cs = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);

        // 3A. Assign Custom Portraits cleanly (square 184x184 aligned flush to NameRibbon, preserveAspect=True!)
        AssignCardPortrait("LumiCard",  lumiSpr,  Color.white);
        AssignCardPortrait("BlizzCard", blizzSpr, Color.white);

        // 3B. Upgrade 3rd Locked Card to NYX (Visual Coming Soon Preview ONLY — non-selectable!)
        var nyxCard = GameObject.Find("ComingSoonCard");
        if (nyxCard == null) throw new Exception("ComingSoonCard not found!");
        var nyxBtn = nyxCard.GetComponent<Button>();
        nyxBtn.interactable = false;

        var nyxPortTf = nyxCard.transform.Find("LockedPortrait");
        if (nyxPortTf != null)
        {
            var img = nyxPortTf.GetComponent<Image>();
            img.sprite = nyxSpr;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            // Subtle dark/desaturated overlay tint so Nyx clearly reads as unavailable while eyes/hood stay vivid!
            img.color = new Color(0.64f, 0.62f, 0.76f, 1f);
            var rt = nyxPortTf.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -18f);
            rt.sizeDelta = new Vector2(184f, 184f);
        }

        // Move LockIcon to a crisp small dark badge at top-right of Nyx's card (never covers Nyx's face/eyes!)
        var lockTf = nyxCard.transform.Find("LockIcon");
        if (lockTf != null)
        {
            var lockBadgeTf = nyxCard.transform.Find("NyxLockBadge");
            if (lockBadgeTf == null)
            {
                var bgGo = new GameObject("NyxLockBadge"); bgGo.layer = 5;
                bgGo.transform.SetParent(nyxCard.transform, false);
                var bRt = bgGo.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 1f); bRt.anchorMax = new Vector2(1f, 1f); bRt.pivot = new Vector2(0.5f, 0.5f);
                bRt.anchoredPosition = new Vector2(-16f, -16f);
                bRt.sizeDelta = new Vector2(46f, 46f);
                var bImg = bgGo.AddComponent<Image>();
                bImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/CrystalGardenUI/Sprites/UI_CircleGlossy.png");
                bImg.color = new Color(0.24f, 0.22f, 0.48f, 1f);
                lockBadgeTf = bgGo.transform;
            }
            lockTf.SetParent(lockBadgeTf, false);
            var lRt = lockTf.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.5f, 0.5f); lRt.anchorMax = new Vector2(0.5f, 0.5f); lRt.pivot = new Vector2(0.5f, 0.5f);
            lRt.anchoredPosition = new Vector2(0f, 1f);
            lRt.sizeDelta = new Vector2(24f, 24f);
            lockTf.GetComponent<Image>().color = Color.white;
            lockBadgeTf.SetAsLastSibling();
        }

        // Set NYX nameplate cleanly below portrait (matching Lumi/Blizz style!) & COMING SOON golden pill
        var nyxNameTf = nyxCard.transform.Find("UnknownLabel");
        if (nyxNameTf != null)
        {
            var tmp = nyxNameTf.GetComponent<TMP_Text>();
            tmp.text = "NYX";
            tmp.fontSize = 28f;
            var rt = nyxNameTf.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, 76f);
            rt.sizeDelta = new Vector2(180f, 38f);
        }

        var soonPillTf = nyxCard.transform.Find("SoonPill");
        if (soonPillTf != null)
        {
            var pRt = soonPillTf.GetComponent<RectTransform>();
            pRt.anchoredPosition = new Vector2(0f, 20f);
            pRt.sizeDelta = new Vector2(180f, 48f);
            var st = soonPillTf.GetComponentInChildren<TMP_Text>(true);
            if (st != null)
            {
                st.text = "COMING SOON";
                st.fontSize = 15.5f;
            }
        }

        // 3C. English UI Labels in CharacterSelection
        SetTmp("HeaderBar/HeaderTitle", "FIGHTERS");
        SetTmp("HeaderBar/FighterCount", "2 / 3 FIGHTERS");
        SetTmp("SelectConfirmButton/Label", "SELECTED");

        SetTmp("FighterInfoPanel/HeaderAccent/InfoFighterName", "LUMI");
        SetTmp("FighterInfoPanel/HeaderAccent/InfoFighterRole", "SHARPSHOOTER");
        SetTmp("FighterInfoPanel/InfoDescription", "A precise ranged fighter who fires fast energy projectiles.");

        SetTmp("FighterInfoPanel/StatHealth/Label", "HEALTH");
        SetTmp("FighterInfoPanel/StatHealth/Value", "100");
        SetTmp("FighterInfoPanel/StatDamage/Label", "DAMAGE");
        SetTmp("FighterInfoPanel/StatDamage/Value", "25");
        SetTmp("FighterInfoPanel/StatAmmo/Label", "AMMO CAPACITY");
        SetTmp("FighterInfoPanel/StatAmmo/Value", "6");
        SetTmp("FighterInfoPanel/StatReload/Label", "RELOAD TIME");
        SetTmp("FighterInfoPanel/StatReload/Value", "1.5 s");
        SetTmp("FighterInfoPanel/StatRange/Label", "RANGE");
        SetTmp("FighterInfoPanel/StatRange/RangeLabel", "Long");

        SetTmp("FighterInfoPanel/AttackHeader", "ATTACK");
        SetTmp("FighterInfoPanel/AttackCard/AttackName", "ENERGY BOLT");
        SetTmp("FighterInfoPanel/AttackCard/AttackDesc", "Fires a fast energy projectile that deals 25 damage on hit.");

        // Verify portrait bindings, Nyx locked state & zero Turkish text
        bool portraitsBound =
            GameObject.Find("LumiCard/Portrait")?.GetComponent<Image>()?.sprite == lumiSpr &&
            GameObject.Find("BlizzCard/Portrait")?.GetComponent<Image>()?.sprite == blizzSpr &&
            GameObject.Find("ComingSoonCard/LockedPortrait")?.GetComponent<Image>()?.sprite == nyxSpr;
        bool nyxLocked = nyxBtn != null && !nyxBtn.interactable && Enum.GetNames(typeof(FighterId)).Length == 2;
        bool csNavClean = GameObject.Find("BackButton") != null && GameObject.Find("HomeButton") == null && GameObject.Find("StartGameDirectButton") == null;
        var csTurkish = FindRemainingTurkish(cs);

        sb.AppendLine($"PORTRAITS_BOUND={portraitsBound} NYX_LOCKED={nyxLocked} CS_NAV_CLEAN={csNavClean}");
        sb.AppendLine($"CHARSEL_ENGLISH_OK={(csTurkish.Length == 0)} remaining={csTurkish}");
        if (!portraitsBound || !nyxLocked || !csNavClean || csTurkish.Length > 0) pass = false;

        EditorSceneManager.MarkSceneDirty(cs);
        EditorSceneManager.SaveScene(cs);

        // Capture Required Character Selection Screenshots (1920x1080 + 1280x720 + Cards Close-Up!)
        EvaluateIdle("Lumi_Display", "Lumi_Armature|Lumi_Idle");
        CaptureShot(Camera.main, "63a6_02_fighter_selection_lumi_1920x1080.png", 1920, 1080);
        CaptureShot(Camera.main, "63a6_02b_fighter_selection_lumi_1280x720.png", 1280, 720);

        // Crop crisp close-up of the left roster tray (Lumi, Blizz & locked Nyx cards together!)
        CropFromFile("63a6_02_fighter_selection_lumi_1920x1080.png", "63a6_04_cards_closeup.png", 16, 105, 535, 815);

        // Switch preview to Blizz (runtime English refresh!) and capture Blizz selected screenshot!
        var csCtrl = UnityEngine.Object.FindFirstObjectByType<CharacterSelectionController>();
        if (csCtrl != null) csCtrl.ViewFighter(FighterId.Blizz);
        EvaluateIdle("Blizz_Display", "Blizz_Armature|Blizz_Idle");
        CaptureShot(Camera.main, "63a6_03_fighter_selection_blizz_1920x1080.png", 1920, 1080);

        // Reload clean Arena_CrystalGarden.unity (100% untouched!)
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();

        sb.AppendLine($"OVERALL_63A6_PASS={pass}");
        return sb.ToString();
    }

    private static void ImportCustomPortrait(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            imp = AssetImporter.GetAtPath(path) as TextureImporter;
        }
        if (imp == null) throw new Exception($"TextureImporter missing for {path}");
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.alphaIsTransparency = true;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
    }

    private static void AssignCardPortrait(string cardName, Sprite spr, Color tint)
    {
        var card = GameObject.Find(cardName);
        if (card == null) throw new Exception($"Card not found: {cardName}");
        var portTf = card.transform.Find("Portrait");
        if (portTf == null) throw new Exception($"Portrait missing on {cardName}");
        var img = portTf.GetComponent<Image>();
        img.sprite = spr;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = tint;
        var rt = portTf.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -18f);
        rt.sizeDelta = new Vector2(184f, 184f);
    }

    private static TMP_Text SetTmp(string path, string val)
    {
        var go = GameObject.Find(path);
        if (go == null)
        {
            // fallback search by child path
            var parts = path.Split('/');
            var parent = GameObject.Find(parts[0]);
            if (parent != null && parts.Length > 1)
            {
                Transform t = parent.transform;
                for (int i = 1; i < parts.Length && t != null; i++) t = t.Find(parts[i]);
                if (t != null) go = t.gameObject;
            }
        }
        if (go == null) throw new Exception($"TMP object not found: {path}");
        var tmp = go.GetComponent<TMP_Text>();
        if (tmp == null) throw new Exception($"TMP_Text component missing on: {path}");
        tmp.text = val;
        EditorUtility.SetDirty(tmp);
        return tmp;
    }

    private static void SetTmpInList(System.Collections.Generic.List<TMP_Text> list, string name, string val)
    {
        var t = list.FirstOrDefault(x => x.name == name);
        if (t != null) { t.text = val; EditorUtility.SetDirty(t); }
    }

    private static string FindRemainingTurkish(Scene sc)
    {
        string[] banned = { "SAVAŞ", "OYUN MODU", "YAKINDA", "SEÇ", "Sağlık", "Hasar", "Mermi", "Doldurma", "Menzil", "Saldırı", "Keskin", "Ayarlar", "AYARLAR", "OYUNDAN", "KAPAT", "Tam Ekran", "Ses Seviyesi", "Uzun", "Enerji", "Kar Topu", "Alan" };
        var hits = new System.Collections.Generic.List<string>();
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (t.gameObject.scene != sc) continue;
            foreach (var b in banned)
                if (!string.IsNullOrEmpty(t.text) && t.text.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0)
                    hits.Add($"{t.name}='{t.text}'");
        }
        return string.Join("; ", hits);
    }

    private static void EvaluateIdle(string holderName, string stateName)
    {
        var holder = Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.scene.IsValid() && g.name == holderName);
        if (holder == null) return;
        var anim = holder.GetComponentInChildren<Animator>(true);
        if (anim == null || anim.runtimeAnimatorController == null) return;
        anim.fireEvents = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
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

    private static void CropFromFile(string srcName, string dstName, int x, int yFromTop, int cropW, int cropH)
    {
        var bytes = File.ReadAllBytes(Path.Combine(ShotDir, srcName));
        var src = new Texture2D(2, 2, TextureFormat.RGB24, false);
        src.LoadImage(bytes);
        int yFromBot = Mathf.Clamp(src.height - yFromTop - cropH, 0, src.height - 1);
        cropW = Mathf.Min(cropW, src.width - x);
        cropH = Mathf.Min(cropH, src.height - yFromBot);
        var dst = new Texture2D(cropW, cropH, TextureFormat.RGB24, false);
        dst.SetPixels(src.GetPixels(x, yFromBot, cropW, cropH));
        dst.Apply();
        File.WriteAllBytes(Path.Combine(ShotDir, dstName), dst.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(src);
        UnityEngine.Object.DestroyImmediate(dst);
    }
}

return Step63A6Apply.Run();
