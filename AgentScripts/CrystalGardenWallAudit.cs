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
    /// Strictly READ-ONLY live scene audit + BEFORE/AFTER screenshot capture tool.
    /// Does NOT mutate any Transform, Material, Collider, NavMesh, or Scene dirty state.
    /// </summary>
    public static class CrystalGardenWallAudit
    {
        public static string AuditAndCapture(string reportPath, string topDownPng, string perspPng, string coverPerimPng, string northTerracePng, string southTerracePng)
        {
            Scene scene = SceneManager.GetActiveScene();
            var sb = new StringBuilder();
            sb.AppendLine($"=== LIVE SCENE WALL & COVER AUDIT (READ-ONLY) ===");
            sb.AppendLine($"Scene: {scene.path} | isDirty={scene.isDirty} | rootCount={scene.rootCount}");

            var arena = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "CrystalGardenArena");
            if (arena == null) throw new InvalidOperationException("CrystalGardenArena not found.");

            sb.AppendLine();
            sb.AppendLine("--- A. CENTRAL COVER (02_SymmetricalLowCover) ---");
            DumpGroup(arena.transform.Find("07_Batch2B_PlayableArchitecture/02_SymmetricalLowCover"), sb);

            sb.AppendLine();
            sb.AppendLine("--- B. COURTYARD PERIMETER DRESSING (04_PerimeterWallDressing) ---");
            DumpGroup(arena.transform.Find("07_Batch2B_PlayableArchitecture/04_PerimeterWallDressing"), sb);

            sb.AppendLine();
            sb.AppendLine("--- C. TERRACE PARAPET DRESSING & 90-DEG CORNERS & TORCHES ---");
            DumpGroup(arena.transform.Find("07_Batch2B_PlayableArchitecture/03_TerraceParapetDressing"), sb);
            DumpGroup(arena.transform.Find("07_Batch2B_PlayableArchitecture/05_Corners90Deg"), sb);
            DumpGroup(arena.transform.Find("07_Batch2B_PlayableArchitecture/08_Torches"), sb);

            sb.AppendLine();
            sb.AppendLine("--- D. STRUCTURAL NORTH TERRACE, SOUTH TERRACE & PERIMETER WALLS ---");
            DumpStructural(arena.transform.Find("02_NorthTerrace"), sb);
            DumpStructural(arena.transform.Find("04_SouthTerrace_FrontStairs"), sb);
            DumpStructural(arena.transform.Find("05_CourtyardPerimeter"), sb);

            // Also report prefab base unit sizes for StoneWall, StoneParapet, TempleWall, WallInnerCorner, WallOuterCorner
            sb.AppendLine();
            sb.AppendLine("--- E. REFERENCE PREFAB BASE DIMENSIONS (AT INSTANCE SCALE 1,1,1) ---");
            foreach (string pfName in new[] { "StoneWall", "StoneParapet", "TempleWall", "WallInnerCorner", "WallOuterCorner" })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Environment/CrystalGarden/{pfName}.prefab");
                if (pf == null) continue;
                var tmp = PrefabUtility.InstantiatePrefab(pf) as GameObject;
                tmp.hideFlags = HideFlags.HideAndDontSave;
                try
                {
                    tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    tmp.transform.localScale = Vector3.one;
                    var mr = tmp.GetComponentInChildren<MeshRenderer>();
                    var b = mr != null ? mr.bounds : new Bounds();
                    sb.AppendLine($"  Prefab {pfName}: unitBounds min={b.min:F3}, max={b.max:F3}, size={b.size:F3}");
                }
                finally { UnityEngine.Object.DestroyImmediate(tmp); }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);

            // Capture views (temporary hidden camera, never dirties scene)
            if (!string.IsNullOrEmpty(topDownPng))
                Capture(topDownPng, new Vector3(0f, 56f, 0f), Vector3.zero, ortho: true, orthoSize: 30f, fov: 50f, w: 1400, h: 1120);
            if (!string.IsNullOrEmpty(perspPng))
                Capture(perspPng, new Vector3(0f, 20.5f, -31.0f), new Vector3(0f, 1.0f, 0f), ortho: false, orthoSize: 25f, fov: 52f, w: 1400, h: 900);
            if (!string.IsNullOrEmpty(coverPerimPng))
                Capture(coverPerimPng, new Vector3(-3.0f, 4.2f, -10.0f), new Vector3(9.5f, 1.2f, 1.5f), ortho: false, orthoSize: 20f, fov: 50f, w: 1280, h: 800);
            if (!string.IsNullOrEmpty(northTerracePng))
                Capture(northTerracePng, new Vector3(-16.0f, 11.5f, 7.5f), new Vector3(0f, 2.0f, 18.0f), ortho: false, orthoSize: 20f, fov: 52f, w: 1280, h: 800);
            if (!string.IsNullOrEmpty(southTerracePng))
                Capture(southTerracePng, new Vector3(16.0f, 11.5f, -7.5f), new Vector3(0f, 2.0f, -18.0f), ortho: false, orthoSize: 20f, fov: 52f, w: 1280, h: 800);

            return $"Audit written to {reportPath} (scene.isDirty={scene.isDirty})\n" + sb.ToString();
        }

        static void DumpGroup(Transform grp, StringBuilder sb)
        {
            if (grp == null) { sb.AppendLine("  (NULL)"); return; }
            foreach (Transform child in grp)
            {
                DumpNodeRecursive(child, "  ", sb);
            }
        }

        static void DumpNodeRecursive(Transform t, string indent, StringBuilder sb)
        {
            var mr = t.GetComponentInChildren<MeshRenderer>(false);
            var ownMr = t.GetComponent<MeshRenderer>();
            var cols = t.GetComponents<Collider>();
            string colStr = cols.Length > 0
                ? string.Join(", ", cols.Select(c => c is BoxCollider bc
                    ? $"Box(en={bc.enabled},trig={bc.isTrigger},c={bc.center:F2},s={bc.size:F2})"
                    : $"{c.GetType().Name}(en={c.enabled})"))
                : "none";
            string boundsStr = "";
            if (ownMr != null && ownMr.enabled)
                boundsStr = $" | ownBounds={ownMr.bounds.min:F3}..{ownMr.bounds.max:F3} (sz={ownMr.bounds.size:F3})";
            else if (mr != null && mr.enabled && t.name != "Visual")
                boundsStr = $" | visBounds={mr.bounds.min:F3}..{mr.bounds.max:F3} (sz={mr.bounds.size:F3})";

            sb.AppendLine($"{indent}- {t.name} (active={t.gameObject.activeSelf}, pos={t.position:F3}, localPos={t.localPosition:F3}, euler={t.eulerAngles:F1}, localScale={t.localScale:F3}) cols=[{colStr}]{boundsStr}");
            if (t.name != "Visual" && !PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
            {
                foreach (Transform ch in t) DumpNodeRecursive(ch, indent + "  ", sb);
            }
        }

        static void DumpStructural(Transform grp, StringBuilder sb)
        {
            if (grp == null) { sb.AppendLine("  (NULL)"); return; }
            sb.AppendLine($"  [{grp.name}]");
            foreach (Transform ch in grp)
            {
                if (ch.name.Contains("VisualSteps")) continue;
                var mrs = ch.GetComponentsInChildren<MeshRenderer>(true);
                var cols = ch.GetComponentsInChildren<Collider>(true);
                string visInfo = string.Join("; ", mrs.Select(m => $"{m.name}(mrEn={m.enabled}, mat={(m.sharedMaterial ? m.sharedMaterial.name : "NULL")}, b={m.bounds.min:F2}..{m.bounds.max:F2})"));
                string colInfo = string.Join("; ", cols.Select(c => $"{c.name}(en={c.enabled}, b={c.bounds.min:F2}..{c.bounds.max:F2})"));
                sb.AppendLine($"    * {ch.name}: vis=[{visInfo}] | col=[{colInfo}]");
            }
        }

        static void Capture(string path, Vector3 pos, Vector3 lookAt, bool ortho, float orthoSize, float fov, int w, int h)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var camGo = new GameObject("__TempAuditCam__") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var prev = RenderTexture.active;
            try
            {
                var cam = camGo.AddComponent<Camera>();
                cam.transform.position = pos;
                cam.transform.LookAt(lookAt, ortho ? Vector3.forward : Vector3.up);
                cam.orthographic = ortho;
                cam.orthographicSize = orthoSize;
                cam.fieldOfView = fov;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 200f;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
            }
            finally
            {
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }
}
