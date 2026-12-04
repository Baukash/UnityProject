using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Blinkstrike
{
    public enum GameState { Playing, Won, Lost }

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

        private InputAction _restart;
        private PlayerController _player;
        private bool _restarting;

        private void Awake()
        {
            Instance = this; gameObject.AddComponent<ArenaUpgrade>();
            Time.timeScale = 1f;
            _restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
        }

        private void OnEnable() => _restart.Enable();

        private void OnDisable() => _restart.Disable();

        private void OnDestroy()
        {
            _restart.Dispose();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _player.Health.Died += OnPlayerDied;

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
            if (_restart.WasPressedThisFrame()) Restart();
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

        private void OnEnemyDied(Health health)
        {
            EnemiesAlive = Mathf.Max(0, EnemiesAlive - 1);
            EnemyCountChanged?.Invoke();

            // Victory requires the exit zone after the last kill.
        }

        public void ReachExit()
        {
            if (State == GameState.Playing && EnemiesAlive == 0) SetState(GameState.Won);
        }

        private void OnPlayerDied(Health health)
        {
            if (State == GameState.Playing) SetState(GameState.Lost);
        }

        private void SetState(GameState newState)
        {
            State = newState;
            if (newState == GameState.Won && _player != null) _player.SetControl(false);
            StateChanged?.Invoke(newState);
        }
    }
}

