using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;

public static class Step62B1AtmosphereBuilder
{
    private const string Dir = @"C:\Users\eylyk\.gemini\antigravity\brain\20d3316c-ce5a-47a5-9907-a757ee852e74";
    private const string AtmoDir = "Assets/Art/Environment/CrystalGarden/Atmosphere";
    private const string SkyMatPath = AtmoDir + "/M_CG_StylizedDaytimeSky.mat";
    private const string VolProfilePath = AtmoDir + "/VP_CrystalGarden_Daytime.asset";

    public static string Apply(bool captureCleanBefore = true)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 0. Optional clean BEFORE shots before applying atmosphere (only if still on Default-Skybox)
        if (captureCleanBefore && (RenderSettings.skybox == null || RenderSettings.skybox.name == "Default-Skybox"))
        {
            Shot("62b1_before_perimeter_sky.png", new Vector3(-4.0f, 3.8f, -6.0f), new Vector3(20.0f, 6.2f, 9.0f), 60f, 1400, 820);
            ShotEuler("62b1_before_tps_gamecam.png", new Vector3(1.40f, 5.79f, -21.70f), new Vector3(20.0f, 0.0f, 0.0f), 60f, 1400, 820);
        }

        // 1. Verify & build Skybox material
        var skyShader = Shader.Find("CrystalGarden/URP/StylizedDaytimeSky");
        if (skyShader == null || !skyShader.isSupported)
            throw new Exception("Shader CrystalGarden/URP/StylizedDaytimeSky failed to compile or is unsupported!");

        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
        if (skyMat == null)
        {
            skyMat = new Material(skyShader);
            AssetDatabase.CreateAsset(skyMat, SkyMatPath);
        }
        else
        {
            skyMat.shader = skyShader;
        }

        skyMat.SetColor("_ZenithColor",       new Color(0.16f, 0.50f, 0.94f, 1f));
        skyMat.SetColor("_MidSkyColor",       new Color(0.36f, 0.74f, 0.98f, 1f));
        skyMat.SetColor("_HorizonColor",      new Color(0.76f, 0.90f, 0.98f, 1f));
        skyMat.SetColor("_HorizonWarmTint",   new Color(1.00f, 0.94f, 0.80f, 1f));
        skyMat.SetColor("_LowerMistColor",    new Color(0.64f, 0.84f, 0.96f, 1f));
        skyMat.SetColor("_NadirColor",        new Color(0.46f, 0.71f, 0.90f, 1f));
        skyMat.SetFloat("_HorizonExponent",   0.55f);

        skyMat.SetColor("_CloudLitColor",     new Color(0.99f, 0.97f, 0.92f, 1f));
        skyMat.SetColor("_CloudShadowColor",  new Color(0.64f, 0.79f, 0.94f, 1f));
        skyMat.SetFloat("_CloudScale",        1.65f);
        skyMat.SetFloat("_CloudDomeCurvature",0.22f);
        skyMat.SetFloat("_CloudCoverage",     0.49f);
        skyMat.SetFloat("_CloudSoftness",     0.22f);
        skyMat.SetFloat("_CloudOpacity",      0.92f);
        skyMat.SetVector("_CloudWindSpeed",   new Vector4(0.008f, 0.004f, 0f, 0f));

        skyMat.SetColor("_SunDiskColor",      new Color(1.75f, 1.58f, 1.22f, 1f));
        skyMat.SetColor("_SunGlowColor",      new Color(1.00f, 0.93f, 0.76f, 1f));
        skyMat.SetFloat("_SunSize",           0.032f);
        skyMat.SetFloat("_SunHaloIntensity",  0.26f);
        skyMat.SetVector("_FallbackSunDir",   new Vector4(-0.665f, 0.743f, -0.070f, 0f));
        EditorUtility.SetDirty(skyMat);

