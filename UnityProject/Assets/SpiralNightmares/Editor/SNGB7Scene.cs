using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB7Scene
{
    static string P(Transform t){ string p=t.name; while(t.parent){t=t.parent;p=t.name+"/"+p;} return p; }
    static Bounds WB(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }
    public static void Run()
    {
        var sb = new StringBuilder();
        foreach (var sp in Directory.GetFiles("Assets/SpiralNightmares/Scenes", "*.unity"))
        {
            var scene = EditorSceneManager.OpenScene(sp);
            bool dirty = false;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                if (!mf.sharedMesh || Path.GetFileName(AssetDatabase.GetAssetPath(mf.sharedMesh)) != "OG_Urn.fbx") continue;
                var old = mf.gameObject;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SpiralNightmares/Models/Chapter1/SH_urn.fbx");
                var ob = WB(old);
                var nu = (GameObject)PrefabUtility.InstantiatePrefab(src);
                nu.name = old.name + "_SH";
                nu.transform.SetParent(old.transform.parent, true);
                nu.transform.rotation = Quaternion.identity;
                var nb = WB(nu);
                float k = ob.size.y / Mathf.Max(0.01f, nb.size.y);
                nu.transform.localScale = nu.transform.localScale * k;
                nb = WB(nu);
                nu.transform.position += new Vector3(ob.center.x - nb.center.x, ob.min.y - nb.min.y, ob.center.z - nb.center.z);
                foreach (var r in nu.GetComponentsInChildren<MeshFilter>()) if (r.sharedMesh && r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.sharedMesh;
                sb.AppendLine($"{Path.GetFileName(sp)}: replaced {P(old.transform)} (OG_Urn, h={ob.size.y:F2}) with SH_urn at {nu.transform.position.ToString("F2")} scale k={k:F2}");
                old.SetActive(false);
                dirty = true;
            }
            if (dirty) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("/workspace/spiral-nightmares/_gb7/scene.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
