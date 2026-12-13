using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using PrettyBattle.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step63BQA
{
    public static string Run()
    {
        var sb = new StringBuilder();
        Scene sc = SceneManager.GetActiveScene();
        sb.AppendLine($"SCENE={sc.path} isDirty={sc.isDirty}");

        // 1. KnockoutHUDController & ResultCharacterShowcase check
        var canvasGo = GameObject.Find("KnockoutHUDCanvas");
        if (canvasGo == null) return "FAIL: KnockoutHUDCanvas missing!";
        var canvas = canvasGo.GetComponent<Canvas>();
        var ctrl = canvasGo.GetComponent<KnockoutHUDController>();
        if (canvas == null || ctrl == null) return "FAIL: Canvas or KnockoutHUDController missing!";

        int nullRefs = 0;
        void Check(string name, UnityEngine.Object obj)
        {
            if (obj == null) { nullRefs++; sb.AppendLine($"MISSING_REF: {name}"); }
        }
        Check("scoreboardRoot", ctrl.scoreboardRoot);
        Check("scoreboardBlueText", ctrl.scoreboardBlueText);
        Check("scoreboardRedText", ctrl.scoreboardRedText);
        Check("scoreboardTimerText", ctrl.scoreboardTimerText);
        Check("scoreboardRoundText", ctrl.scoreboardRoundText);
        Check("centerCrystalImage", ctrl.centerCrystalImage);
        Check("centerCrystalRect", ctrl.centerCrystalRect);
        Check("roundStartRoot", ctrl.roundStartRoot);
        Check("roundStartTitleText", ctrl.roundStartTitleText);
        Check("countdownPillText", ctrl.countdownPillText);
        Check("countdownPillRect", ctrl.countdownPillRect);
        Check("roundResultRoot", ctrl.roundResultRoot);
        Check("roundResultCanvasGroup", ctrl.roundResultCanvasGroup);
        Check("roundResultTitleText", ctrl.roundResultTitleText);
        Check("roundResultSubtitleText", ctrl.roundResultSubtitleText);
        Check("roundResultBlueText", ctrl.roundResultBlueText);
        Check("roundResultRedText", ctrl.roundResultRedText);
        Check("finalResultRoot", ctrl.finalResultRoot);
        Check("finalResultCanvasGroup", ctrl.finalResultCanvasGroup);
        Check("finalBackgroundImage", ctrl.finalBackgroundImage);
        Check("victoryBgSprite", ctrl.victoryBgSprite);
        Check("defeatBgSprite", ctrl.defeatBgSprite);
        Check("finalTitleText", ctrl.finalTitleText);
        Check("finalSubtitleText", ctrl.finalSubtitleText);
        Check("finalBlueText", ctrl.finalBlueText);
        Check("finalRedText", ctrl.finalRedText);
        Check("finalXpDeltaText", ctrl.finalXpDeltaText);
        Check("finalLevelText", ctrl.finalLevelText);
        Check("finalXpBarFill", ctrl.finalXpBarFill);
        Check("finalXpPercentText", ctrl.finalXpPercentText);
        Check("playAgainButton", ctrl.playAgainButton);
        Check("mainMenuButton", ctrl.mainMenuButton);
        Check("characterShowcase", ctrl.characterShowcase);
        Check("goldTitleMaterial", ctrl.goldTitleMaterial);
        Check("pinkTitleMaterial", ctrl.pinkTitleMaterial);
        Check("drawTitleMaterial", ctrl.drawTitleMaterial);

        if (ctrl.characterShowcase != null)
        {
            var sh = ctrl.characterShowcase;
            Check("showcase.showcaseCamera", sh.showcaseCamera);
            Check("showcase.renderTexture", sh.renderTexture);
            Check("showcase.targetDisplay", sh.targetDisplay);
            Check("showcase.turntableRoot", sh.turntableRoot);
            Check("showcase.lumiModel", sh.lumiModel);
            Check("showcase.blizzModel", sh.blizzModel);
            Check("showcase.keyLight", sh.keyLight);
            Check("showcase.fillLight", sh.fillLight);
            Check("showcase.rimLight", sh.rimLight);
            sb.AppendLine($"SHOWCASE_CAM_ENABLED={sh.showcaseCamera.enabled} LAYER={sh.gameObject.layer} RT_ASSIGNED={(sh.targetDisplay.texture == sh.renderTexture)}");

            // Confirm fireEvents=false on preview animators
            foreach (var a in sh.GetComponentsInChildren<Animator>(true))
                sb.AppendLine($"SHOWCASE_ANIM={a.gameObject.name} fireEvents={a.fireEvents} ctrl={(a.runtimeAnimatorController != null ? a.runtimeAnimatorController.name : "NULL")}");
        }

        sb.AppendLine($"CANVAS_MODE={canvas.renderMode} NULL_REFS={nullRefs}");
        sb.AppendLine($"DEFAULT_ACTIVE: sb={ctrl.scoreboardRoot.activeSelf} rs={ctrl.roundStartRoot.activeSelf} rr={ctrl.roundResultRoot.activeSelf} fr={ctrl.finalResultRoot.activeSelf}");

        // 2. Legacy GameHUD disabled check
        var legacy = GameObject.Find("GameHUD");
        if (legacy != null)
        {
            var g = legacy.GetComponent<GameHUD>();
            var sp = legacy.transform.Find("ScorePanel");
            var rp = legacy.transform.Find("ResultPanel");
            sb.AppendLine($"LEGACY_HUD: compEnabled={(g != null && g.enabled)} ScorePanel={(sp != null && sp.gameObject.activeSelf)} ResultPanel={(rp != null && rp.gameObject.activeSelf)}");
        }

        // 3. Main Camera Layer 29 exclusion
        var mainCam = Camera.main;
        bool excludes29 = mainCam != null && (mainCam.cullingMask & (1 << 29)) == 0;
        sb.AppendLine($"MAIN_CAM_EXCLUDES_L29={excludes29}");

        // 4. CrystalGardenArena geometry preservation
        var arena = GameObject.Find("CrystalGardenArena");
        int mrs = 0; long tris = 0;
        if (arena != null)
        {
            foreach (var mr in arena.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    mrs++;
                    tris += mf.sharedMesh.triangles.Length / 3;
                }
            }
        }
        sb.AppendLine($"ARENA_INTEGRITY: activeMRs={mrs} activeTris={tris}");

        // 5. NavMesh SHA-256 check
        string[] navFiles = new[]
        {
            "Assets/NavMesh/Arena_CrystalGarden_NavMesh.asset",
            "Assets/Scenes/Arena_CrystalGarden/NavMesh-CrystalGardenArena.asset"
        };
        foreach (string nf in navFiles)
        {
            if (File.Exists(nf)) sb.AppendLine($"NAVMESH_SHA256[{nf}]={Sha256(nf)}");
        }

        // 6. MatchManager check
        var mm = UnityEngine.Object.FindFirstObjectByType<MatchManager>();
        sb.AppendLine($"MATCH_MANAGER: found={(mm != null)} roundDuration={(mm != null ? mm.roundDuration : -1)} targetWins={MatchManager.TargetRoundWins} lowTime={MatchManager.LowTimeThreshold}");

        // 7. Pure XP formula verification (zero PlayerPrefs mutation!)
        bool xpOk =
            VerifyXp(30, +50, 80, 1, 80) &&
            VerifyXp(80, +50, 130, 2, 30) &&
            VerifyXp(130, -20, 110, 2, 10) &&
            VerifyXp(110, -20, 90, 1, 90) &&
            VerifyXp(10, -20, 0, 1, 0);
        sb.AppendLine($"XP_FORMULA_TESTS_PASS={xpOk} (Victory={GameSessionData.VictoryXpReward}, Defeat={GameSessionData.DefeatXpPenalty}, Default={GameSessionData.InitialDefaultTotalXp})");

        return sb.ToString();
    }

    private static bool VerifyXp(int before, int delta, int expTotal, int expLevel, int expRem)
    {
        int after = Mathf.Max(0, before + delta);
        int lv = (after / GameSessionData.XpPerLevel) + 1;
        int rem = after % GameSessionData.XpPerLevel;
        return after == expTotal && lv == expLevel && rem == expRem;
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }
}
return Step63BQA.Run();
