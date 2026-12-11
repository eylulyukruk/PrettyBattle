using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEditor;

public static class Step62B1Audit
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string AuditPath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b1_audit_report.txt";
    private const string BaselinePath = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74\scratch\62b1_baseline_transforms.txt";

    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine($"SCENE={scene.path} isDirty={scene.isDirty} colorSpace={PlayerSettings.colorSpace}");
        sb.AppendLine($"SHA256_SCENE={Sha256(scene.path)}");
        sb.AppendLine($"SHA256_NAVMESH_CG={Sha256("Assets/Scenes/Arena_CrystalGarden/NavMesh-Ground.asset")}");
        sb.AppendLine($"SHA256_NAVMESH_V2={Sha256("Assets/Scenes/Arena_Blockout_V2/NavMesh-Ground.asset")}");

        // 1. RenderSettings
        sb.AppendLine("\n=== RENDER SETTINGS ===");
        sb.AppendLine($"skybox={(RenderSettings.skybox != null ? RenderSettings.skybox.name + " [" + AssetDatabase.GetAssetPath(RenderSettings.skybox) + "] shader=" + RenderSettings.skybox.shader.name : "NULL")}");
        sb.AppendLine($"sun={(RenderSettings.sun != null ? GetPath(RenderSettings.sun.transform) : "NULL")}");
        sb.AppendLine($"ambientMode={RenderSettings.ambientMode} ambientIntensity={RenderSettings.ambientIntensity}");
        sb.AppendLine($"ambientSky={RenderSettings.ambientSkyColor} ambientEquator={RenderSettings.ambientEquatorColor} ambientGround={RenderSettings.ambientGroundColor} ambientLight={RenderSettings.ambientLight}");
        sb.AppendLine($"reflectionMode={RenderSettings.defaultReflectionMode} reflRes={RenderSettings.defaultReflectionResolution} reflIntensity={RenderSettings.reflectionIntensity} reflBounces={RenderSettings.reflectionBounces}");
        sb.AppendLine($"fog={RenderSettings.fog} fogMode={RenderSettings.fogMode} fogColor={RenderSettings.fogColor} fogDensity={RenderSettings.fogDensity} fogStart={RenderSettings.fogStartDistance} fogEnd={RenderSettings.fogEndDistance}");
        sb.AppendLine($"subtractiveShadowColor={RenderSettings.subtractiveShadowColor}");

        // 2. URP Asset & Renderer
        sb.AppendLine("\n=== URP PIPELINE & QUALITY ===");
        sb.AppendLine($"ActiveQuality={QualitySettings.names[QualitySettings.GetQualityLevel()]} (idx={QualitySettings.GetQualityLevel()})");
        var urp = (GraphicsSettings.currentRenderPipeline ?? QualitySettings.renderPipeline) as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            sb.AppendLine($"URPAsset={urp.name} path={AssetDatabase.GetAssetPath(urp)}");
            sb.AppendLine($"HDR={urp.supportsHDR} MSAA={urp.msaaSampleCount} renderScale={urp.renderScale} depthTex={urp.supportsCameraDepthTexture} opaqueTex={urp.supportsCameraOpaqueTexture}");
            sb.AppendLine($"mainLightShadowRes={urp.mainLightShadowmapResolution} shadowDist={urp.shadowDistance} cascades={urp.shadowCascadeCount} c2={urp.cascade2Split} c3={urp.cascade3Split} c4={urp.cascade4Split}");
            sb.AppendLine($"shadowDepthBias={urp.shadowDepthBias} shadowNormalBias={urp.shadowNormalBias} softShadows={urp.supportsSoftShadows}");
            var so = new SerializedObject(urp);
            var rList = so.FindProperty("m_RendererDataList");
            if (rList != null)
            {
                for (int i = 0; i < rList.arraySize; i++)
                {
                    var rd = rList.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableRendererData;
                    if (rd != null)
                    {
                        sb.AppendLine($"RendererData[{i}]={rd.name} ({AssetDatabase.GetAssetPath(rd)})");
                        foreach (var f in rd.rendererFeatures)
                            sb.AppendLine($"  Feature: {(f != null ? f.name + " [" + f.GetType().Name + "] active=" + f.isActive : "NULL")}");
                    }
                }
            }
        }
        else sb.AppendLine("URPAsset=NULL");

        // 3. Lights, Volumes, ReflectionProbes, Cameras
        sb.AppendLine("\n=== LIGHTS ===");
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine($"Light: {GetPath(l.transform)} active={l.gameObject.activeInHierarchy} enabled={l.enabled} type={l.type} rot={l.transform.eulerAngles:F2} color={l.color} intensity={l.intensity} shadows={l.shadows} strength={l.shadowStrength} bias={l.shadowBias} nBias={l.shadowNormalBias} temp={l.colorTemperature} useTemp={l.useColorTemperature}");

        sb.AppendLine("\n=== VOLUMES ===");
        foreach (var v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine($"Volume: {GetPath(v.transform)} active={v.gameObject.activeInHierarchy} isGlobal={v.isGlobal} weight={v.weight} priority={v.priority} profile={(v.sharedProfile != null ? AssetDatabase.GetAssetPath(v.sharedProfile) : "NULL")}");
            if (v.sharedProfile != null)
                foreach (var c in v.sharedProfile.components)
                    sb.AppendLine($"  Override: {c.GetType().Name} active={c.active}");
        }

        sb.AppendLine("\n=== REFLECTION PROBES ===");
        foreach (var rp in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine($"Probe: {GetPath(rp.transform)} active={rp.gameObject.activeInHierarchy} mode={rp.mode} size={rp.size} res={rp.resolution} intensity={rp.intensity}");

        sb.AppendLine("\n=== CAMERAS ===");
        foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var uacd = cam.GetComponent<UniversalAdditionalCameraData>();
            sb.AppendLine($"Camera: {GetPath(cam.transform)} active={cam.gameObject.activeInHierarchy} clear={cam.clearFlags} bg={cam.backgroundColor} fov={cam.fieldOfView} near={cam.nearClipPlane} far={cam.farClipPlane} hdr={cam.allowHDR} pp={(uacd != null ? uacd.renderPostProcessing.ToString() : "NO_UACD")} aa={(uacd != null ? uacd.antialiasing.ToString() : "N/A")} volMask={(uacd != null ? uacd.volumeLayerMask.value.ToString() : "N/A")}");
        }

        // 4. Water, Waterfall, Crystal & Existing Skybox/Volume Assets
        sb.AppendLine("\n=== EXISTING PROJECT MATERIALS (WATER / CRYSTAL / SKY / VOLUME) ===");
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                p.IndexOf("Crystal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                p.IndexOf("Sky", StringComparison.OrdinalIgnoreCase) >= 0 ||
                p.IndexOf("Fall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                p.IndexOf("Torch", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m != null)
                {
                    string extra = "";
                    if (m.HasProperty("_BaseColor")) extra += $" baseCol={m.GetColor("_BaseColor")}";
                    if (m.HasProperty("_EmissionColor")) extra += $" emissive={m.IsKeywordEnabled("_EMISSION")} emCol={m.GetColor("_EmissionColor")}";
                    if (m.HasProperty("_Smoothness")) extra += $" smooth={m.GetFloat("_Smoothness"):F2}";
                    sb.AppendLine($"Mat: {p} shader={m.shader.name}{extra}");
                }
            }
        }
        sb.AppendLine("\n=== EXISTING VOLUME PROFILES ===");
        foreach (var guid in AssetDatabase.FindAssets("t:VolumeProfile", new[] { "Assets" }))
            sb.AppendLine($"Profile: {AssetDatabase.GUIDToAssetPath(guid)}");

        // 5. Scene Root Summary + CrystalGardenArena Top-Level Children + World Bounds
        sb.AppendLine("\n=== SCENE ROOTS & ARENA GROUPS ===");
        foreach (var r in scene.GetRootGameObjects())
            sb.AppendLine($"Root: {r.name} active={r.activeSelf} children={r.transform.childCount} pos={r.transform.position:F2}");

        var arena = GameObject.Find("CrystalGardenArena");
        if (arena != null)
        {
            sb.AppendLine("\n=== CrystalGardenArena CHILDREN ===");
            Bounds allBounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            foreach (Transform ch in arena.transform)
            {
                int mrs = ch.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled);
                long tris = 0;
                foreach (var mr in ch.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.enabled) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                    if (!hasBounds) { allBounds = mr.bounds; hasBounds = true; }
                    else allBounds.Encapsulate(mr.bounds);
                }
                sb.AppendLine($"  Group: {ch.name} active={ch.gameObject.activeSelf} MRs={mrs} tris={tris}");
            }
            sb.AppendLine($"ARENA_WORLD_BOUNDS: min={allBounds.min:F2} max={allBounds.max:F2} size={allBounds.size:F2}");
        }

        // 6. Full Transform Baseline Snapshot for Strict Preservation Verification
        var baseSb = new StringBuilder();
        int totalObjs = 0;
        foreach (var r in scene.GetRootGameObjects())
        {
            DumpTransforms(r.transform, "", baseSb, ref totalObjs);
        }
        File.WriteAllText(BaselinePath, baseSb.ToString(), Encoding.UTF8);
        sb.AppendLine($"\nBASELINE_OBJECTS_RECORDED={totalObjs}");

        // 7. Capture 3 BEFORE Screenshots
        Shot("62b1_before_elevated.png",      new Vector3(  0.0f, 18.5f, -31.5f), new Vector3( 0.0f, 1.5f,  2.0f), 55f, 1400, 820);
        Shot("62b1_before_blue_spawn.png",    new Vector3(  0.0f,  4.2f, -20.0f), new Vector3( 0.0f, 1.8f,  6.0f), 60f, 1400, 820);
        Shot("62b1_before_perimeter_sky.png", new Vector3(-16.0f,  5.0f, -24.0f), new Vector3(12.0f, 3.0f, 22.0f), 58f, 1400, 820);

        File.WriteAllText(AuditPath, sb.ToString(), Encoding.UTF8);
        return $"AUDIT_62B1_OK objs={totalObjs} isDirty={scene.isDirty}";
    }

    private static void DumpTransforms(Transform t, string prefix, StringBuilder sb, ref int count)
    {
        string p = string.IsNullOrEmpty(prefix) ? t.name : prefix + "/" + t.name;
        count++;
        sb.AppendLine($"{p}|{t.gameObject.activeSelf}|{t.localPosition.x:F4},{t.localPosition.y:F4},{t.localPosition.z:F4}|{t.localRotation.x:F5},{t.localRotation.y:F5},{t.localRotation.z:F5},{t.localRotation.w:F5}|{t.localScale.x:F4},{t.localScale.y:F4},{t.localScale.z:F4}");
        for (int i = 0; i < t.childCount; i++) DumpTransforms(t.GetChild(i), p, sb, ref count);
    }

    private static string GetPath(Transform t)
    {
        var stack = new Stack<string>();
        while (t != null) { stack.Push(t.name); t = t.parent; }
        return string.Join("/", stack);
    }

    private static string Sha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
    }

    private static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        var go = new GameObject("__62B1AuditCam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.2f; c.farClipPlane = 400f;
        c.fieldOfView = fov; c.allowHDR = true;
        var uacd = go.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = true;
        c.transform.position = pos; c.transform.LookAt(look, Vector3.up);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(Dir, file), t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }
}

return Step62B1Audit.Run();
