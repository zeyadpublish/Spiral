// Spiral Nightmares - the only UI in the game: one tiny white hand icon shown on approach.
// The icon is a runtime-drawn UI texture (screen-space), not a 3D prop.
using UnityEngine;
using UnityEngine.UI;

namespace SpiralNightmares
{
    public class SNHandPrompt : MonoBehaviour
    {
        static SNHandPrompt inst;
        RectTransform icon;
        Canvas canvas;
        bool shown;
        Vector3 world;

        public static SNHandPrompt Get()
        {
            if (inst) return inst;
            var go = new GameObject("SN_HandPrompt_UI");
            inst = go.AddComponent<SNHandPrompt>();
            inst.Build();
            return inst;
        }

        public bool Visible => shown;

        void Build()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var ig = new GameObject("HandIcon");
            ig.transform.SetParent(transform, false);
            var img = ig.AddComponent<Image>();
            img.sprite = Sprite.Create(DrawHand(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
            img.color = Color.white;
            img.raycastTarget = false;
            icon = ig.GetComponent<RectTransform>();
            icon.sizeDelta = new Vector2(26, 26); // tiny
            ig.SetActive(false);
        }

        public void ShowAt(Vector3 w) { world = w; shown = true; }
        public void Hide() { shown = false; if (icon) icon.gameObject.SetActive(false); }

        void LateUpdate()
        {
            if (!icon) return;
            var cam = Camera.main;
            if (!shown || !cam) { icon.gameObject.SetActive(false); return; }
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0) { icon.gameObject.SetActive(false); return; }
            icon.gameObject.SetActive(true);
            icon.position = sp;
        }

        static Texture2D DrawHand()
        {
            int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            // simple open-palm silhouette: palm oval + four fingers + thumb
            void Disc(float cx, float cy, float r) { for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) { float dx = x + 0.5f - cx, dy = y + 0.5f - cy; if (dx * dx + dy * dy <= r * r) px[y * s + x] = Color.white; } }
            void Capsule(float x0, float y0, float x1, float y1, float r)
            {
                for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f), a = new Vector2(x0, y0), b = new Vector2(x1, y1);
                    Vector2 ab = b - a; float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    if ((p - (a + ab * tt)).sqrMagnitude <= r * r) px[y * s + x] = Color.white;
                }
            }
            Disc(32, 24, 14);
            Capsule(21, 30, 19, 45, 3.6f);
            Capsule(28, 34, 27, 53, 3.8f);
            Capsule(36, 34, 37, 54, 3.8f);
            Capsule(43, 31, 46, 47, 3.6f);
            Capsule(20, 22, 10, 31, 4f);
            Capsule(28, 12, 36, 12, 6f);
            t.SetPixels(px); t.Apply();
            return t;
        }
    }
}
