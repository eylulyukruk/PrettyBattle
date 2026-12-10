using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text;
var sb = new StringBuilder();
foreach (var t in Object.FindObjectsByType<TeamMember>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(x=>x.teamID).ThenBy(x=>x.name)) {
  var h = t.GetComponent<Health>(); var a = t.GetComponent<NavMeshAgent>(); var ai = t.GetComponent<EnemyAI>(); var cc = t.GetComponent<CharacterController>();
  sb.AppendLine($"{t.name} team={t.teamID} active={t.gameObject.activeInHierarchy} pos={t.transform.position:F2} hp={(h!=null?h.CurrentHealth.ToString("F0"):"-")} agent={(a!=null? (a.isOnNavMesh?"onNav":"OFFNAV"):"-")} ai={(ai!=null&&ai.enabled)} cc={(cc!=null?cc.slopeLimit+"/"+cc.stepOffset:"-")}");
}
sb.AppendLine("MatchManager roundOver=" + (MatchManager.Instance!=null && MatchManager.Instance.IsRoundOver));
sb.AppendLine("res=" + Screen.width + "x" + Screen.height + " vsync=" + QualitySettings.vSyncCount + " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] + " targetFps=" + Application.targetFrameRate);
return sb.ToString();

