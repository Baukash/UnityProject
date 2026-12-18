using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blinkstrike
{
    /// <summary>Short banner at the start of a level that unlocks a new weapon.</summary>
    public class WeaponUnlockNotice : MonoBehaviour
    {
        private struct Entry { public string Name; public int LevelIndex; public int Key; }

        // LevelIndex считается с нуля: 1 = Level_2, 3 = Level_4
        private static readonly Entry[] Entries =
        {
            new Entry { Name = "SMG",     LevelIndex = 1, Key = 2 },
            new Entry { Name = "SHOTGUN", LevelIndex = 3, Key = 3 },
        };

        private const float Delay = 0.5f, FadeIn = .5f, Hold = 0.5f, FadeOut = 1f;

        private string _name;
        private int _key;
        private float _t;
        private GUIStyle _small, _big, _hint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded += (scene, mode) =>
            {
                if (mode != LoadSceneMode.Single || GameProgress.UnlockAll) return;
                int level = System.Array.IndexOf(GameProgress.Levels, scene.name);
                foreach (var e in Entries)
                {
                    if (e.LevelIndex != level) continue;
                    var go = new GameObject("WeaponUnlockNotice");
                    var n = go.AddComponent<WeaponUnlockNotice>();
                    n._name = e.Name;
                    n._key = e.Key;
                    return;
                }
            };
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t > Delay + FadeIn + Hold + FadeOut) Destroy(gameObject);
        }

        private void OnGUI()
        {
            float a = Mathf.Clamp01((_t - Delay) / FadeIn) * Mathf.Clamp01((Delay + FadeIn + Hold + FadeOut - _t) / FadeOut);
            if (a <= 0f) return;
            if (_big == null) BuildStyles();

            float k = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            float w = Screen.width / k;
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);

            Draw(new Rect(0, 640, w, 40), "NEW WEAPON UNLOCKED", _small);
            Draw(new Rect(0, 680, w, 110), _name, _big);
            Draw(new Rect(0, 795, w, 40), "Press " + _key + " or mouse wheel to switch", _hint);

            GUI.color = old;
            GUI.matrix = Matrix4x4.identity;
        }

        private static void Draw(Rect r, string text, GUIStyle style)
        {
            Color c = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, .8f * GUI.color.a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }

        private void BuildStyles()
        {
            _small = Style(30, new Color(.4f, .8f, 1f));
            _big = Style(96, Color.white);
            _hint = Style(28, new Color(.6f, .75f, 1f));
        }

        private static GUIStyle Style(int size, Color color)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            s.normal.textColor = color;
            return s;
        }
    }
}