using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutlawKatana
{
    /// <summary>
    /// 발도 공격. 조준 방향의 부채꼴 안에 있는 적을 베고, 베는 동안 범위에 들어온 적 탄환을 사수에게 반사한다.
    /// </summary>
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerAim aim;
        [SerializeField] private SlashArc slashVisual;

        [Header("베기")]
        [SerializeField] private float damage = 1f;
        [SerializeField] private float range = 2.6f;
        [SerializeField, Range(10f, 360f)] private float arcAngle = 140f;
        [Tooltip("판정이 살아 있는 시간. 탄환 패리 여유 시간이기도 하다.")]
        [SerializeField] private float activeTime = 0.15f;
        [SerializeField] private float cooldown = 0.35f;
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("타격감")]
        [SerializeField] private float hitStop = 0.06f;
        [SerializeField] private float parryHitStop = 0.12f;

        private readonly Collider[] overlaps = new Collider[32];
        private readonly HashSet<Health> alreadyHit = new HashSet<Health>();
        private Vector3 slashDirection = Vector3.forward;
        private float activeUntil = -1f;
        private float readyAt;
        private bool active;

        public event Action Slashed;
        public event Action<Bullet> Parried;

        private void OnEnable()
        {
            input.AttackPressed += OnAttackPressed;
        }

        private void OnDisable()
        {
            input.AttackPressed -= OnAttackPressed;
            EndSlash();
        }

        private void OnAttackPressed()
        {
            if (Time.time < readyAt)
            {
                return;
            }

            slashDirection = aim.Direction;
            aim.SnapBody();

            active = true;
            activeUntil = Time.time + activeTime;
            readyAt = Time.time + cooldown;
            alreadyHit.Clear();

            if (slashVisual != null)
            {
                slashVisual.Show(range, arcAngle);
            }

            Slashed?.Invoke();
            Sweep();
        }

        private void Update()
        {
            if (!active)
            {
                return;
            }

            if (Time.time >= activeUntil)
            {
                EndSlash();
                return;
            }

            Sweep();
        }

        private void EndSlash()
        {
            active = false;

            if (slashVisual != null)
            {
                slashVisual.Hide();
            }
        }

        private void Sweep()
        {
            Vector3 origin = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(origin, range, overlaps, hitMask, QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                if (other.transform.IsChildOf(transform) || !InArc(other.transform.position))
                {
                    continue;
                }

                var bullet = other.GetComponent<Bullet>();
                if (bullet != null)
                {
                    if (bullet.Team == Team.Enemy)
                    {
                        bullet.Reflect(Team.Player);
                        HitStop.Trigger(parryHitStop);
                        Parried?.Invoke(bullet);
                    }

                    continue;
                }

                var health = other.GetComponentInParent<Health>();
                if (health != null && health.Team == Team.Enemy && alreadyHit.Add(health))
                {
                    health.TakeDamage(new DamageInfo(damage, slashDirection, gameObject));
                    HitStop.Trigger(hitStop);
                }
            }
        }

        private bool InArc(Vector3 point)
        {
            Vector3 toPoint = point - transform.position;
            toPoint.y = 0f;

            return toPoint.sqrMagnitude < 0.0001f || Vector3.Angle(slashDirection, toPoint) <= arcAngle * 0.5f;
        }
    }
}
