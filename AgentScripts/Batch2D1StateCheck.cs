var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var root = UnityEngine.GameObject.Find("CrystalGardenArena");
var sb = new System.Text.StringBuilder();
sb.AppendLine($"scene={s.path} dirty={s.isDirty}");
for (int i=0;i<root.transform.childCount;i++) sb.AppendLine(root.transform.GetChild(i).name);
foreach (var n in new[]{"10_Batch2D_ExteriorNature","10_Batch2D1_TeamIdentityBanners","11_Batch2D_ArchitectureDressing"}) sb.AppendLine(n+" exists="+(UnityEngine.GameObject.Find("CrystalGardenArena/"+n)!=null));
sb.AppendLine("CoverIvy="+UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).Count(t=>t.name.StartsWith("CoverIvy_")));
return sb.ToString();
