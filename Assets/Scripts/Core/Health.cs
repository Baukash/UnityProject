using System;
using UnityEngine;

namespace Blinkstrike
{
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _maxHealth = 1;

        public int Max => _maxHealth;
        public int Current { get; private set; }
        public bool IsDead { get; private set; }

        public event Action<Health> Damaged;
        public event Action<Health> Died;

        private void Awake()
        {
            Current = _maxHealth;
        }

        public void SetMax(int max)
        {
            _maxHealth = Mathf.Max(1, max);
            Current = _maxHealth;
        }

        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return;

            Current = Mathf.Max(0, Current - amount);
            Damaged?.Invoke(this);

            if (Current == 0)
            {
                IsDead = true;
                Died?.Invoke(this);
            }
        }
    }
}
