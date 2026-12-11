using System.IO;
using UnityEngine;
using UnityEditor;

var outImg = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b01_prefab_angles.png";
string[] pfs = { "RearPoolRetainingWall", "WallTransition45", "WaterCanalRockyBank", "HangingIvy" };
var texOut = new Texture2D(1600, 900, TextureFormat.RGB24, false);
var stage = new GameObject("__62B01PfStage"); stage.hideFlags = HideFlags.HideAndDontSave;
var lGo = new GameObject("__L"); lGo.hideFlags = HideFlags.HideAndDontSave; lGo.transform.SetParent(stage.transform);
var l = lGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; lGo.transform.eulerAngles = new Vector3(45, -35, 0);

// Top row (y=450): Front-3/4 from -Z looking +Z (so +X is RIGHT, +Z is AWAY from camera, -Z is TOWARD camera)
// Bottom row (y=0): Top-Down (ortho, +Z is UP, +X is RIGHT)
for (int i = 0; i < 4; i++) {
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Environment/CrystalGarden/{pfs[i]}.prefab");
    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, stage.transform);
    Vector3 bp = new Vector3(i * 15f, -260f, 0f);
    inst.transform.position = bp; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;

    // 3/4 view from -Z
    Blit(texOut, i * 400, 450, 400, 450, bp + new Vector3(0.4f, 1.3f, -2.8f), bp + new Vector3(0, 0.4f, 0), false);
    // Top-down (+Z up, +X right)
    Blit(texOut, i * 400, 0, 400, 450, bp + new Vector3(0f, 4.0f, 0f), bp, true);
}
texOut.Apply();
File.WriteAllBytes(outImg, texOut.EncodeToPNG());
Object.DestroyImmediate(texOut); Object.DestroyImmediate(stage);
return "PF_ANGLES_OK";

void Blit(Texture2D dst, int ox, int oy, int w, int h, Vector3 pos, Vector3 look, bool top) {
    var cg = new GameObject("__C"); cg.hideFlags = HideFlags.HideAndDontSave;
    var cam = cg.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.22f, 0.25f, 0.30f, 1f);
    if (top) { cam.orthographic = true; cam.orthographicSize = 1.35f; } else { cam.fieldOfView = 38f; }
    cam.transform.position = pos; cam.transform.LookAt(look, top ? Vector3.forward : Vector3.up);
    var rt = new RenderTexture(w, h, 24); var prev = RenderTexture.active; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var tmp = new Texture2D(w, h, TextureFormat.RGB24, false); tmp.ReadPixels(new Rect(0, 0, w, h), 0, 0); tmp.Apply();
    dst.SetPixels(ox, oy, w, h, tmp.GetPixels());
    cam.targetTexture = null; RenderTexture.active = prev;
    Object.DestroyImmediate(tmp); Object.DestroyImmediate(rt); Object.DestroyImmediate(cg);
}
