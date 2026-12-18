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
        private GameObject _main, _levels, _confirmReset;
        private OptionsPanel options;
        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            EnsureEventSystem();
            options = gameObject.AddComponent<OptionsPanel>();
            BuildUi();
            Show(_main);
        }

        internal static void EnsureEventSystem()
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
            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var root = StretchedDisplay.Layout(canvasGo);

            // Background
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(root, false);
            Stretch((RectTransform)bg.transform);
            bg.GetComponent<Image>().color = new Color(Bg.r, Bg.g, Bg.b, 0.45f);
            bg.GetComponent<Image>().raycastTarget = false;

            
            var title = Text(root, "BLINKSTRIKE", 150, new Vector2(0, 340), new Vector2(1400, 200), TextAnchor.MiddleCenter, Accent);
            var glow = title.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(1f, .15f, .15f, .35f);
            glow.effectDistance = new Vector2(4, -4);
            title.gameObject.AddComponent<UiPulse>();
            Text(root, "Minimalist first-person shooter", 38, new Vector2(0, 240), new Vector2(1400, 60), TextAnchor.MiddleCenter, Soft);

            _main = Panel(root, "MainPanel");
            _levels = Panel(root, "LevelsPanel");
            _confirmReset = Panel(root, "ConfirmReset");

            BuildMain();
            BuildLevels();
            BuildReset();
        }

        private void BuildMain()
        {
            int idx = GameProgress.ContinueIndex();
            string playLabel = GameProgress.UnlockedCount > 1 ? "CONTINUE  (LEVEL " + (idx + 1) + ")" : "PLAY";

            Button(_main.transform, playLabel, new Vector2(0, 90), new Vector2(620, 90), () => ScreenFader.Run(() => GameProgress.Load(idx)), GameProgress.Exists(idx));
            Button(_main.transform, "LEVEL SELECT", new Vector2(0, -20), new Vector2(620, 90), () => Show(_levels));
            Button(_main.transform, "SETTINGS", new Vector2(0, -130), new Vector2(620, 90), () => options.OpenSettings());
            Button(_main.transform, "RESET PROGRESS", new Vector2(0, -240), new Vector2(620, 90), () => Show(_confirmReset));
            Button(_main.transform, "QUIT", new Vector2(0, -350), new Vector2(620, 90), Quit);
        }

        private void BuildReset()
        {
            var panel = _confirmReset.transform;
            Text(panel, "RESET PROGRESS?", 60, new Vector2(0, 90), new Vector2(1200, 90), TextAnchor.MiddleCenter, Accent);
            Text(panel, "Only Level 1 will stay unlocked. All level times will be erased.\nYour settings will stay the same. This cannot be undone.",
                34, new Vector2(0, -40), new Vector2(1440, 125), TextAnchor.MiddleCenter, Color.white);
            Button(panel, "CANCEL", new Vector2(-245, -205), new Vector2(450, 90), () => Show(_main));
            var reset = Button(panel, "YES, RESET", new Vector2(245, -205), new Vector2(450, 90), () =>
            {
                GameProgress.ResetProgress();
                GameProgress.LoadMenu();
            });
            reset.GetComponentInChildren<Text>().color = Accent;
        }

        private void Update()
        {
            if (_confirmReset.activeSelf && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Show(_main);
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
                if (unlocked && GameProgress.Best(i) > 0)
                    label += $"\nBest {GameProgress.Best(i):0.00}s\nLast {GameProgress.Last(i):0.00}s";
                float x = (i - 2) * 330f;
                Button(_levels.transform, label, new Vector2(x, -20), new Vector2(300, 170), () => ScreenFader.Run(() => GameProgress.Load(level)), exists && unlocked);
            }

            Button(_levels.transform, "BACK", new Vector2(0, -230), new Vector2(420, 80), () => Show(_main));
        }

        private void Show(GameObject panel)
        {
            EventSystem.current?.SetSelectedGameObject(null);
            _main.SetActive(panel == _main);
            _levels.SetActive(panel == _levels);
            _confirmReset.SetActive(panel == _confirmReset);
        }

        internal static void Quit()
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
            go.AddComponent<ButtonFx>();

            var colors = btn.colors;
            colors.normalColor = new Color(0.08f, 0.13f, 0.28f);
            colors.highlightedColor = new Color(0.16f, 0.27f, 0.55f);
            colors.pressedColor = new Color(0.25f, 0.4f, 0.75f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.05f, 0.07f, 0.13f);
            btn.colors = colors;
            btn.interactable = interactable;
            if (onClick != null) btn.onClick.AddListener(onClick);

            Text(go.transform, label, size.y > 120 ? 32 : 40, Vector2.zero, size, TextAnchor.MiddleCenter,
                 interactable ? Color.white : new Color(1f, 1f, 1f, 0.3f));
            return btn;
        }
    }
}
