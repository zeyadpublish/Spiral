using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SNGB6EModels
{
    static void Shot(Camera cam, string path, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var names = Directory.GetFiles("Assets/SpiralNightmares/Models/Chapter1", "*.fbx").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x).ToList();
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.9f, 0.2f, 0.9f);
        cam.orthographic = true;
        int i = 0;
        foreach (var n in names)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SpiralNightmares/Models/Chapter1/" + n + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { Object.DestroyImmediate(go); continue; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            cam.orthographicSize = b.extents.magnitude * 1.05f;
            int k = 0;
            foreach (var d in new[] { new Vector3(1, 0.5f, -1), new Vector3(-1, 0.5f, 1) })
            {
                cam.transform.position = b.center + d.normalized * (b.extents.magnitude * 4 + 5);
                cam.transform.LookAt(b.center);
                Shot(cam, "/workspace/spiral-nightmares/_gb6e/models/" + n + "_" + k + ".png", 400, 400);
                k++;
            }
            Object.DestroyImmediate(go);
            i++;
        }
        EditorApplication.Exit(0);
    }
}
