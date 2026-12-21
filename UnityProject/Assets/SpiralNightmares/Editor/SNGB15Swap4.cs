using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class SNGB15Swap4
{
    static StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }
    static Bounds WB(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static GameObject Find(string name)
    { foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == name) return t.gameObject; return null; }
    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SpiralNightmares/Scenes/SN_Ch1_Act1_SunkenNecropolis.unity");
            var c = Find("GraveTable_R2_Coffin_GB15");
            var ob = new Bounds(new Vector3(22.50f, 0.45f, 1.80f), new Vector3(2.00f, 0.90f, 1.02f));
            c.transform.localScale = Vector3.one * 0.3333f;
            L("before " + WB(c).size.ToString("F2") + " rot=" + c.transform.rotation.eulerAngles.ToString("F0"));
            // material: same as Coffin_R4_GB15
            var ref4 = Find("Coffin_R4_GB15");
            Material m = ref4 ? ref4.GetComponentsInChildren<Renderer>(true)[0].sharedMaterial : null;
            L("ref mat " + (m ? m.name + " tex=" + (m.mainTexture ? m.mainTexture.name : "none") : "null"));
            if (m) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; }
            // find rotation that lies flat: try rotating around local axes
            var baseRot = c.transform.rotation;
            Quaternion best = baseRot; float bestScore = float.MaxValue;
            foreach (var e in new[] { new Vector3(0,0,0), new Vector3(90,0,0), new Vector3(-90,0,0), new Vector3(0,0,90), new Vector3(0,0,-90), new Vector3(180,0,0) })
            {
                c.transform.rotation = baseRot * Quaternion.Euler(e);
                var s = WB(c).size;
                float score = s.y; // want smallest height
                L("  try " + e + " size=" + s.ToString("F2"));
                if (score < bestScore - 0.001f) { bestScore = score; best = c.transform.rotation; }
            }
            c.transform.rotation = best;
            c.transform.rotation = Quaternion.AngleAxis(180f, c.transform.right) * c.transform.rotation;
            L("flipped " + WB(c).size.ToString("F2"));
            // scale to grave table length
            var cb = WB(c);
            float oldLen = Mathf.Max(ob.size.x, ob.size.z), newLen = Mathf.Max(cb.size.x, cb.size.z);
            c.transform.localScale *= oldLen / newLen;
            cb = WB(c);
            if ((cb.size.x >= cb.size.z) != (ob.size.x >= ob.size.z)) c.transform.rotation = Quaternion.Euler(0, 90f, 0) * c.transform.rotation;
            cb = WB(c);
            c.transform.position += new Vector3(ob.center.x - cb.center.x, ob.min.y - cb.min.y, ob.center.z - cb.center.z);
            L("after " + WB(c).center.ToString("F2") + "/" + WB(c).size.ToString("F2") + " rot=" + c.transform.rotation.eulerAngles.ToString("F0"));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            L("SAVED");
        }
        catch (System.Exception e) { L("EX " + e); }
        File.WriteAllText("/workspace/spiral-nightmares/_gb15/swap4.log", sb.ToString());
        EditorApplication.Exit(0);
    }
}
