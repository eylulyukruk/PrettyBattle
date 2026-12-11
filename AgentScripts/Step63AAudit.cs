using System;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step63AAudit
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine($"ACTIVE_SCENE={scene.path}");
        foreach (var name in new[] { "Player", "Player_Lumi", "Main Camera", "GameHUD", "MatchManager", "BlizzLandingMarker" })
        {
            GameObject go = null;
            foreach (var r in scene.GetRootGameObjects()) if (r.name == name) { go = r; break; }
            if (go == null) { sb.AppendLine($"\n=== {name}: NOT FOUND ==="); continue; }
            sb.AppendLine($"\n=== {name} (active={go.activeSelf}, pos={go.transform.position:F2}, rot={go.transform.eulerAngles:F1}) ===");
            foreach (var c in go.GetComponents<Component>())
            {
                if (c == null) { sb.AppendLine("  [NULL_COMP]"); continue; }
                sb.AppendLine($"  Comp: {c.GetType().Name} enabled={(c is Behaviour b ? b.enabled.ToString() : "N/A")}");
                if (c is Health h) sb.AppendLine($"    maxHealth={h.maxHealth} regen={h.enableRegeneration} delay={h.regenerationDelay} rate={h.regenerationRate}");
                if (c is PlayerMovement pm) sb.AppendLine($"    moveSpeed={pm.moveSpeed} rotSpeed={pm.rotationSpeed} jumpH={pm.jumpHeight} cam={(pm.cameraTransform != null ? pm.cameraTransform.name : "NULL")}");
                if (c is PlayerShooting ps) sb.AppendLine($"    fireRate={ps.fireRate} aimDist={ps.aimDistance} maxAmmo={ps.maxAmmo} recharge={ps.ammoRechargeTime} proj={(ps.projectilePrefab != null ? ps.projectilePrefab.name : "NULL")} firePt={(ps.firePoint != null ? ps.firePoint.name : "NULL")} cam={(ps.playerCamera != null ? ps.playerCamera.name : "NULL")}");
                if (c is TeamMember tm) sb.AppendLine($"    teamID={tm.teamID}");
                if (c is BlizzAimController ba) sb.AppendLine($"    BlizzAim: cam={(ba.playerCamera != null ? ba.playerCamera.name : "NULL")} marker={(ba.landingMarker != null ? ba.landingMarker.name : "NULL")} maxRange={ba.maxRange}");
            }
            sb.AppendLine($"  Children ({go.transform.childCount}):");
            foreach (Transform ch in go.transform)
            {
                var anim = ch.GetComponent<Animator>();
                var smrs = ch.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                var mrs = ch.GetComponentsInChildren<MeshRenderer>(true).Length;
                var bse = ch.GetComponent<BlizzShootEvent>();
                var lse = ch.GetComponent<LumiShootEvent>();
                sb.AppendLine($"    - {ch.name} active={ch.gameObject.activeSelf} smrs={smrs} mrs={mrs} anim={(anim != null && anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "none")} blizzEvt={(bse != null)} lumiEvt={(lse != null)}");
            }
        }
        return sb.ToString();
    }
}
return Step63AAudit.Run();
