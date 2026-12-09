using UnityEngine;

namespace OutlawKatana
{
    /// <summary>직선으로 나는 탄환. 반사되면 진영이 바뀌어 쏜 사람에게 돌아간다.</summary>
    public sealed class Bullet : MonoBehaviour
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [SerializeField] private float radius = 0.15f;
        [SerializeField] private float lifetime = 4f;
        [SerializeField] private float reflectSpeedMultiplier = 1.5f;
        [SerializeField] private float reflectDamageMultiplier = 3f;
        [SerializeField] private LayerMask hitMask = ~0;

        private Team team;
        private Transform shooter;
        private Vector3 direction = Vector3.forward;
        private float speed;
        private float damage;
        private float dieAt;

        public Team Team => team;

        public void Launch(Team ownerTeam, Transform owner, Vector3 flyDirection, float flySpeed, float hitDamage)
        {
            team = ownerTeam;
            shooter = owner;
            speed = flySpeed;
            damage = hitDamage;
            dieAt = Time.time + lifetime;
            SetDirection(flyDirection);
        }

        /// <summary>탄환을 쏜 사람 쪽으로 되돌린다.</summary>
        public void Reflect(Team newTeam)
        {
            Vector3 back = shooter != null ? shooter.position - transform.position : -direction;
            back.y = 0f;

            team = newTeam;
            speed *= reflectSpeedMultiplier;
            damage *= reflectDamageMultiplier;
            dieAt = Time.time + lifetime;
            SetDirection(back.sqrMagnitude > 0.0001f ? back : -direction);
        }

        private void SetDirection(Vector3 flyDirection)
        {
            direction = flyDirection.normalized;
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        private void Update()
        {
            if (Time.time >= dieAt)
            {
                Destroy(gameObject);
                return;
            }

            float step = speed * Time.deltaTime;
            if (step <= 0f)
            {
                return;
            }

            int count = Physics.SphereCastNonAlloc(transform.position, radius, direction, Hits, step, hitMask,
                QueryTriggerInteraction.Ignore);

            bool blocked = false;
            float nearest = float.MaxValue;
            Health victim = null;

            for (int i = 0; i < count; i++)
            {
                var hitHealth = Hits[i].collider.GetComponentInParent<Health>();
                if (hitHealth != null && hitHealth.Team == team)
                {
                    continue; // 같은 진영은 통과한다.
                }

                if (Hits[i].distance < nearest)
                {
                    nearest = Hits[i].distance;
                    victim = hitHealth;
                    blocked = true;
                }
            }

            if (blocked)
            {
                if (victim != null)
                {
                    victim.TakeDamage(new DamageInfo(damage, direction, gameObject));
                }

                Destroy(gameObject);
                return;
            }

            transform.position += direction * step;
        }
    }
}
