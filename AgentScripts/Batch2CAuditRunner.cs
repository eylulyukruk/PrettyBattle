using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

var sb = new StringBuilder();
var scene = SceneManager.GetActiveScene();
sb.AppendLine($"ACTIVE_SCENE={scene.path} isDirty={scene.isDirty}");

long totalTris = 0;
long cgTris = 0;
var root = GameObject.Find("CrystalGardenArena");
foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (!mr.enabled) continue;
    var mf = mr.GetComponent<MeshFilter>();
    if (mf == null || mf.sharedMesh == null) continue;
    long t = mf.sharedMesh.triangles.Length / 3;
    totalTris += t;
    if (root != null && mr.transform.IsChildOf(root.transform)) cgTris += t;
}
sb.AppendLine($"BASELINE_VISIBLE_TRIS_ALL={totalTris} CRYSTAL_GARDEN_TRIS={cgTris}");

if (root != null) {
    sb.AppendLine("=== CRYSTAL_GARDEN_GROUPS ===");
    for (int i = 0; i < root.transform.childCount; i++) {
        var c = root.transform.GetChild(i);
        int rCount = c.GetComponentsInChildren<MeshRenderer>(false).Count(r => r.enabled);
        long gTris = c.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled).Sum(r => {
            var mf = r.GetComponent<MeshFilter>();
            return (mf != null && mf.sharedMesh != null) ? (long)(mf.sharedMesh.triangles.Length / 3) : 0L;
        });
        sb.AppendLine($"  [{i}] {c.name} active={c.gameObject.activeSelf} children={c.childCount} enabledRenderers={rCount} tris={gTris}");
    }

    sb.AppendLine("=== WATER_CANALS_AND_EXTERIOR_OBJECTS ===");
    foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
        string n = t.name;
        if (n.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Canal", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Pool", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Rear", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Terrace", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Pillar", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Gate", StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Perim", StringComparison.OrdinalIgnoreCase) >= 0) {
            var mr = t.GetComponent<MeshRenderer>();
            var col = t.GetComponent<Collider>();
            string bStr = mr != null ? $"mrEn={mr.enabled} c={mr.bounds.center:F2} sz={mr.bounds.size:F2} min={mr.bounds.min:F2} max={mr.bounds.max:F2} mat={(mr.sharedMaterial!=null?mr.sharedMaterial.name:"null")}" : "noMR";
            string cStr = col != null ? $"colEn={col.enabled} colMin={col.bounds.min:F2} colMax={col.bounds.max:F2}" : "noCol";
            sb.AppendLine($"  {t.parent?.name}/{n} active={t.gameObject.activeInHierarchy} pos={t.position:F2} rot={t.eulerAngles:F1} scale={t.lossyScale:F2} | {bStr} | {cStr}");
        }
    }
}

sb.AppendLine("=== GAMEPLAY_AND_CAMERAS ===");
foreach (var go in scene.GetRootGameObjects()) {
    string n = go.name;
    if (n == "CrystalGardenArena" || n == "Arena_Blockout_V2") continue;
    var mr = go.GetComponent<MeshRenderer>();
    string extra = mr != null ? $"boundsMin={mr.bounds.min:F2} max={mr.bounds.max:F2}" : "";
    sb.AppendLine($"  ROOT {n} active={go.activeSelf} pos={go.transform.position:F2} rot={go.transform.eulerAngles:F1} {extra}");
}
foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    sb.AppendLine($"  CAM {cam.name} active={cam.gameObject.activeInHierarchy} pos={cam.transform.position:F2} rot={cam.transform.eulerAngles:F1} fov={cam.fieldOfView} far={cam.farClipPlane}");
}

sb.AppendLine("=== WATER_SHADERS_AND_MATERIALS ===");
foreach (var guid in AssetDatabase.FindAssets("Water")) {
    var p = AssetDatabase.GUIDToAssetPath(guid);
    if (p.EndsWith(".mat") || p.EndsWith(".shader") || p.EndsWith(".shadergraph") || p.EndsWith(".prefab")) {
        var obj = AssetDatabase.LoadMainAssetAtPath(p);
        string info = obj.GetType().Name;
        if (obj is Material m) {
            info += $" shader={(m.shader!=null?m.shader.name:"null")} renderQueue={m.renderQueue}";
        }
        sb.AppendLine($"  {p} ({info})");
    }
}

sb.AppendLine("=== BATCH2C_PREFABS_EXACT ===");
string[] prefabs = {
    "RearWaterfallTemple", "ViaductBridge", "TempleTowerSmall", "AncientPillar",
    "TempleGate", "TempleWall", "StoneWall", "StoneParapet", "StoneBridge",
    "Waterfall", "WaterfallSpillway", "RearPoolRetainingWall",
    "WaterCanalRockyBank", "WaterCanalTile", "MossyRock", "WallInnerCorner", "WallOuterCorner"
};
foreach (var pfName in prefabs) {
    string p = $"Assets/Prefabs/Environment/CrystalGarden/{pfName}.prefab";
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(p);
    if (pf == null) { sb.AppendLine($"  MISSING: {p}"); continue; }
    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
    inst.transform.position = Vector3.zero;
    inst.transform.rotation = Quaternion.identity;
    inst.transform.localScale = Vector3.one;
    var mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
    Bounds b = new Bounds();
    bool hasB = false;
    long tris = 0;
    string mats = "";
    foreach (var mr in mrs) {
        if (!hasB) { b = mr.bounds; hasB = true; } else b.Encapsulate(mr.bounds);
        var mf = mr.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
        if (mr.sharedMaterial != null) mats += mr.sharedMaterial.name + ";";
    }
    var cols = inst.GetComponentsInChildren<Collider>(true);
    sb.AppendLine($"  {pfName}: tris={tris} boundsSize={b.size:F3} min={b.min:F3} max={b.max:F3} colliders={cols.Length} mats={mats}");
    UnityEngine.Object.DestroyImmediate(inst);
}

File.WriteAllText(@"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\batch2c_scene_audit.txt", sb.ToString(), Encoding.UTF8);
return $"OK totalTris={totalTris} cgTris={cgTris} sceneDirty={scene.isDirty}";
