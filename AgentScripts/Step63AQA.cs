using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using PrettyBattle.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Step63AQA
{
    private const string ReportPath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\63a_qa_report.txt";
    private const string ExpectedCgNav = "3AAB78E3B23E8771018B378D0BF5BDA95647221206554D4CFBFA65D7023BE725";
    private const string ExpectedV2Nav = "F57A3B7E9E16B64B7997B2704C5133CC5AD175AA533210BCDB759E97E760E7F9";

    public static string Run()
    {
        var sb = new StringBuilder();
        bool pass = true;

        // 1. Build Settings Check
        var bs = EditorBuildSettings.scenes;
        bool buildOk = bs.Length >= 3 &&
            bs[0].enabled && bs[0].path == "Assets/Scenes/MainMenu.unity" &&
            bs[1].enabled && bs[1].path == "Assets/Scenes/CharacterSelection.unity" &&
            bs[2].enabled && bs[2].path == "Assets/Scenes/Arena_CrystalGarden.unity";
        sb.AppendLine($"BUILD_SETTINGS_OK={buildOk} count={bs.Length}");
        for (int i = 0; i < bs.Length; i++) sb.AppendLine($"  [{i}] enabled={bs[i].enabled} path={bs[i].path}");
        if (!buildOk) pass = false;

        // 2. MainMenu Scene Wiring Check
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        var lobby = UnityEngine.Object.FindFirstObjectByType<MainLobbyController>();
        bool lobbyOk = lobby != null && CheckAllSerializedRefsNonNull(lobby, sb, "MainLobbyController");
        var gemBtn = GameObject.Find("GemCollectionButton")?.GetComponent<Button>();
        bool gemDisabled = gemBtn != null && !gemBtn.interactable;
        sb.AppendLine($"MAINMENU_WIRING_OK={lobbyOk} GEM_DISABLED={gemDisabled}");
        if (!lobbyOk || !gemDisabled) pass = false;

        // 3. CharacterSelection Scene Wiring Check
        EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);
        var charSel = UnityEngine.Object.FindFirstObjectByType<CharacterSelectionController>();
        bool charSelOk = charSel != null && CheckAllSerializedRefsNonNull(charSel, sb, "CharacterSelectionController");
        var soonBtn = GameObject.Find("ComingSoonCard")?.GetComponent<Button>();
        bool soonDisabled = soonBtn != null && !soonBtn.interactable;
        sb.AppendLine($"CHARSEL_WIRING_OK={charSelOk} COMINGSOON_DISABLED={soonDisabled}");
        if (!charSelOk || !soonDisabled) pass = false;

        // 4. Arena_CrystalGarden Preservation & Bootstrap Check (leave Arena_CrystalGarden open cleanly!)
        var cgScene = EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        var applier = UnityEngine.Object.FindFirstObjectByType<FighterSelectionApplier>();
        bool applierOk = applier != null && CheckAllSerializedRefsNonNull(applier, sb, "FighterSelectionApplier");

        var arena = GameObject.Find("CrystalGardenArena");
        long cgTris = 0; int cgMR = 0;
        foreach (var mr in arena.GetComponentsInChildren<MeshRenderer>(false))
        {
            if (!mr.enabled) continue;
            cgMR++;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) cgTris += mf.sharedMesh.triangles.Length / 3;
        }
        bool cgPreserved = cgTris == 2636206 && cgMR == 298 &&
            RenderSettings.skybox != null && RenderSettings.skybox.shader.name == "CrystalGarden/URP/StylizedDaytimeSky";

        string hCg = Sha256("Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset");
        string hV2 = Sha256("Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset");
        bool navOk = hCg == ExpectedCgNav && hV2 == ExpectedV2Nav;

        // Verify both players have required gameplay components
        var roots = cgScene.GetRootGameObjects();
        var lumi = roots.FirstOrDefault(g => g.name == "Player_Lumi");
        var blizz = roots.FirstOrDefault(g => g.name == "Player");
        bool lumiCompsOk = HasCorePlayerComps(lumi);
        bool blizzCompsOk = HasCorePlayerComps(blizz) && blizz.GetComponent<BlizzAimController>() != null;

        sb.AppendLine($"APPLIER_OK={applierOk} CG_PRESERVED={cgPreserved} (tris={cgTris}, MRs={cgMR})");
        sb.AppendLine($"NAVMESH_CG_UNCHANGED={hCg == ExpectedCgNav} NAVMESH_V2_UNCHANGED={hV2 == ExpectedV2Nav}");
        sb.AppendLine($"LUMI_PLAYABLE_COMPS_OK={lumiCompsOk} BLIZZ_PLAYABLE_COMPS_OK={blizzCompsOk}");
        sb.AppendLine($"ACTIVE_SCENE_AFTER_QA={cgScene.path} isDirty={cgScene.isDirty}");

        if (!applierOk || !cgPreserved || !navOk || !lumiCompsOk || !blizzCompsOk) pass = false;
        sb.AppendLine($"OVERALL_STEP63A_QA_PASS={pass}");
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        return $"QA_63A_DONE pass={pass} buildOk={buildOk} lobbyOk={lobbyOk} charSelOk={charSelOk} applierOk={applierOk} cgPreserved={cgPreserved}";
    }

    private static bool HasCorePlayerComps(GameObject go)
    {
        if (go == null) return false;
        return go.GetComponent<CharacterController>() != null &&
               go.GetComponent<PlayerMovement>() != null &&
               go.GetComponent<PlayerShooting>() != null &&
               go.GetComponent<TeamMember>() != null &&
               go.GetComponent<Health>() != null &&
               go.GetComponent<PlayerAnimationController>() != null;
    }

    private static bool CheckAllSerializedRefsNonNull(MonoBehaviour mb, StringBuilder sb, string tag)
    {
        bool ok = true;
        var so = new SerializedObject(mb);
        var it = so.GetIterator();
        bool enterChildren = true;
        while (it.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (it.propertyType == SerializedPropertyType.ObjectReference && it.name != "m_Script")
            {
                if (it.objectReferenceValue == null)
                {
                    sb.AppendLine($"NULL_REF [{tag}]: {it.name}");
                    ok = false;
                }
            }
        }
        return ok;
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }
}

return Step63AQA.Run();
