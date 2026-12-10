using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PrettyBattle.AgentTools
{
    /// <summary>
    /// Reusable temporary Unity Pipeline builder (lives outside Assets/ under AgentScripts/)
    /// for importing Tripo AI FBX environment models into Unity 6.3 URP with clean prefabs.
    /// </summary>
    public static class TripoEnvironmentImporter
    {
        public static string ImportModel(
            string artFolder,
            string prefabPath,
            string assetName,
            float visualScale = 2.0f,
            string colliderMode = "LowerBaseBox",
            float baseHeightRatio = 0.50f,
            float baseWidthRatio = 0.675f,
            int maxTextureSize = 2048)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== TripoEnvironmentImporter.ImportModel: {assetName} ===");

            // 0. Ensure URP/Lit shader is available before touching anything
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null || !urpLit.isSupported)
            {
                throw new InvalidOperationException("VALIDATION_FAILED: Shader 'Universal Render Pipeline/Lit' not found or not supported.");
            }

            // 1. Refresh AssetDatabase so Unity sees extracted files
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string fullArtDir = Path.Combine(projectRoot, artFolder.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(fullArtDir))
            {
                throw new DirectoryNotFoundException($"Art folder does not exist: {fullArtDir}");
            }

            // 2. Locate original FBX and .fbm textures (preserving original filenames)
            string[] fbxFiles = Directory.GetFiles(fullArtDir, "*.fbx", SearchOption.TopDirectoryOnly);
            if (fbxFiles.Length != 1)
            {
                throw new InvalidOperationException($"Expected exactly 1 FBX in {artFolder}, found {fbxFiles.Length}.");
            }
            string fbxAssetPath = ToAssetPath(fbxFiles[0], projectRoot);
            sb.AppendLine($"FBX: {fbxAssetPath}");

            string[] fbmDirs = Directory.GetDirectories(fullArtDir, "*.fbm", SearchOption.TopDirectoryOnly);
            if (fbmDirs.Length != 1)
            {
                throw new InvalidOperationException($"Expected exactly 1 .fbm folder in {artFolder}, found {fbmDirs.Length}.");
            }
            string[] rawTexFiles = Directory.GetFiles(fbmDirs[0], "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            string baseColorFull = FindBySuffix(rawTexFiles, "_BaseColor");
            string normalFull = FindBySuffix(rawTexFiles, "_Normal_Bake") ?? FindBySuffix(rawTexFiles, "_Normal");
            string metallicFull = FindBySuffix(rawTexFiles, "_metallic");
            string roughnessFull = FindBySuffix(rawTexFiles, "_roughness");

            if (baseColorFull == null || normalFull == null || metallicFull == null || roughnessFull == null)
            {
                throw new InvalidOperationException(
                    $"Missing PBR texture(s): BaseColor={baseColorFull != null}, Normal={normalFull != null}, Metallic={metallicFull != null}, Roughness={roughnessFull != null}");
            }

            string baseColorPath = ToAssetPath(baseColorFull, projectRoot);
            string normalPath = ToAssetPath(normalFull, projectRoot);
            string metallicPath = ToAssetPath(metallicFull, projectRoot);
            string roughnessPath = ToAssetPath(roughnessFull, projectRoot);
            sb.AppendLine($"Textures found:\n  BaseColor={baseColorPath}\n  Normal={normalPath}\n  Metallic={metallicPath}\n  Roughness={roughnessPath}");

            // 3. Configure BaseColor and Normal texture importers (originals preserved)
            ConfigureTextureImporter(baseColorPath, TextureImporterType.Default, sRGB: true, maxTextureSize: maxTextureSize, alphaFromInput: false);
            ConfigureTextureImporter(normalPath, TextureImporterType.NormalMap, sRGB: false, maxTextureSize: maxTextureSize, alphaFromInput: false);

            // 4. Pack Metallic (R) + Smoothness = 1 - Roughness (A) from raw bytes without altering originals
            string texturesSubDir = $"{artFolder.TrimEnd('/')}/Textures";
            string fullTexturesDir = Path.Combine(projectRoot, texturesSubDir.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(fullTexturesDir);

            string packedAssetPath = $"{texturesSubDir}/T_{assetName}_MetallicSmoothness.png";
            string packedFullPath = Path.Combine(projectRoot, packedAssetPath.Replace('/', Path.DirectorySeparatorChar));
            PackMetallicSmoothnessPng(metallicFull, roughnessFull, packedFullPath, maxTextureSize);
            AssetDatabase.ImportAsset(packedAssetPath, ImportAssetOptions.ForceSynchronousImport);
            ConfigureTextureImporter(packedAssetPath, TextureImporterType.Default, sRGB: false, maxTextureSize: maxTextureSize, alphaFromInput: true);
            sb.AppendLine($"Packed Metallic/Smoothness: {packedAssetPath}");

            // 5. Configure ModelImporter (static prop settings; Tripo FBX keeps its node -90X rotation encapsulated on the Visual child)
            var modelImporter = AssetImporter.GetAtPath(fbxAssetPath) as ModelImporter;
            if (modelImporter == null)
            {
                throw new InvalidOperationException($"ModelImporter not found for {fbxAssetPath}");
            }

            modelImporter.globalScale = 1.0f;
            modelImporter.useFileScale = true;
            modelImporter.bakeAxisConversion = false;
            modelImporter.importCameras = false;
            modelImporter.importLights = false;
            modelImporter.importBlendShapes = false;
            modelImporter.importAnimation = false;
            modelImporter.animationType = ModelImporterAnimationType.None;
            modelImporter.addCollider = false;
            modelImporter.isReadable = false;
            modelImporter.meshCompression = ModelImporterMeshCompression.Medium;
            modelImporter.generateSecondaryUV = true;
            modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            modelImporter.materialLocation = ModelImporterMaterialLocation.InPrefab;
            modelImporter.SaveAndReimport();

            // 6. Validate imported FBX mesh presence and root-space upright orientation/pivot
            var fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(fbxAssetPath);
            if (fbxGo == null)
            {
                throw new InvalidOperationException($"VALIDATION_FAILED: Could not load imported FBX GameObject at {fbxAssetPath}");
            }

            var fbxMeshFilter = fbxGo.GetComponentInChildren<MeshFilter>();
            if (fbxMeshFilter == null || fbxMeshFilter.sharedMesh == null)
            {
                throw new InvalidOperationException("VALIDATION_FAILED: Imported FBX has no MeshFilter/Mesh.");
            }

            Mesh mesh = fbxMeshFilter.sharedMesh;
            Bounds uprightUnitBounds = ComputeRotatedBounds(mesh.bounds, fbxGo.transform.localRotation);
            sb.AppendLine($"FBX Orientation Check: fbxLocalEuler={fbxGo.transform.localEulerAngles:F2}, meshRawMin={mesh.bounds.min:F4}, meshRawSize={mesh.bounds.size:F4}, uprightUnitMin={uprightUnitBounds.min:F4}, uprightUnitMax={uprightUnitBounds.max:F4}, uprightUnitSize={uprightUnitBounds.size:F4}, hasUV1={mesh.HasVertexAttribute(VertexAttribute.TexCoord1)}");

            if (Mathf.Abs(uprightUnitBounds.min.y) > 0.05f || uprightUnitBounds.max.y <= 0.1f)
            {
                throw new InvalidOperationException(
                    $"VALIDATION_FAILED: Upright bounds check failed (min.y={uprightUnitBounds.min.y:F4}, max.y={uprightUnitBounds.max.y:F4}, size={uprightUnitBounds.size:F4}). Stopping without creating prefab.");
            }

            // 7. Create URP/Lit material (Emission explicitly DISABLED)
            string materialsSubDir = $"{artFolder.TrimEnd('/')}/Materials";
            string fullMaterialsDir = Path.Combine(projectRoot, materialsSubDir.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(fullMaterialsDir);

            string matAssetPath = $"{materialsSubDir}/M_{assetName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matAssetPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath);
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            var packedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(packedAssetPath);
            if (baseTex == null || normalTex == null || packedTex == null)
            {
                throw new InvalidOperationException("VALIDATION_FAILED: One or more imported textures could not be loaded.");
            }

            mat.SetFloat("_WorkflowMode", 1f); // Metallic
            mat.SetFloat("_Surface", 0f);      // Opaque
            mat.SetFloat("_Cull", 2f);         // Back
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", baseTex);
            mat.SetTexture("_BumpMap", normalTex);
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");

            mat.SetTexture("_MetallicGlossMap", packedTex);
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic Alpha
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");

            // Keep Emission strictly disabled
            mat.SetTexture("_EmissionMap", null);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.renderQueue = -1; // Inherit shader default (2000)

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            // 8. Remap FBX embedded material slot(s) to M_<assetName>.mat and reimport
            modelImporter = AssetImporter.GetAtPath(fbxAssetPath) as ModelImporter;
            var embeddedMats = AssetDatabase.LoadAllAssetsAtPath(fbxAssetPath).OfType<Material>().ToList();
            if (embeddedMats.Count > 0)
            {
                foreach (var embMat in embeddedMats)
                {
                    modelImporter.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embMat.name), mat);
                    sb.AppendLine($"Remapped FBX material '{embMat.name}' => {matAssetPath}");
                }
            }
            else
            {
                var extMap = modelImporter.GetExternalObjectMap();
                foreach (var kv in extMap.Where(k => k.Key.type == typeof(Material)).ToList())
                {
                    modelImporter.AddRemap(kv.Key, mat);
                    sb.AppendLine($"Re-bound external material '{kv.Key.name}' => {matAssetPath}");
                }
            }
            modelImporter.SaveAndReimport();

            // Validate remapped material on FBX renderer
            fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(fbxAssetPath);
            var fbxRenderer = fbxGo.GetComponentInChildren<MeshRenderer>();
            if (fbxRenderer == null || fbxRenderer.sharedMaterial != mat || fbxRenderer.sharedMaterial.shader.name != "Universal Render Pipeline/Lit")
            {
                throw new InvalidOperationException("VALIDATION_FAILED: FBX MeshRenderer did not bind to URP/Lit material after remap.");
            }

            // 9. Build clean prefab: Root (0,0,0 / 0,0,0 / 1,1,1) + Visual child (scale = visualScale) + matching lower-base-only collider
            string prefabDir = Path.GetDirectoryName(prefabPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(prefabDir))
            {
                Directory.CreateDirectory(Path.Combine(projectRoot, prefabDir.Replace('/', Path.DirectorySeparatorChar)));
            }

            GameObject tempRoot = new GameObject(assetName);
            try
            {
                tempRoot.transform.localPosition = Vector3.zero;
                tempRoot.transform.localRotation = Quaternion.identity;
                tempRoot.transform.localScale = Vector3.one;

                var visualInstance = PrefabUtility.InstantiatePrefab(fbxGo, tempRoot.transform) as GameObject;
                if (visualInstance == null)
                {
                    throw new InvalidOperationException("Failed to instantiate FBX as child of prefab root.");
                }
                visualInstance.name = "Visual";
                visualInstance.transform.localPosition = Vector3.zero;
                // Keep FBX native localRotation (e.g. -90X for Tripo Z-up models) encapsulated on Visual so prefab root stays (0,0,0)
                visualInstance.transform.localRotation = fbxGo.transform.localRotation;
                visualInstance.transform.localScale = Vector3.one * visualScale;

                var visualRenderer = visualInstance.GetComponentInChildren<MeshRenderer>();
                if (visualRenderer == null)
                {
                    throw new InvalidOperationException("VALIDATION_FAILED: Visual child has no MeshRenderer.");
                }
                Bounds renderedBounds = visualRenderer.bounds;
                sb.AppendLine($"Visual Rendered World Bounds (root at identity): min={renderedBounds.min:F4}, max={renderedBounds.max:F4}, size={renderedBounds.size:F4}");

                if (Mathf.Abs(renderedBounds.min.y) > 0.05f || renderedBounds.max.y <= 0.1f)
                {
                    throw new InvalidOperationException(
                        $"VALIDATION_FAILED: Visual rendered bounds not upright at bottom pivot (min={renderedBounds.min:F4}, max={renderedBounds.max:F4}).");
                }

                if (string.Equals(colliderMode, "LowerBaseBox", StringComparison.OrdinalIgnoreCase))
                {
                    var bc = tempRoot.AddComponent<BoxCollider>();
                    bc.isTrigger = false;
                    float scaledHeight = renderedBounds.size.y * baseHeightRatio;
                    float scaledWidthX = renderedBounds.size.x * baseWidthRatio;
                    float scaledDepthZ = renderedBounds.size.z * baseWidthRatio;
                    float centerX = renderedBounds.center.x;
                    float centerY = renderedBounds.min.y + (scaledHeight * 0.5f);
                    float centerZ = renderedBounds.center.z;
                    bc.center = new Vector3(centerX, centerY, centerZ);
                    bc.size = new Vector3(scaledWidthX, scaledHeight, scaledDepthZ);
                    sb.AppendLine($"LowerBaseBox BoxCollider configured: center={bc.center:F4}, size={bc.size:F4}, isTrigger={bc.isTrigger}");
                }
                else if (string.Equals(colliderMode, "TightBox", StringComparison.OrdinalIgnoreCase))
                {
                    var bc = tempRoot.AddComponent<BoxCollider>();
                    bc.isTrigger = false;
                    float scaledHeight = renderedBounds.size.y * baseHeightRatio;
                    float scaledWidthX = renderedBounds.size.x * baseWidthRatio;
                    float scaledDepthZ = renderedBounds.size.z * baseWidthRatio;
                    float centerX = renderedBounds.center.x;
                    float centerY = renderedBounds.min.y + (scaledHeight * 0.5f);
                    float centerZ = renderedBounds.center.z;
                    bc.center = new Vector3(centerX, centerY, centerZ);
                    bc.size = new Vector3(scaledWidthX, scaledHeight, scaledDepthZ);
                    sb.AppendLine($"TightBox BoxCollider configured: center={bc.center:F4}, size={bc.size:F4}, isTrigger={bc.isTrigger}");
                }
                else if (string.Equals(colliderMode, "None", StringComparison.OrdinalIgnoreCase))
                {
                    sb.AppendLine("Collider skipped (colliderMode=None).");
                }
                else
                {
                    throw new InvalidOperationException($"Unknown colliderMode '{colliderMode}'. Expected LowerBaseBox, TightBox, or None.");
                }

                bool saved;
                PrefabUtility.SaveAsPrefabAsset(tempRoot, prefabPath, out saved);
                if (!saved)
                {
                    throw new InvalidOperationException($"Failed to save prefab at {prefabPath}");
                }
                sb.AppendLine($"Prefab saved: {prefabPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }

            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        /// <summary>
        /// Replaces any BoxColliders on a prefab root with an explicit list of non-overlapping BoxColliders
        /// (flat float array of [cx, cy, cz, sx, sy, sz] tuples) — e.g., 2-Box L-shaped compound colliders for corner walls.
        /// </summary>
        public static string SetCompoundBoxColliders(string prefabPath, float[] boxes)
        {
            if (boxes == null || boxes.Length == 0 || boxes.Length % 6 != 0)
            {
                throw new ArgumentException("boxes must be a non-empty float array with length divisible by 6 (cx,cy,cz,sx,sy,sz).");
            }

            var sb = new StringBuilder();
            sb.AppendLine($"=== SetCompoundBoxColliders: {prefabPath} ({boxes.Length / 6} boxes) ===");

            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null)
            {
                throw new InvalidOperationException($"Failed to load prefab contents at {prefabPath}");
            }

            try
            {
                foreach (var existing in contents.GetComponents<Collider>())
                {
                    UnityEngine.Object.DestroyImmediate(existing);
                }

                int count = boxes.Length / 6;
                for (int i = 0; i < count; i++)
                {
                    int o = i * 6;
                    var bc = contents.AddComponent<BoxCollider>();
                    bc.isTrigger = false;
                    bc.center = new Vector3(boxes[o], boxes[o + 1], boxes[o + 2]);
                    bc.size = new Vector3(boxes[o + 3], boxes[o + 4], boxes[o + 5]);
                    sb.AppendLine($"  Box[{i}]: center={bc.center:F4}, size={bc.size:F4}, isTrigger={bc.isTrigger}");
                }

                bool saved;
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath, out saved);
                if (!saved)
                {
                    throw new InvalidOperationException($"Failed to save prefab after setting compound colliders: {prefabPath}");
                }
                sb.AppendLine($"Prefab saved: {prefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        public static string InspectBatch(string[] names)
        {
            var sb = new StringBuilder();
            foreach (string name in names)
            {
                sb.AppendLine(Inspect(
                    $"Assets/Art/Environment/CrystalGarden/{name}",
                    $"Assets/Prefabs/Environment/CrystalGarden/{name}.prefab"));
            }
            return sb.ToString();
        }

        public static string Inspect(string artFolder, string prefabPath)
        {
            var sb = new StringBuilder();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                return $"ERROR: Prefab not found at {prefabPath}";
            }

            sb.AppendLine($"=== PREFAB: {prefabPath} (type={PrefabUtility.GetPrefabAssetType(prefab)}) ===");
            DumpNode(prefab.transform, "", sb);

            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { artFolder });
            sb.AppendLine($"=== TEXTURES UNDER {artFolder} ({texGuids.Length}) ===");
            foreach (string g in texGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                sb.AppendLine($"  - {p}: {t.width}x{t.height}, format={t.format}, type={ti.textureType}, sRGB={ti.sRGBTexture}, maxSize={ti.maxTextureSize}, alphaSrc={ti.alphaSource}, mipmaps={ti.mipmapEnabled}, isReadable={ti.isReadable}");
            }

            return sb.ToString();
        }

        static void DumpNode(Transform t, string indent, StringBuilder sb)
        {
            var go = t.gameObject;
            string comps = string.Join(", ", go.GetComponents<Component>().Select(c => c ? c.GetType().Name : "MISSING"));
            sb.AppendLine($"{indent}- {go.name} (layer={LayerMask.LayerToName(go.layer)}, pos={t.localPosition:F4}, euler={t.localEulerAngles:F4}, scale={t.localScale:F4}) [{comps}]");
            if (PrefabUtility.IsAnyPrefabInstanceRoot(go))
            {
                sb.AppendLine($"{indent}  PrefabInstanceSource={PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)}");
            }

            foreach (var col in go.GetComponents<Collider>())
            {
                if (col is BoxCollider bc)
                {
                    sb.AppendLine($"{indent}  BoxCollider: enabled={bc.enabled}, isTrigger={bc.isTrigger}, center={bc.center:F4}, size={bc.size:F4}, worldRangeY=[{(bc.center.y - bc.size.y * 0.5f):F4}..{(bc.center.y + bc.size.y * 0.5f):F4}]");
                }
                else
                {
                    sb.AppendLine($"{indent}  Collider({col.GetType().Name}): enabled={col.enabled}, isTrigger={col.isTrigger}");
                }
            }

            var mf = go.GetComponent<MeshFilter>();
            if (mf && mf.sharedMesh)
            {
                var m = mf.sharedMesh;
                long idx = 0;
                for (int s = 0; s < m.subMeshCount; s++) idx += m.GetIndexCount(s);
                Bounds scaledRotated = ComputeRotatedBounds(m.bounds, t.localRotation, t.localScale);
                sb.AppendLine($"{indent}  Mesh: {m.name} (verts={m.vertexCount}, tris={idx / 3}, submeshes={m.subMeshCount}, hasUV0={m.HasVertexAttribute(VertexAttribute.TexCoord0)}, hasUV1={m.HasVertexAttribute(VertexAttribute.TexCoord1)}, isReadable={m.isReadable})");
                sb.AppendLine($"{indent}  MeshLocalBounds: min={m.bounds.min:F4}, max={m.bounds.max:F4}, size={m.bounds.size:F4}");
                sb.AppendLine($"{indent}  MeshRootSpaceBounds (rotated+scaled): min={scaledRotated.min:F4}, max={scaledRotated.max:F4}, size={scaledRotated.size:F4}");
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr)
            {
                for (int i = 0; i < mr.sharedMaterials.Length; i++)
                {
                    var mat = mr.sharedMaterials[i];
                    if (mat == null) { sb.AppendLine($"{indent}  Mat[{i}]: NULL"); continue; }
                    sb.AppendLine($"{indent}  Mat[{i}]: {AssetDatabase.GetAssetPath(mat)} | shader={mat.shader.name} | queue={mat.renderQueue} | keywords=[{string.Join(", ", mat.shaderKeywords)}]");
                    sb.AppendLine($"{indent}    _BaseMap={AssetDatabase.GetAssetPath(mat.GetTexture("_BaseMap"))}");
                    sb.AppendLine($"{indent}    _BumpMap={AssetDatabase.GetAssetPath(mat.GetTexture("_BumpMap"))} (_BumpScale={mat.GetFloat("_BumpScale")})");
                    sb.AppendLine($"{indent}    _MetallicGlossMap={AssetDatabase.GetAssetPath(mat.GetTexture("_MetallicGlossMap"))} (_Metallic={mat.GetFloat("_Metallic")}, _Smoothness={mat.GetFloat("_Smoothness")}, channel={mat.GetFloat("_SmoothnessTextureChannel")})");
                    sb.AppendLine($"{indent}    _EmissionMap={(mat.GetTexture("_EmissionMap") ? AssetDatabase.GetAssetPath(mat.GetTexture("_EmissionMap")) : "NULL")} | _EmissionColor={mat.GetColor("_EmissionColor")} | _EMISSION_ENABLED={mat.IsKeywordEnabled("_EMISSION")}");
                }
            }

            for (int i = 0; i < t.childCount; i++) DumpNode(t.GetChild(i), indent + "  ", sb);
        }

        static void ConfigureTextureImporter(string assetPath, TextureImporterType type, bool sRGB, int maxTextureSize, bool alphaFromInput)
        {
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) throw new InvalidOperationException($"TextureImporter not found for {assetPath}");
            ti.textureType = type;
            ti.sRGBTexture = sRGB;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = maxTextureSize;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.isReadable = false;
            if (alphaFromInput)
            {
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
            }
            ti.SaveAndReimport();
        }

        static void PackMetallicSmoothnessPng(string metallicFullPath, string roughnessFullPath, string outputPngFullPath, int maxTextureSize = 2048)
        {
            byte[] mBytes = File.ReadAllBytes(metallicFullPath);
            byte[] rBytes = File.ReadAllBytes(roughnessFullPath);

            var mTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            var rTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Texture2D outTex = null;
            try
            {
                if (!ImageConversion.LoadImage(mTex, mBytes, false))
                    throw new InvalidOperationException($"Failed to decode metallic image: {metallicFullPath}");
                if (!ImageConversion.LoadImage(rTex, rBytes, false))
                    throw new InvalidOperationException($"Failed to decode roughness image: {roughnessFullPath}");

                if (mTex.width != rTex.width || mTex.height != rTex.height)
                {
                    throw new InvalidOperationException(
                        $"Metallic ({mTex.width}x{mTex.height}) and Roughness ({rTex.width}x{rTex.height}) dimensions do not match.");
                }

                int srcW = mTex.width;
                int srcH = mTex.height;
                Color32[] mPixels = mTex.GetPixels32();
                Color32[] rPixels = rTex.GetPixels32();

                int step = 1;
                while (maxTextureSize > 0 && ((srcW / step) > maxTextureSize || (srcH / step) > maxTextureSize) && ((srcW % (step * 2)) == 0) && ((srcH % (step * 2)) == 0))
                {
                    step *= 2;
                }

                int outW = srcW / step;
                int outH = srcH / step;
                Color32[] outPixels = new Color32[outW * outH];

                if (step == 1)
                {
                    for (int i = 0; i < outPixels.Length; i++)
                    {
                        byte metallic = mPixels[i].r;
                        byte smoothness = (byte)(255 - rPixels[i].r);
                        outPixels[i] = new Color32(metallic, 0, 0, smoothness);
                    }
                }
                else
                {
                    int blockArea = step * step;
                    for (int y = 0; y < outH; y++)
                    {
                        for (int x = 0; x < outW; x++)
                        {
                            int sumM = 0;
                            int sumR = 0;
                            for (int dy = 0; dy < step; dy++)
                            {
                                int rowOffset = (y * step + dy) * srcW + (x * step);
                                for (int dx = 0; dx < step; dx++)
                                {
                                    int idx = rowOffset + dx;
                                    sumM += mPixels[idx].r;
                                    sumR += rPixels[idx].r;
                                }
                            }
                            byte metallic = (byte)((sumM + blockArea / 2) / blockArea);
                            byte roughness = (byte)((sumR + blockArea / 2) / blockArea);
                            byte smoothness = (byte)(255 - roughness);
                            outPixels[y * outW + x] = new Color32(metallic, 0, 0, smoothness);
                        }
                    }
                }

                outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false, true);
                outTex.SetPixels32(outPixels);
                outTex.Apply(false, false);

                byte[] png = ImageConversion.EncodeToPNG(outTex);
                File.WriteAllBytes(outputPngFullPath, png);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mTex);
                UnityEngine.Object.DestroyImmediate(rTex);
                if (outTex != null) UnityEngine.Object.DestroyImmediate(outTex);
            }
        }

        static string FindBySuffix(string[] files, string suffixWithoutExt)
        {
            return files.FirstOrDefault(f =>
                Path.GetFileNameWithoutExtension(f).EndsWith(suffixWithoutExt, StringComparison.OrdinalIgnoreCase));
        }

        static Bounds ComputeRotatedBounds(Bounds localBounds, Quaternion rotation, Vector3? scale = null)
        {
            Vector3 s = scale ?? Vector3.one;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (int ix = -1; ix <= 1; ix += 2)
            for (int iy = -1; iy <= 1; iy += 2)
            for (int iz = -1; iz <= 1; iz += 2)
            {
                Vector3 c = localBounds.center + Vector3.Scale(localBounds.extents, new Vector3(ix, iy, iz));
                Vector3 w = rotation * Vector3.Scale(c, s);
                min = Vector3.Min(min, w);
                max = Vector3.Max(max, w);
            }
            var b = new Bounds();
            b.SetMinMax(min, max);
            return b;
        }

        static string ToAssetPath(string fullPath, string projectRoot)
        {
            string rel = fullPath.Substring(projectRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return rel.Replace('\\', '/');
        }
    }
}
