using System;
using System.IO;
using System.Linq;
using System.Text;
using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Step63A2Cleanup
{
    private const string ShotDir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";

    public static string Run()
    {
        var sb = new StringBuilder();
        bool pass = true;

        // ============================================================
        // 1. MAIN MENU: Remove ONLY QuitShortcutButton (keep Settings + Settings->Quit!)
        // ============================================================
        var mm = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        var quitShortcut = GameObject.Find("QuitShortcutButton");
        if (quitShortcut != null) UnityEngine.Object.DestroyImmediate(quitShortcut);

        var lobby = UnityEngine.Object.FindFirstObjectByType<MainLobbyController>();
        var settingsBtn = GameObject.Find("SettingsButton");
        var settingsQuit = Resources.FindObjectsOfTypeAll<Button>()
            .FirstOrDefault(b => b.gameObject.scene == mm && b.name == "SettingsQuitButton");

        bool mmOk = lobby != null && GameObject.Find("QuitShortcutButton") == null &&
                    settingsBtn != null && settingsQuit != null &&
                    CheckNoNullRefs(lobby, sb, "MainLobbyController");

        EditorSceneManager.MarkSceneDirty(mm);
        EditorSceneManager.SaveScene(mm);
        CaptureShot(Camera.main, "63a2_01_main_lobby.png", 1920, 1080);
        sb.AppendLine($"MAINMENU_CLEANUP_OK={mmOk} settingsBtn={(settingsBtn != null)} settingsQuit={(settingsQuit != null)} quitShortcutRemoved={(GameObject.Find("QuitShortcutButton") == null)}");
        if (!mmOk) pass = false;

        // ============================================================
        // 2. CHARACTER SELECTION: Remove StartGameDirectButton & HomeButton, align TopXpPill
        // ============================================================
        var cs = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);
        var startDirect = GameObject.Find("StartGameDirectButton");
        if (startDirect != null) UnityEngine.Object.DestroyImmediate(startDirect);

        var homeBtn = GameObject.Find("HomeButton");
        if (homeBtn != null) UnityEngine.Object.DestroyImmediate(homeBtn);

        // Align TopXpPill cleanly to top-right corner (-32px, aligned with right edge of FighterInfoPanel)
        var xpPill = GameObject.Find("TopXpPill");
        if (xpPill != null)
        {
            var rt = xpPill.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-32f, -24f);
        }

        // Extend FighterInfoPanel gently downward slightly or keep exact approved size/position?
        // User rule: "Do not redesign the screens. Preserve all existing visual styles, layout, colors, character previews and backgrounds."
        // So keep FighterInfoPanel and SelectConfirmButton in their exact approved positions!

        var charSel = UnityEngine.Object.FindFirstObjectByType<CharacterSelectionController>();
        var backBtn = GameObject.Find("BackButton");
        var confirmBtn = GameObject.Find("SelectConfirmButton");

        bool csOk = charSel != null &&
                    GameObject.Find("StartGameDirectButton") == null &&
                    GameObject.Find("HomeButton") == null &&
                    backBtn != null && confirmBtn != null &&
                    CheckNoNullRefs(charSel, sb, "CharacterSelectionController");

        EditorSceneManager.MarkSceneDirty(cs);
        EditorSceneManager.SaveScene(cs);
        CaptureShot(Camera.main, "63a2_02_character_selection.png", 1920, 1080);
        sb.AppendLine($"CHARSEL_CLEANUP_OK={csOk} backBtn={(backBtn != null)} confirmBtn={(confirmBtn != null)} homeRemoved={(GameObject.Find("HomeButton") == null)} startRemoved={(GameObject.Find("StartGameDirectButton") == null)}");
        if (!csOk) pass = false;

        // Return cleanly to Arena_CrystalGarden.unity (completely untouched)
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        sb.AppendLine($"OVERALL_63A2_PASS={pass}");
        return sb.ToString();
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

return Step63A2Cleanup.Run();
