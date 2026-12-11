using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEditor;

public static class Step63AInspectFontAndModels
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font != null)
        {
            string turk = "ŞşĞğİıÖöÜüÇç";
            sb.Append($"TMP_FONT={font.name} mode={font.atlasPopulationMode} missing=");
            foreach (char c in turk)
            {
                if (!font.HasCharacter(c, true, true)) sb.Append(c);
            }
            sb.AppendLine();
        }
        else sb.AppendLine("TMP_FONT=NULL");

        // Inspect Lumi_Visual and Blizz_Combat_AllAnimations in current Arena_CrystalGarden scene
        var lumi = GameObject.Find("Player_Lumi");
        if (lumi != null)
        {
            var vis = lumi.transform.Find("Lumi_Visual");
            if (vis != null)
            {
                sb.AppendLine($"LUMI_VIS localPos={vis.localPosition:F3} localRot={vis.localEulerAngles:F1} localScale={vis.localScale:F3}");
                var b = CalcBounds(vis.gameObject);
                sb.AppendLine($"LUMI_BOUNDS min={b.min:F3} max={b.max:F3} size={b.size:F3} rootPos={lumi.transform.position:F3}");
                sb.AppendLine($"LUMI_PREFAB={PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(vis.gameObject)}");
            }
        }
        var blizz = GameObject.Find("Player");
        if (blizz == null)
        {
            foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (r.name == "Player") { blizz = r; break; }
        }
        if (blizz != null)
        {
            var vis = blizz.transform.Find("Blizz_Combat_AllAnimations");
            if (vis != null)
            {
                sb.AppendLine($"BLIZZ_VIS localPos={vis.localPosition:F3} localRot={vis.localEulerAngles:F1} localScale={vis.localScale:F3}");
                sb.AppendLine($"BLIZZ_PREFAB={PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(vis.gameObject)}");
                var smr = vis.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr != null)
                    sb.AppendLine($"BLIZZ_SMR mesh={smr.sharedMesh?.name} mat={(smr.sharedMaterial != null ? AssetDatabase.GetAssetPath(smr.sharedMaterial) : "NULL")} localBounds={smr.localBounds.size:F3}");
            }
        }
        return sb.ToString();
    }

    private static Bounds CalcBounds(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        bool init = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }
}
return Step63AInspectFontAndModels.Run();
