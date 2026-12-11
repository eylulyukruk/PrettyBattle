using System.Text;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class Step63A3Check
{
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var sp in new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/CharacterSelection.unity", "Assets/Scenes/Arena_CrystalGarden.unity" })
        {
            EditorSceneManager.OpenScene(sp, OpenSceneMode.Single);
            sb.AppendLine("=== " + sp + " ===");
            foreach (var anim in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!anim.name.Contains("Blizz")) continue;
                var bse = anim.GetComponent<BlizzShootEvent>();
                var ps = anim.GetComponentInParent<PlayerShooting>(true);
                sb.AppendLine($"  Obj={anim.name} parent={anim.transform.parent?.name} activeSelf={anim.gameObject.activeSelf} ctrl={anim.runtimeAnimatorController?.name} fireEvents={anim.fireEvents} hasBlizzShootEvent={(bse != null)} hasParentShooting={(ps != null)}");
            }
        }
        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        return sb.ToString();
    }
}
return Step63A3Check.Run();
