using UnityEngine;

namespace Blinkstrike
{
    [RequireComponent(typeof(Collider))]
    public class ExitZone : MonoBehaviour
    {
        [Tooltip("If on, the exit only works after every enemy is dead.")]
        [SerializeField] private bool _requireAllEnemiesDead = false;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other) => TryComplete(other);

        private void OnTriggerStay(Collider other) => TryComplete(other);

        private void TryComplete(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;

            GameManager game = GameManager.Instance;
            if (game == null || game.State != GameState.Playing) return;
            if (game.EnemiesAlive > 0) return;

            game.ReachExit();
        }
    }
}
