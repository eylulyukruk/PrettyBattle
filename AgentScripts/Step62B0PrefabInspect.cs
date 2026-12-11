using System.IO;
using UnityEngine;
using UnityEditor;

var outImg = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b0_prefab_inspect.png";
string[] pfs = { "StoneFloor", "CourtyardMainPath", "StairRailingSloped", "StoneStairs" };
var texOut = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
var stage = new GameObject("__PfStage"); stage.hideFlags = HideFlags.HideAndDontSave;
var lightGo = new GameObject("__PfLight"); lightGo.hideFlags = HideFlags.HideAndDontSave;
lightGo.transform.SetParent(stage.transform);
var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; lightGo.transform.eulerAngles = new Vector3(45, -35, 0);

Vector3[] camOffsets = {
    new Vector3(0f, 3.2f, -2.2f),   // StoneFloor high 3/4
    new Vector3(1.8f, 2.2f, -2.6f), // CourtyardMainPath 3/4
    new Vector3(0f, 1.0f, -3.2f),   // StairRailingSloped direct side (-Z looking +Z)
    new Vector3(2.4f, 2.0f, -2.6f)  // StoneStairs 3/4 (-Z is front)
};
int[,] cells = { {0,500}, {800,500}, {0,0}, {800,0} };

for (int i = 0; i < 4; i++) {
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Environment/CrystalGarden/{pfs[i]}.prefab");
    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, stage.transform);
    Vector3 basePos = new Vector3(i * 20f, -180f, 0f);
    inst.transform.position = basePos;
    inst.transform.rotation = Quaternion.identity;
    inst.transform.localScale = Vector3.one;

    var camGo = new GameObject("__C"); camGo.hideFlags = HideFlags.HideAndDontSave;
    var cam = camGo.AddComponent<Camera>();
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.24f, 0.27f, 0.32f, 1f);
    cam.fieldOfView = 38f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f;
    cam.transform.position = basePos + camOffsets[i];
    cam.transform.LookAt(basePos + new Vector3(0f, 0.45f, 0f), Vector3.up);
    var rt = new RenderTexture(800, 500, 24);
    var prev = RenderTexture.active; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var tmp = new Texture2D(800, 500, TextureFormat.RGB24, false);
    tmp.ReadPixels(new Rect(0, 0, 800, 500), 0, 0); tmp.Apply();
    texOut.SetPixels(cells[i,0], cells[i,1], 800, 500, tmp.GetPixels());
    cam.targetTexture = null; RenderTexture.active = prev;
    Object.DestroyImmediate(tmp); Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
}
texOut.Apply();
File.WriteAllBytes(outImg, texOut.EncodeToPNG());
Object.DestroyImmediate(texOut);
Object.DestroyImmediate(stage);
return "PREFAB_INSPECT_OK";
