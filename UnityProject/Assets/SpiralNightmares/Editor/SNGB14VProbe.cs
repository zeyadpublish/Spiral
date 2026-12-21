using System.IO; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB14VProbe {
 static StringBuilder sb = new StringBuilder();
 static string P(Transform t){ string s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) {
   if (t.name=="Held_Bow" || t.name.ToLower().Contains("bow")) {
    sb.AppendLine("BOWROOT "+P(t)+" active="+t.gameObject.activeInHierarchy+" wpos="+t.position.ToString("F3")+" lscale="+t.localScale.ToString("F3")+" lossy="+t.lossyScale.ToString("F3"));
    foreach (var c in t.GetComponentsInChildren<Transform>(true)) {
     var r = c.GetComponent<Renderer>();
     sb.AppendLine("  "+P(c)+" act="+c.gameObject.activeSelf+" lp="+c.localPosition.ToString("F3")+" lr="+c.localRotation.eulerAngles.ToString("F1")+" ls="+c.localScale.ToString("F3")+(r?(" R="+r.GetType().Name+" en="+r.enabled+" b.c="+r.bounds.center.ToString("F3")+" b.s="+r.bounds.size.ToString("F3")+" mats="+string.Join("|",System.Array.ConvertAll(r.sharedMaterials,m=>m?m.name:"null"))):""));
     var mf=c.GetComponent<MeshFilter>(); if(mf&&mf.sharedMesh) sb.AppendLine("     mesh "+mf.sharedMesh.name+" mb.c="+mf.sharedMesh.bounds.center.ToString("F3")+" mb.s="+mf.sharedMesh.bounds.size.ToString("F3"));
     if (c.GetComponent<Camera>()) sb.AppendLine("     CAMERA on "+c.name);
     if (c.GetComponent<Light>()) sb.AppendLine("     LIGHT on "+c.name);
    }
   }
  }
  foreach (var b in Object.FindObjectsByType<SpiralNightmares.SNBowCarry>(FindObjectsInactive.Include)) sb.AppendLine("SNBowCarry on "+P(b.transform));
  File.WriteAllText("/workspace/spiral-nightmares/_gb14v/probe_edit.txt", sb.ToString());
  EditorApplication.Exit(0);
 }
}
