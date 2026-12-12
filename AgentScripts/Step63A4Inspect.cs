using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public static class Step63A4Inspect
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Branding/PrettyBattle_Logo_Transparent.png");
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Branding/PrettyBattle_AppIcon_Transparent.png");
        sb.AppendLine($"LOGO={logo?.width}x{logo?.height} fmt={logo?.format}");
        sb.AppendLine($"ICON={icon?.width}x{icon?.height} fmt={icon?.format}");

        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/Blizz/Blizz_Animator.controller");
        foreach (var c in ctrl.animationClips) sb.AppendLine($"BLIZZ_CLIP: {c.name} len={c.length:F2}s loop={c.isLooping}");

        var lctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Characters/Lumi/Lumi_Armed_Animator.controller");
        foreach (var c in lctrl.animationClips) sb.AppendLine($"LUMI_CLIP: {c.name} len={c.length:F2}s loop={c.isLooping}");

        EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);
        foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine($"CS_ANIM: {a.name} ctrl={a.runtimeAnimatorController?.name} avatar={a.avatar?.name} validAvatar={a.avatar?.isValid} fireEvents={a.fireEvents} culling={a.cullingMode}");

        EditorSceneManager.OpenScene("Assets/Scenes/Arena_CrystalGarden.unity", OpenSceneMode.Single);
        return sb.ToString();
    }
}
return Step63A4Inspect.Run();
