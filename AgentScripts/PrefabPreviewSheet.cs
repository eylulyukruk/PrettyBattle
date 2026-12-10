using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PrettyBattle.AgentTools
{
    /// <summary>
    /// Strictly non-mutating prefab lineup preview renderer + tabular summary for newly imported prefabs.
    /// Spawns temporary HideAndDontSave instances high above the arena (Y=120) and destroys all temp objects
    /// in finally so the active scene stays 100% untouched (isDirty=false).
    /// </summary>
    public static class PrefabPreviewSheet
    {
        const string PrefabDir = "Assets/Prefabs/Environment/CrystalGarden";

        public static string InspectAndRenderSheets(string summaryOutPath, string sheet1Png, string sheet2Png)
        {
            Scene scene = SceneManager.GetActiveScene();
            bool wasDirty = scene.isDirty;

            var items = new (string id, string name)[]
            {
                ("07", "BannerBlueCat"),
                ("11", "BannerRedCat"),
                ("13", "HangingIvy"),
                ("14", "FloweringBush"),
                ("16", "StoneDecorBlock"),
                ("20", "TempleTowerSmall"),
                ("24", "CoverWallIvy"),
                ("26", "WallTransition45"),
                ("29", "MossyRock"),
                ("30", "PineTree"),
                ("31", "BroadleafTree"),
                ("37", "CrystalPedestalSmall"),
                ("39", "StairRailingSloped"),
                ("40", "WaterfallSpillway"),
                ("47", "RearWaterfallTemple"),
                ("48", "ViaductBridge"),
                ("50", "RearPoolRetainingWall"),
                ("51", "WaterCanalRockyBank"),
                ("52", "WaterCanalTile"),
            };

            var sb = new StringBuilder();
            sb.AppendLine("=== 19 NEW PREFABS VERIFIED POST-IMPORT SUMMARY ===");
            int passCount = 0;
            long totalTris = 0;

            foreach (var it in items)
            {
                string pfPath = $"{PrefabDir}/{it.name}.prefab";
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(pfPath);
                if (pf == null) { sb.AppendLine($"FAIL: Missing {pfPath}"); continue; }

                var mf = pf.GetComponentInChildren<MeshFilter>();
                var mr = pf.GetComponentInChildren<MeshRenderer>();
                var vis = pf.transform.Find("Visual");
                var cols = pf.GetComponentsInChildren<Collider>(true);

                Mesh m = mf != null ? mf.sharedMesh : null;
                long tris = 0;
                if (m != null) for (int s = 0; s < m.subMeshCount; s++) tris += m.GetIndexCount(s) / 3;
                totalTris += tris;

                Material mat = mr != null ? mr.sharedMaterial : null;
                bool hasBase = mat != null && mat.GetTexture("_BaseMap") != null;
                bool hasNorm = mat != null && mat.GetTexture("_BumpMap") != null;
                bool hasMet = mat != null && mat.GetTexture("_MetallicGlossMap") != null;
                bool emOff = mat != null && !mat.IsKeywordEnabled("_EMISSION");
                bool urpLit = mat != null && mat.shader != null && mat.shader.name == "Universal Render Pipeline/Lit";
                bool uv0 = m != null && m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0);
                bool uv1 = m != null && m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1);
                bool rootId = pf.transform.localPosition == Vector3.zero && pf.transform.localRotation == Quaternion.identity && pf.transform.localScale == Vector3.one;

                // Measure world bounds on temp HideAndDontSave instance
                Bounds wb = new Bounds();
                var tmp = PrefabUtility.InstantiatePrefab(pf) as GameObject;
                tmp.hideFlags = HideFlags.HideAndDontSave;
                try
                {
                    tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var tmr = tmp.GetComponentInChildren<MeshRenderer>();
                    if (tmr != null) wb = tmr.bounds;
                }
                finally { UnityEngine.Object.DestroyImmediate(tmp); }

                string colDesc = cols.Length == 0 ? "None"
                    : string.Join("+", cols.Select(c => c is BoxCollider bc ? $"Box({bc.size.x:F2}x{bc.size.y:F2}x{bc.size.z:F2})" : c.GetType().Name));
                bool floorOk = Mathf.Abs(wb.min.y) <= 0.02f;
                bool allOk = rootId && m != null && urpLit && hasBase && hasNorm && hasMet && emOff && uv0 && uv1 && floorOk;
                if (allOk) passCount++;

                sb.AppendLine($"  [{(allOk ? "PASS" : "FAIL")}] ID {it.id} | {it.name} | tris={tris} | mats={mr.sharedMaterials.Length} | bounds2x=({wb.size.x:F3},{wb.size.y:F3},{wb.size.z:F3}) minY={wb.min.y:F3} | uv0/1={uv0}/{uv1} | urpLit={urpLit} B/N/M={hasBase}/{hasNorm}/{hasMet} EmOff={emOff} | col={colDesc}");
            }
            sb.AppendLine($"TOTAL_PASS: {passCount}/19 | COMBINED_SINGLE_TRIS: {totalTris:N0} | SCENE_DIRTY_BEFORE={wasDirty}, AFTER={scene.isDirty}");

            Directory.CreateDirectory(Path.GetDirectoryName(summaryOutPath));
            File.WriteAllText(summaryOutPath, sb.ToString(), Encoding.UTF8);

            // Render Sheet 1 (first 10: Banners, Nature, Decor, Walls) & Sheet 2 (last 9: Trees, Crystal, StairRail, Water/Temple/Bridge)
            RenderLineup(items.Take(10).Select(x => x.name).ToArray(), sheet1Png);
            RenderLineup(items.Skip(10).Select(x => x.name).ToArray(), sheet2Png);

            return sb.ToString();
        }

        static void RenderLineup(string[] names, string outputPng)
        {
            var temps = new List<UnityEngine.Object>();
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            var prev = RenderTexture.active;
            try
            {
                Vector3 stageOrigin = new Vector3(0f, 150f, 0f);
                // Stage floor plane
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.hideFlags = HideFlags.HideAndDontSave;
                floor.transform.position = stageOrigin + new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(26f, 0.10f, 14f);
                var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                floorMat.SetColor("_BaseColor", new Color(0.55f, 0.56f, 0.58f, 1f));
                floorMat.SetFloat("_Smoothness", 0.1f);
                floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
                temps.Add(floorMat);
                temps.Add(floor);

                // Arrange 2 rows of 5 prefabs cleanly on the stage
                int cols = 5;
                float spacingX = 3.2f;
                float spacingZ = 3.8f;
                for (int i = 0; i < names.Length; i++)
                {
                    int row = i / cols;
                    int col = i % cols;
                    float x = (col - 2.0f) * spacingX;
                    float z = (0.5f - row) * spacingZ;
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{names[i]}.prefab");
                    if (pf == null) continue;
                    var inst = PrefabUtility.InstantiatePrefab(pf) as GameObject;
                    inst.hideFlags = HideFlags.HideAndDontSave;
                    inst.transform.position = stageOrigin + new Vector3(x, 0f, z);
                    inst.transform.rotation = Quaternion.Euler(0f, 20f, 0f);
                    temps.Add(inst);
                }

                var camGo = new GameObject("__TempPreviewCam__") { hideFlags = HideFlags.HideAndDontSave };
                var cam = camGo.AddComponent<Camera>();
                cam.transform.position = stageOrigin + new Vector3(0f, 7.2f, -11.5f);
                cam.transform.LookAt(stageOrigin + new Vector3(0f, 0.9f, 0f), Vector3.up);
                cam.fieldOfView = 42f;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 100f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.24f, 0.28f, 0.34f, 1f);
                cam.targetTexture = rt;
                temps.Add(camGo);

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                tex.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(outputPng));
                File.WriteAllBytes(outputPng, ImageConversion.EncodeToPNG(tex));
            }
            finally
            {
                RenderTexture.active = prev;
                foreach (var obj in temps) if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }
}
