using UnityEngine;
using UnityEngine.UI;

namespace Blinkstrike
{
    // Keep the physical output at desktop size. A 4:3 backbuffer in borderless
    // fullscreen would be letterboxed by Unity before it reaches the monitor.
    public sealed class StretchedDisplay : MonoBehaviour
    {
        const string Key = "Blinkstrike.Display.Resolution";
        static readonly Vector2Int[] Modes = {
            new Vector2Int(1920,1080), new Vector2Int(1600,900), new Vector2Int(1280,720),
            new Vector2Int(1440,1080), new Vector2Int(1280,960), new Vector2Int(1024,768),
            new Vector2Int(1280,1024), new Vector2Int(1680,1050), new Vector2Int(2560,1440)
        };
        static int index;
        static Vector2Int Size => Modes[index];
        public static string Label => $"{Size.x} x {Size.y}   STRETCHED";
        public static void Cycle(int step) => index = (index + step + Modes.Length) % Modes.Length;
        public static void ResetMode() => index = 0;
        public static void Save() => PlayerPrefs.SetInt(Key, index);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            index = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Modes.Length - 1);
#if UNITY_STANDALONE && !UNITY_EDITOR
            var desktop = Screen.currentResolution;
            Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
#endif
        }

        RectTransform layout;
        Camera source, output;
        RawImage image;
        RenderTexture frame;
        Vector2Int lastScreen, lastMode;

        public static RectTransform Layout(GameObject canvas)
        {
            var root = (RectTransform)new GameObject("Layout", typeof(RectTransform)).transform;
            root.SetParent(canvas.transform, false);
            var display = canvas.AddComponent<StretchedDisplay>();
            display.layout = root;
            display.LateUpdate();
            return root;
        }

        public static void Attach(Camera camera)
        {
            var display = camera.gameObject.AddComponent<StretchedDisplay>();
            display.source = camera;
            display.LateUpdate();
        }

        void LateUpdate()
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (screen.x <= 0 || screen.y <= 0 || (screen == lastScreen && Size == lastMode)) return;
            lastScreen = screen;
            lastMode = Size;
            if (layout != null)
            {
                // Fit the 1080p design inside the selected mode, then stretch both
                // axes independently. Unity raycasts use this same transform.
                float fit = Mathf.Min(Size.x / 1920f, Size.y / 1080f);
                layout.sizeDelta = (Vector2)Size / fit;
                layout.localScale = new Vector3(screen.x * fit / Size.x, screen.y * fit / Size.y, 1);
                return;
            }
            if (!source) return;
            ReleaseFrame();
            if (screen == Size)
            {
                if (output) output.gameObject.SetActive(false);
                return;
            }
            if (!output)
            {
                var go = new GameObject("Fullscreen output", typeof(Camera));
                go.transform.SetParent(transform, false);
                output = go.GetComponent<Camera>();
                output.cullingMask = 0;
                output.depth = source.depth + 1;
                output.clearFlags = CameraClearFlags.SolidColor;
                output.backgroundColor = Color.black;
                output.allowHDR = output.allowMSAA = false;
                var canvas = new GameObject("Frame", typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(go.transform, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = -100;
                image = new GameObject("Stretch", typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(canvas.transform, false);
                image.raycastTarget = false;
                image.rectTransform.anchorMin = Vector2.zero;
                image.rectTransform.anchorMax = Vector2.one;
                image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            }
            output.gameObject.SetActive(true);
            frame = new RenderTexture(Size.x, Size.y, 24, RenderTextureFormat.ARGB32)
                { name = "Blinkstrike Frame", filterMode = FilterMode.Bilinear };
            source.targetTexture = frame;
            source.aspect = Size.x / (float)Size.y;
            image.texture = frame;
        }

        void OnDestroy() => ReleaseFrame();
        void ReleaseFrame()
        {
            if (!frame) return;
            if (source) { source.targetTexture = null; source.ResetAspect(); }
            if (image) image.texture = null;
            frame.Release();
            Destroy(frame);
            frame = null;
        }
    }
}
