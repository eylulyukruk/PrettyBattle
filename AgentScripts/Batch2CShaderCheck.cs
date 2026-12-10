using System;
using System.Text;
using UnityEngine;
using UnityEditor;

var sb = new StringBuilder();
string[] matPaths = {
    "Assets/Art/Environment/CrystalGarden/Materials/M_CG_Water_Turquoise.mat",
    "Assets/RPG Tiny Fantasy Forest PBR/Material/Special/Water_Fall.mat",
    "Assets/RPG Tiny Fantasy Forest PBR/Material/Special/Water_River.mat",
    "Assets/RPG Tiny Fantasy Forest PBR/Material/Special/Water_Ocean.mat"
};
foreach (var p in matPaths) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(p);
    if (m == null) { sb.AppendLine($"MISSING: {p}"); continue; }
    var sh = m.shader;
    bool err = sh == null || sh.name.Contains("Error") || !sh.isSupported;
    sb.AppendLine($"MAT {p} | shader={sh?.name} isSupported={sh?.isSupported} isError={err} queue={m.renderQueue}");
    if (sh != null) {
        int pc = sh.GetPropertyCount();
        var props = new StringBuilder();
        for (int i = 0; i < pc && i < 20; i++) {
            props.Append($"{sh.GetPropertyName(i)}({sh.GetPropertyType(i)}), ");
        }
        sb.AppendLine($"  props({pc}): {props}");
    }
}
var wf01 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPG Tiny Fantasy Forest PBR/Prefab/RiverRoadLakeFall/Waterfall01.prefab");
if (wf01 != null) {
    var inst = (GameObject)PrefabUtility.InstantiatePrefab(wf01);
    var mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
    sb.AppendLine($"Waterfall01.prefab renderers={mrs.Length}");
    foreach (var mr in mrs) {
        var mf = mr.GetComponent<MeshFilter>();
        int tris = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.triangles.Length / 3 : 0;
        sb.AppendLine($"  child={mr.name} tris={tris} size={mr.bounds.size:F2} min={mr.bounds.min:F2} max={mr.bounds.max:F2} mat={mr.sharedMaterial?.name} shader={mr.sharedMaterial?.shader?.name}");
    }
    UnityEngine.Object.DestroyImmediate(inst);
}
var curbs = GameObject.Find("OuterCanalCurbs");
if (curbs != null) {
    sb.AppendLine($"OuterCanalCurbs children={curbs.transform.childCount}");
    for (int i = 0; i < curbs.transform.childCount; i++) {
        var c = curbs.transform.GetChild(i);
        var mr = c.GetComponent<MeshRenderer>();
        sb.AppendLine($"  {c.name} pos={c.position:F2} rot={c.eulerAngles:F1} sz={(mr!=null?mr.bounds.size.ToString("F2"):"noMR")} min={(mr!=null?mr.bounds.min.ToString("F2"):"")} max={(mr!=null?mr.bounds.max.ToString("F2"):"")}");
    }
}
return sb.ToString();