        // 2. Configure Primary Directional Light (pure cross-lit for Blue/Red symmetry)
        var lightGo = GameObject.Find("Directional Light");
        if (lightGo == null) throw new Exception("Directional Light not found!");
        var sun = lightGo.GetComponent<Light>();
        lightGo.transform.localRotation = Quaternion.Euler(48.0f, 84.0f, 0.0f);
        sun.color = new Color(1.000f, 0.965f, 0.902f, 1.0f); // #FFF6E6 warm daylight
        sun.useColorTemperature = false;
        sun.intensity = 1.40f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.76f;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.35f;
        var uald = lightGo.GetComponent<UniversalAdditionalLightData>();
        if (uald == null) uald = lightGo.AddComponent<UniversalAdditionalLightData>();
        uald.usePipelineSettings = false;
        EditorUtility.SetDirty(lightGo);

        // 3. Configure RenderSettings (Skybox, Trilight Ambient, Reflections, Restrained Linear Fog)
        RenderSettings.skybox = skyMat;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        // Linear project: assign calibrated sRGB colors via .linear (or direct linear values)
        RenderSettings.ambientSkyColor     = new Color(0.240f, 0.380f, 0.560f, 1.0f);
        RenderSettings.ambientEquatorColor = new Color(0.380f, 0.365f, 0.335f, 1.0f);
        RenderSettings.ambientGroundColor  = new Color(0.260f, 0.215f, 0.165f, 1.0f);

        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 256;
        RenderSettings.reflectionIntensity = 1.15f;
        RenderSettings.reflectionBounces = 1;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.89f, 0.98f, 1.0f); // #BFE3FA matches horizon
        RenderSettings.fogStartDistance = 55.0f;
        RenderSettings.fogEndDistance = 195.0f;

        // 4. Create Dedicated CrystalGarden Volume Profile (does NOT touch SampleSceneProfile!)
        var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolProfilePath);
        if (volProfile == null)
        {
            volProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(volProfile, VolProfilePath);
        }
        else
        {
            // Rebuild cleanly so no stale overrides linger
            for (int i = volProfile.components.Count - 1; i >= 0; i--)
            {
                var comp = volProfile.components[i];
                volProfile.components.RemoveAt(i);
                if (comp != null) UnityEngine.Object.DestroyImmediate(comp, true);
            }
        }

        // Tonemapping: Neutral
        var tm = volProfile.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.Neutral);

        // Color Adjustments: subtle clarity & saturation
        var ca = volProfile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.05f);
        ca.contrast.Override(6.0f);
        ca.saturation.Override(10.0f);

        // Bloom: restrained HDR gleam only above 1.20 linear
        var bl = volProfile.Add<Bloom>(true);
        bl.threshold.Override(1.20f);
        bl.intensity.Override(0.22f);
        bl.scatter.Override(0.58f);
        bl.clamp.Override(6.0f);
        bl.highQualityFiltering.Override(true);
        bl.maxIterations.Override(6);

        // White Balance: subtle sunny warmth + fresh turquoise preservation
        var wb = volProfile.Add<WhiteBalance>(true);
        wb.temperature.Override(3.0f);
        wb.tint.Override(-2.0f);

        EditorUtility.SetDirty(volProfile);
        AssetDatabase.SaveAssets();

        var volGo = GameObject.Find("Global Volume");
        if (volGo == null) throw new Exception("Global Volume not found!");
        var vol = volGo.GetComponent<Volume>();
        vol.isGlobal = true;
        vol.weight = 1.0f;
        vol.priority = 0.0f;
        vol.sharedProfile = volProfile;
        EditorUtility.SetDirty(volGo);

        // 5. Lightweight Zero-Runtime-Cost ReflectionProbe for Water & Crystal Environment Reflections
        var rpGo = GameObject.Find("RP_CrystalGarden_Center");
        if (rpGo == null) rpGo = new GameObject("RP_CrystalGarden_Center");
        rpGo.transform.position = new Vector3(0.0f, 4.5f, 0.0f);
        rpGo.transform.rotation = Quaternion.identity;
        rpGo.transform.localScale = Vector3.one;
        var rp = rpGo.GetComponent<ReflectionProbe>();
        if (rp == null) rp = rpGo.AddComponent<ReflectionProbe>();
        rp.mode = ReflectionProbeMode.Realtime;
        rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        rp.resolution = 256;
        rp.hdr = true;
        rp.boxProjection = true;
        rp.size = new Vector3(60.0f, 18.0f, 94.0f);
        rp.center = Vector3.zero;
        rp.intensity = 1.0f;
        rp.blendDistance = 1.0f;
        rp.nearClipPlane = 0.3f;
        rp.farClipPlane = 120.0f;
        rp.clearFlags = ReflectionProbeClearFlags.Skybox;
        EditorUtility.SetDirty(rpGo);

        DynamicGI.UpdateEnvironment();
        rp.RenderProbe();

        // Warmup render pass after ReflectionProbe.RenderProbe() so URP RenderGraph flushes cleanly before shot #1
        WarmupRender();

        // 6. Capture ALL 7 Mandatory AFTER Views (+ matching Front-Elevated for direct Before/After!)
        CaptureAll7();
        return "BUILD_62B1_OK skyShaderSupported=True probeRendered=True shots=8";
    }

    private static void WarmupRender()
    {
        var go = new GameObject("__62B1Warmup"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox; c.allowHDR = true;
        go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        c.transform.position = new Vector3(0f, 10f, -10f); c.transform.LookAt(Vector3.zero);
        var rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32);
        c.targetTexture = rt; c.Render(); c.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
    }

    public static void CaptureAll7()
    {
        Shot("62b1_01_elevated.png",            new Vector3(-31.0f, 26.0f, -34.0f), new Vector3( 0.0f, 1.5f,   2.0f), 60f, 1400, 820);
        Shot("62b1_01b_elevated_front.png",     new Vector3(  0.0f, 18.5f, -31.5f), new Vector3( 0.0f, 1.5f,   2.0f), 55f, 1400, 820);
        Shot("62b1_02_blue_spawn.png",          new Vector3(  8.5f,  4.8f,  -5.5f), new Vector3(-0.5f, 2.4f, -18.5f), 60f, 1400, 820);
        Shot("62b1_03_red_spawn.png",           new Vector3( -8.5f,  4.8f,   5.5f), new Vector3( 0.5f, 2.4f,  18.5f), 60f, 1400, 820);
        Shot("62b1_04_central_courtyard.png",   new Vector3( -6.8f,  3.2f,  -8.2f), new Vector3( 0.0f, 1.8f,   0.5f), 60f, 1400, 820);
        Shot("62b1_05_waterfalls_pools.png",    new Vector3(  9.0f,  5.2f,  20.5f), new Vector3(-1.0f, 1.2f,  29.0f), 60f, 1400, 820);
        Shot("62b1_06_outer_perimeter_sky.png", new Vector3( -4.0f,  3.8f,  -6.0f), new Vector3(20.0f, 6.2f,   9.0f), 60f, 1400, 820);
        ShotEuler("62b1_07_tps_game_camera.png",new Vector3(  1.40f, 5.79f,-21.70f), new Vector3(20.0f, 0.0f,   0.0f), 60f, 1400, 820);
    }

    private static void Shot(string file, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        var go = new GameObject("__62B1ShotCam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.3f; c.farClipPlane = 1000f;
        c.fieldOfView = fov; c.allowHDR = true;
        var uacd = go.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = true;
        c.transform.position = pos; c.transform.LookAt(look, Vector3.up);
        RenderAndSave(c, file, w, h);
        UnityEngine.Object.DestroyImmediate(go);
    }

    private static void ShotEuler(string file, Vector3 pos, Vector3 euler, float fov, int w, int h)
    {
        var go = new GameObject("__62B1ShotCam"); go.hideFlags = HideFlags.HideAndDontSave;
        var c = go.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox; c.nearClipPlane = 0.3f; c.farClipPlane = 1000f;
        c.fieldOfView = fov; c.allowHDR = true;
        var uacd = go.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = true;
        c.transform.position = pos; c.transform.rotation = Quaternion.Euler(euler);
        RenderAndSave(c, file, w, h);
        UnityEngine.Object.DestroyImmediate(go);
    }

    private static void RenderAndSave(Camera c, string file, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active; c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        File.WriteAllBytes(Path.Combine(Dir, file), t.EncodeToPNG());
        c.targetTexture = null; RenderTexture.active = prev;
        UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt);
    }
}

return Step62B1AtmosphereBuilder.Apply(false);
