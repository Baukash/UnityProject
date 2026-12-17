using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Blinkstrike
{
    public enum GameState { Playing, Won, Lost }

    [DefaultExecutionOrder(-80)]
    public class GameManager : MonoBehaviour
    {
        [Tooltip("If on, the level is won as soon as the last enemy dies. Turn off when the level should end at an Exit Zone.")]
        [SerializeField] private bool _winWhenAllEnemiesDead = true;
        public static GameManager Instance { get; private set; }

        public static bool IsPlaying => Instance == null || Instance.State == GameState.Playing;

        public GameState State { get; private set; } = GameState.Playing;
        public float ElapsedTime { get; private set; }
        public int EnemiesTotal { get; private set; }
        public int EnemiesAlive { get; private set; }

        public event Action<GameState> StateChanged;
        public event Action EnemyCountChanged;
        public event Action<Vector3> EnemyKilled;

        private OptionsPanel options;
        public static bool Paused => Instance != null && Instance.options != null && Instance.options.Visible;
        private PlayerController _player;
        private bool _restarting;

        private void Awake()
        {
            Instance = this;
            // Old arena only: ArenaUpgrade re-layouts enemies and cover of the original Level01.
            // Other levels must not be touched.
            if (GameObject.Find("Arena") != null) gameObject.AddComponent<ArenaUpgrade>();
            Time.timeScale = 1f;
            options = gameObject.AddComponent<OptionsPanel>();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _player.Health.Died += OnPlayerDied;
            if (_player != null && GameProgress.CurrentIndex() >= GameProgress.TeleportFromIndex)
                _player.gameObject.AddComponent<TeleportAbility>();

            foreach (Grunt grunt in FindObjectsByType<Grunt>(FindObjectsSortMode.None))
            {
                EnemiesAlive++;
                grunt.Health.Died += OnEnemyDied;
            }

            EnemiesTotal = EnemiesAlive;
            EnemyCountChanged?.Invoke();
        }

        private void Update()
        {
            if (Paused) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing) options.OpenPause(this);
                else BackToMenu();
                return;
            }
            if (Controls.Down(Command.Restart, true)) Restart();
            if (Controls.Down(Command.Next, true) && State == GameState.Won) LoadNext();
            if (State == GameState.Playing) ElapsedTime += Time.deltaTime;
        }

        public void Restart()
        {
            if (_restarting) return;
            _restarting = true;

            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name); // needs the scene in Build Settings
        }

        public void LoadNext()
        {
            int current = GameProgress.CurrentIndex();
            if (_restarting || !GameProgress.HasNext(current)) return;
            _restarting = true;
            GameProgress.Load(current + 1);
        }

        public void BackToMenu()
        {
            if (_restarting || !Application.CanStreamedLevelBeLoaded(GameProgress.MenuScene)) return;
            _restarting = true;
            GameProgress.LoadMenu();
        }

        private void OnEnemyDied(Health health)
        {
            EnemiesAlive = Mathf.Max(0, EnemiesAlive - 1);
            EnemyCountChanged?.Invoke();
            EnemyKilled?.Invoke(health.transform.position);
        }

        public void ReachExit()
        {
            if (!Paused && State == GameState.Playing && EnemiesAlive == 0) SetState(GameState.Won);
        }

        private void OnPlayerDied(Health health)
        {
            if (State == GameState.Playing) SetState(GameState.Lost);
        }

        private void SetState(GameState newState)
        {
            State = newState;
            if (newState == GameState.Won)
            {
                GameProgress.CompleteCurrent(ElapsedTime);   // unlock the next level
                if (_player != null) _player.SetControl(false);
            }
            StateChanged?.Invoke(newState);
        }
    }
}
