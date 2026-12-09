using System;
using UnityEngine;

namespace OutlawKatana
{
    public enum Team
    {
        Player,
        Enemy,
    }

    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector3 Direction;
        public readonly GameObject Source;

        public DamageInfo(float amount, Vector3 direction, GameObject source)
        {
            Amount = amount;
            Direction = direction;
            Source = source;
        }
    }

    /// <summary>체력과 진영. 피격과 사망을 이벤트로 알린다.</summary>
    public sealed class Health : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Enemy;
        [SerializeField, Min(1f)] private float maxHealth = 3f;

        public event Action<DamageInfo> Damaged;
        public event Action Died;

        public Team Team => team;
        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        private void Awake()
        {
            Current = maxHealth;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (IsDead)
            {
                return;
            }

            Current = Mathf.Max(0f, Current - info.Amount);
            Damaged?.Invoke(info);

            if (IsDead)
            {
                Died?.Invoke();
            }
        }

        public void Restore()
        {
            Current = maxHealth;
        }
    }
}
