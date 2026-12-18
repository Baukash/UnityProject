using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Blinkstrike
{
    public class Hud : MonoBehaviour
    {
        private static readonly Color CrosshairColor = new Color(1f, 1f, 1f, 0.85f);
        private static readonly Color HitColor = new Color(1f, 0.25f, 0.25f, 1f);

        private GameManager _game;
        private PlayerController _player;
        private Text _dashText, _teleportText;
        private Text _ammoText;
        private HitscanWeapon _weapon;
        private TeleportAbility _teleport;
        private Font _font;
        private Text _timerText;
        private Text _enemiesText;
        private Text _messageText;
        private Text _subText;
        private Image _overlay;
        private Image[] _crosshair;
        private float _hitTimer;
        private Grunt[] _snipers;
        private Image[] _lockBackgrounds;
        private Image[] _lockBars;
        private Text[] _lockLabels;

        private void Start()
        {
            _game = GameManager.Instance;
            _player = FindAnyObjectByType<PlayerController>();
            _font = LoadFont();
            BuildUi();

            if (_game != null)
            {
                _game.StateChanged += OnStateChanged;
                _game.EnemyCountChanged += RefreshEnemies;
            }

            _weapon = FindAnyObjectByType<HitscanWeapon>();
            if (_weapon != null) _weapon.EnemyHit += OnEnemyHit;

            RefreshEnemies();
        }

        private void OnDestroy()
        {
            if (_weapon != null) _weapon.EnemyHit -= OnEnemyHit;
            if (_game != null)
            {
                _game.StateChanged -= OnStateChanged;
                _game.EnemyCountChanged -= RefreshEnemies;
            }
        }

        private void Update()
        {
            if (_game != null) _timerText.text = FormatTime(_game.ElapsedTime);

            if (_hitTimer > 0f)
            {
                _hitTimer -= Time.deltaTime;
                SetCrosshairColor(_hitTimer > 0f ? HitColor : CrosshairColor);
            }
        }

        private void LateUpdate()
        {
            var slot = _weapon != null ? _weapon.CurrentSlot : null;
            _ammoText.enabled = slot != null && slot.MagazineSize > 0 && GameManager.IsPlaying;
            if (_ammoText.enabled)
            {
                float remaining = slot.ReloadUntil - Time.time;
                _ammoText.text = remaining > 0
                    ? $"{slot.Name}   RELOADING   {Mathf.CeilToInt(remaining * 10) / 10f:0.0}s"
                    : $"{slot.Name}   {slot.Ammo} / {slot.MagazineSize}";
                _ammoText.color = slot.Ammo <= 5 ? new Color(1f, .62f, .2f) : Color.white;
            }
            if (_player != null && _dashText != null)
            {
                _dashText.text = $"{Controls.Label(Command.Dash)}  DASH  {_player.DashCharges}/{_player.MaxDashCharges}";
                _dashText.color = _player.DashCharges > 0 ? Color.cyan : Color.gray;
            }
            if (_teleport != null)
            {
                _teleportText.text = Controls.Label(Command.Teleport) + (_teleport.HasPoint ? "  TELEPORT READY" : "  TELEPORT  /  NO TARGET");
                _teleportText.color = _teleport.HasPoint ? Color.cyan : Color.gray;
            }
            if (_snipers == null) return;
            int row = 0;
            for (int i = 0; i < _snipers.Length; i++)
            {
                Grunt sniper = _snipers[i];
                bool locked = sniper != null && sniper.IsLocking;
                _lockBackgrounds[i].gameObject.SetActive(locked);
                if (!locked) continue;
                _lockBackgrounds[i].rectTransform.anchoredPosition = new Vector2(0, -155 - row++ * 65);
                _lockBars[i].rectTransform.anchorMax = new Vector2(sniper.LockProgress, 1);
                _lockLabels[i].text = $"SNIPER {i + 1} LOCK  {sniper.LockSecondsRemaining:0.0}s";
            }
        }

        // ---------- Events ----------

        private void OnEnemyHit(bool killed)
        {
            _hitTimer = killed ? 0.25f : 0.1f;
            SetCrosshairColor(HitColor);
        }

        private void RefreshEnemies()
        {
            if (_game == null) return;
            _enemiesText.text = $"ENEMIES  {_game.EnemiesAlive}/{_game.EnemiesTotal}";
        }

        private void OnStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Lost:
                    _overlay.color = new Color(0.8f, 0.05f, 0.05f, 0.3f);
                    _messageText.text = "YOU DIED";
                    _messageText.color = new Color(1f, 0.3f, 0.3f);
                    _subText.text = Controls.Label(Command.Restart) + "  restart   |   Esc  menu";
                    break;

                case GameState.Won:
                    _overlay.color = new Color(0.1f, 0.3f, 0.9f, 0.2f);
                    _messageText.text = "LEVEL CLEAR";
                    _messageText.color = new Color(0.4f, 0.8f, 1f);
                    bool hasNext = GameProgress.HasNext(GameProgress.CurrentIndex());
_subText.text = "Time " + FormatTime(_game.ElapsedTime) + "\n" + (hasNext ? Controls.Label(Command.Next) + "  next level   |   " : "") + Controls.Label(Command.Restart) + "  replay   |   Esc  menu";
                    break;
            }
        }

        // ---------- UI construction ----------

        private void BuildUi()
        {
            var canvasObject = new GameObject("HudCanvas");
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var root = StretchedDisplay.Layout(canvasObject);
            _ammoText = CreateText("Magazine", root, "", 34, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.zero, new Vector2(35, 30), new Vector2(650, 55));

            _dashText = CreateText("DashCharges", root, "SHIFT  DASH  3/3", 30, TextAnchor.MiddleRight,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-35, 30), new Vector2(460, 55));

            _teleport = FindAnyObjectByType<TeleportAbility>();
            _teleportText = CreateText("Teleport", root, "", 28, TextAnchor.MiddleRight,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-35, 90), new Vector2(680, 50));

            _overlay = CreateImage("Overlay", root, Color.clear);
            Stretch(_overlay.rectTransform);

            _crosshair = new[]
            {
                CreateCrosshairPart(root, Vector2.zero, new Vector2(4f, 4f)),          // centre dot
                CreateCrosshairPart(root, new Vector2(0f, 12f), new Vector2(2f, 9f)),  // top
                CreateCrosshairPart(root, new Vector2(0f, -12f), new Vector2(2f, 9f)), // bottom
                CreateCrosshairPart(root, new Vector2(-12f, 0f), new Vector2(9f, 2f)), // left
                CreateCrosshairPart(root, new Vector2(12f, 0f), new Vector2(9f, 2f)),  // right
            };

            _timerText = CreateText("Timer", root, "00:00.00", 48, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(500f, 70f));

            _enemiesText = CreateText("Enemies", root, "ENEMIES", 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(500f, 60f));

            _messageText = CreateText("Message", root, "", 110, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1400f, 160f));
            _messageText.fontStyle = FontStyle.Bold;

            _snipers = System.Array.FindAll(FindObjectsByType<Grunt>(FindObjectsSortMode.InstanceID), enemy => enemy.Kind == EnemyKind.Sniper);
            _lockBackgrounds = new Image[_snipers.Length];
            _lockBars = new Image[_snipers.Length];
            _lockLabels = new Text[_snipers.Length];
            for (int i = 0; i < _snipers.Length; i++)
            {
                Image background = CreateImage("SniperLock" + i, root, new Color(.15f, 0, 0, .85f));
                var rt = background.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1f);
                rt.pivot = new Vector2(.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -155 - i * 65);
                rt.sizeDelta = new Vector2(420, 10);
                Image bar = CreateImage("Countdown", rt, Color.red);
                bar.rectTransform.anchorMin = Vector2.zero;
                bar.rectTransform.anchorMax = new Vector2(0, 1);
                bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
                Text label = CreateText("LockWarning", rt, "", 24, TextAnchor.MiddleCenter,
                    new Vector2(.5f, 1), new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(600, 30));
                label.color = new Color(1f, .2f, .2f);
                _lockBackgrounds[i] = background;
                _lockBars[i] = bar;
                _lockLabels[i] = label;
                background.gameObject.SetActive(false);
            }

            _subText = CreateText("SubMessage", root, "", 48, TextAnchor.UpperCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1400f, 160f));
        }

        private Image CreateCrosshairPart(RectTransform parent, Vector2 position, Vector2 size)
        {
            Image image = CreateImage("Crosshair", parent, CrosshairColor);
            RectTransform rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return image;
        }

        private void SetCrosshairColor(Color color)
        {
            foreach (Image part in _crosshair) part.color = color;
        }

        private static Image CreateImage(string objectName, Transform parent, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text CreateText(string objectName, Transform parent, string content, int fontSize,
            TextAnchor alignment, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            var text = go.GetComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = content;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);

            return text;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Font LoadFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            return font;
        }

        private static string FormatTime(float seconds)
        {
            int minutes = (int)(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00.00}", minutes, rest);
        }
    }
}
