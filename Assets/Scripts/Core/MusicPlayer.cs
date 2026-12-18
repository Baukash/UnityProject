using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blinkstrike
{
    public class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip _clip;

        [Header("Menu section (seconds)")]
        [SerializeField] private float _menuStart = 0f;
        [SerializeField] private float _menuEnd = 40f;

        [Header("Level section (seconds)")]
        [SerializeField] private float _levelStart = 90f;
        [SerializeField] private float _levelEnd = 150f;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float _level = .5f;
        [SerializeField] private float _crossfade = .7f;     // смена секции при переходе сцены
        [SerializeField] private float _loopFade = .4f;      // мягкий стык в точке зацикливания

        private static MusicPlayer _instance;
        private AudioSource _src;
        private float _start, _end;
        private bool _isMenu;
        private float _mult = 1f;       // множитель кроссфейда
        private bool _switching;
        private bool _pendingMenu;

        private void Awake()
        {
            if (_instance != null) { Destroy(gameObject); return; }   // при возврате в меню дубль не нужен
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _src = gameObject.AddComponent<AudioSource>();
            _src.clip = _clip;
            _src.loop = false;
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            _src.ignoreListenerPause = true;   // музыка не замолкает на паузе/в настройках
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            if (_instance != this || _clip == null) return;
            ApplySection(SceneManager.GetActiveScene().name == GameProgress.MenuScene);
            _src.Play();
        }

        private void OnDestroy()
        {
            if (_instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            bool menu = s.name == GameProgress.MenuScene;
            if (menu == _isMenu) return;      // секция та же, музыка идёт дальше
            _pendingMenu = menu;
            _switching = true;
        }

        private void ApplySection(bool menu)
        {
            _isMenu = menu;
            _start = menu ? _menuStart : _levelStart;
            _end = menu ? _menuEnd : _levelEnd;
            _src.time = Mathf.Clamp(_start, 0f, _clip.length - .1f);
        }

        private void Update()
        {
            if (_clip == null || _src == null) return;
            float dt = Time.unscaledDeltaTime;

            if (_switching)
            {
                _mult -= dt / _crossfade;
                if (_mult <= 0f)
                {
                    _mult = 0f;
                    ApplySection(_pendingMenu);
                    _switching = false;
                    if (!_src.isPlaying) _src.Play();
                }
            }
            else _mult = Mathf.MoveTowards(_mult, 1f, dt / _crossfade);

            float t = _src.time;
            float edge = Mathf.Clamp01(Mathf.Min(t - _start, _end - t) / Mathf.Max(_loopFade, .01f));
            _src.volume = _level * _mult * edge;

            if (t >= _end || !_src.isPlaying)
            {
                _src.time = Mathf.Clamp(_start, 0f, _clip.length - .1f);
                if (!_src.isPlaying) _src.Play();
            }
        }
    }
}