using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Blinkstrike
{
    /// <summary>Runtime-built main menu: Play/Continue, Level Select, Controls, Quit.</summary>
    public class MainMenu : MonoBehaviour
    {
        private static readonly Color Bg = new Color(0.03f, 0.05f, 0.12f);
        private static readonly Color Accent = new Color(1f, 0.28f, 0.28f);
        private static readonly Color Soft = new Color(0.6f, 0.75f, 1f);

        private Font _font;
        private GameObject _main, _levels, _controls;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            EnsureEventSystem();
            BuildUi();
            Show(_main);
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        // ---------- Construction ----------
        private void BuildUi()
        {
            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Background
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)bg.transform);
            bg.GetComponent<Image>().color = Bg;
            bg.GetComponent<Image>().raycastTarget = false;

            // Title (always visible)
            Text(canvasGo.transform, "BLINKSTRIKE", 150, new Vector2(0, 340), new Vector2(1400, 200), TextAnchor.MiddleCenter, Accent);
            Text(canvasGo.transform, "Minimalist first-person shooter", 38, new Vector2(0, 240), new Vector2(1400, 60), TextAnchor.MiddleCenter, Soft);

            _main = Panel(canvasGo.transform, "MainPanel");
            _levels = Panel(canvasGo.transform, "LevelsPanel");
            _controls = Panel(canvasGo.transform, "ControlsPanel");

            BuildMain();
            BuildLevels();
            BuildControls();
        }

        private void BuildMain()
        {
            int idx = GameProgress.ContinueIndex();
            string playLabel = GameProgress.UnlockedCount > 1 ? "CONTINUE  (LEVEL " + (idx + 1) + ")" : "PLAY";

            Button(_main.transform, playLabel, new Vector2(0, 90), new Vector2(620, 90), () => GameProgress.Load(idx), GameProgress.Exists(idx));
            Button(_main.transform, "LEVEL SELECT", new Vector2(0, -20), new Vector2(620, 90), () => Show(_levels));
            Button(_main.transform, "CONTROLS", new Vector2(0, -130), new Vector2(620, 90), () => Show(_controls));
            Button(_main.transform, "QUIT", new Vector2(0, -240), new Vector2(620, 90), Quit);
        }

        private void BuildLevels()
        {
            Text(_levels.transform, "SELECT LEVEL", 60, new Vector2(0, 130), new Vector2(1200, 80), TextAnchor.MiddleCenter, Color.white);

            for (int i = 0; i < GameProgress.Levels.Length; i++)
            {
                int level = i;
                bool exists = GameProgress.Exists(i);
                bool unlocked = GameProgress.IsUnlocked(i);
                string label = "LEVEL " + (i + 1) + (!exists ? "\nSOON" : !unlocked ? "\nLOCKED" : "");
                float x = (i - 2) * 330f;
                Button(_levels.transform, label, new Vector2(x, -20), new Vector2(300, 170), () => GameProgress.Load(level), exists && unlocked);
            }

            Button(_levels.transform, "BACK", new Vector2(0, -230), new Vector2(420, 80), () => Show(_main));
        }

        private void BuildControls()
        {
            Text(_controls.transform,
                "WASD  -  move\nMouse  -  look\nSpace  -  jump\nShift  -  sprint\nLeft mouse  -  shoot\nR  -  restart level\nEsc  -  back to menu\n\nKill every enemy, then reach the glowing exit.",
                44, new Vector2(0, 0), new Vector2(1300, 560), TextAnchor.MiddleCenter, Color.white);
            Button(_controls.transform, "BACK", new Vector2(0, -330), new Vector2(420, 80), () => Show(_main));
        }

        private void Show(GameObject panel)
        {
            _main.SetActive(panel == _main);
            _levels.SetActive(panel == _levels);
            _controls.SetActive(panel == _controls);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- UI helpers ----------
        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static GameObject Panel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            return go;
        }

        private Text Text(Transform parent, string text, int size, Vector2 pos, Vector2 box, TextAnchor anchor, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = box;
            rt.anchoredPosition = pos;
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Button Button(Transform parent, string label, Vector2 pos, Vector2 size,
                              UnityEngine.Events.UnityAction onClick, bool interactable = true)
        {
            var go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var img = go.GetComponent<Image>();
            img.color = Color.white;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = new Color(0.08f, 0.13f, 0.28f);
            colors.highlightedColor = new Color(0.16f, 0.27f, 0.55f);
            colors.pressedColor = new Color(0.25f, 0.4f, 0.75f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.05f, 0.07f, 0.13f);
            btn.colors = colors;
            btn.interactable = interactable;
            if (onClick != null) btn.onClick.AddListener(onClick);

            Text(go.transform, label, 40, Vector2.zero, size, TextAnchor.MiddleCenter,
                 interactable ? Color.white : new Color(1f, 1f, 1f, 0.3f));
            return btn;
        }
    }
}