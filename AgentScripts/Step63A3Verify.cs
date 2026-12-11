using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public static class Step63A3Verify
{
    public static string Run()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var sb = new StringBuilder();
        bool pass = true;

        // 1. Verify Blizz_Animator.controller defaults & preserved Blizz_Shoot clip + FireSnowball event
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/Blizz/Blizz_Animator.controller");
        var pSpeed = ctrl.parameters.FirstOrDefault(p => p.name == "Speed");
        var pShoot = ctrl.parameters.FirstOrDefault(p => p.name == "Shoot");
        bool defaultsOk = pSpeed != null && Mathf.Approximately(pSpeed.defaultFloat, 0f) && pShoot != null && !pShoot.defaultBool;

        var shootClip = ctrl.animationClips.FirstOrDefault(c => c != null && c.name == "Blizz_Armature|Blizz_Shoot");
        int fireEventsCount = shootClip != null ? AnimationUtility.GetAnimationEvents(shootClip).Count(e => e.functionName == "FireSnowball") : 0;
        sb.AppendLine($"ANIM_DEFAULTS_OK={defaultsOk} (Speed={pSpeed?.defaultFloat}, Shoot={pShoot?.defaultBool})");
        sb.AppendLine($"SHOOT_CLIP_FOUND={(shootClip != null)} FIRESNOWBALL_EVENT_COUNT={fireEventsCount}");
        if (!defaultsOk || shootClip == null || fireEventsCount != 1) pass = false;

        // 2. Verify Gameplay Blizz in Arena_CrystalGarden has exact 1 BlizzShootEvent, fireEvents=True, PlayerShooting intact
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        var blizzRoot = sc.GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
        var blizzVis = blizzRoot?.transform.Find("Blizz_Combat_AllAnimations");
        var blizzAnim = blizzVis?.GetComponent<Animator>();
        var receivers = blizzRoot != null ? blizzRoot.GetComponentsInChildren<BlizzShootEvent>(true).Length : 0;
        var ps = blizzRoot?.GetComponent<PlayerShooting>();
        bool gameplayOk = blizzAnim != null && blizzAnim.fireEvents && receivers == 1 && ps != null && ps.maxAmmo == 4 && Mathf.Approximately(ps.ammoRechargeTime, 2f) && ps.projectilePrefab != null && ps.projectilePrefab.name == "Blizz_Snowball";
        sb.AppendLine($"GAMEPLAY_BLIZZ_OK={gameplayOk} receivers={receivers} fireEvents={blizzAnim?.fireEvents} maxAmmo={ps?.maxAmmo} proj={ps?.projectilePrefab?.name}");
        if (!gameplayOk) pass = false;

        sb.AppendLine($"COMPILATION_FAILED={EditorUtility.scriptCompilationFailed}");
        if (EditorUtility.scriptCompilationFailed) pass = false;

        sb.AppendLine($"OVERALL_63A3_PASS={pass}");
        return sb.ToString();
    }
}
return Step63A3Verify.Run();
