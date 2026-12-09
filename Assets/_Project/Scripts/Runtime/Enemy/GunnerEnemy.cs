using UnityEngine;

namespace OutlawKatana
{
    /// <summary>
    /// 제자리에서 쏘는 원거리 적. 빨간 조준선으로 겨눈 뒤, 발사 직전 일정 시간 동안 조준선이 점멸하고 발사한다.
    /// 사격은 히트스캔이며, 맞는 순간 플레이어가 패리하면 피해가 사수에게 돌아온다.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class GunnerEnemy : MonoBehaviour
    {
        private enum State
        {
            Idle,
            Aiming,
            Cooldown,
        }

        [SerializeField] private Transform muzzle;
        [SerializeField] private LineRenderer aimLine;
        [SerializeField] private Material tracerMaterial;
        [SerializeField] private Material parryTracerMaterial;

        [Header("조준")]
        [SerializeField] private float engageRange = 12f;
        [Tooltip("조준선이 켜진 채 유지되는 시간.")]
        [SerializeField] private float steadyTime = 1f;
        [Tooltip("발사 직전 조준선이 점멸하는 시간.")]
        [SerializeField] private float blinkTime = 1f;
        [SerializeField] private float blinkRate = 8f;
        [Tooltip("발사 직전 이 시간 동안은 조준 방향을 고정한다.")]
        [SerializeField] private float lockTime = 0.2f;
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private float maxLineLength = 30f;
        [SerializeField] private LayerMask sightMask = ~0;

        [Header("발사")]
        [SerializeField] private float shotDamage = 1f;
        [Tooltip("패리당했을 때 자신이 받는 피해 배수.")]
        [SerializeField] private float reflectDamageMultiplier = 3f;
        [SerializeField] private float cooldown = 1.5f;
        [SerializeField] private float tracerWidth = 0.14f;
        [SerializeField] private float tracerTime = 0.08f;

        private Health health;
        private State state;
        private float timer;
        private Vector3 aimDirection = Vector3.forward;

        private void Awake()
        {
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            Enter(State.Idle);
            aimDirection = transform.forward;
        }

        private void OnDisable()
        {
            aimLine.enabled = false;
        }

        private void Update()
        {
            PlayerMotor player = PlayerMotor.Current;
            if (player == null)
            {
                Enter(State.Idle);
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            switch (state)
            {
                case State.Idle:
                    if (distance <= engageRange && CanSee(player.transform))
                    {
                        Enter(State.Aiming);
                    }

                    break;

                case State.Aiming:
                    UpdateAiming(toPlayer, distance);
                    break;

                case State.Cooldown:
                    timer += Time.deltaTime;
                    if (timer >= cooldown)
                    {
                        Enter(State.Idle);
                    }

                    break;
            }
        }

        private void UpdateAiming(Vector3 toPlayer, float distance)
        {
            if (distance > engageRange * 1.25f)
            {
                Enter(State.Idle);
                return;
            }

            timer += Time.deltaTime;
            float total = steadyTime + blinkTime;

            if (timer < total - lockTime && distance > 0.01f)
            {
                aimDirection = toPlayer / distance;
            }

            Quaternion targetRotation = Quaternion.LookRotation(aimDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);

            if (timer >= total)
            {
                Fire();
                Enter(State.Cooldown);
                return;
            }

            bool blinking = timer >= steadyTime;
            bool visible = !blinking || Mathf.FloorToInt((timer - steadyTime) * blinkRate * 2f) % 2 == 0;
            DrawAimLine(visible);
        }

        // 벽 너머의 플레이어에게는 조준을 시작하지 않는다.
        private bool CanSee(Transform target)
        {
            Vector3 eye = transform.position + Vector3.up * 1.1f;
            Vector3 targetPoint = target.position + Vector3.up * 1.1f;

            return !Physics.Linecast(eye, targetPoint, out RaycastHit hit, sightMask, QueryTriggerInteraction.Ignore)
                || hit.transform.IsChildOf(target);
        }

        private void DrawAimLine(bool visible)
        {
            aimLine.enabled = visible;
            if (!visible)
            {
                return;
            }

            Vector3 start = muzzle.position;
            Vector3 end = start + aimDirection * maxLineLength;

            if (Physics.Raycast(start, aimDirection, out RaycastHit hit, maxLineLength, sightMask,
                    QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
            }

            aimLine.SetPosition(0, start);
            aimLine.SetPosition(1, end);
        }

        private void Fire()
        {
            Vector3 start = muzzle.position;
            Vector3 end = start + aimDirection * maxLineLength;
            bool parried = false;
            Health victim = null;

            if (Physics.Raycast(start, aimDirection, out RaycastHit hit, maxLineLength, sightMask,
                    QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                victim = hit.collider.GetComponentInParent<Health>();
            }

            if (victim != null && victim.Team != health.Team)
            {
                var parry = victim.GetComponent<PlayerAttack>();
                parried = parry != null && parry.TryParry(transform.position);
            }
            else
            {
                victim = null;
            }

            // 피해 처리로 이 오브젝트가 꺼질 수 있으므로 궤적을 먼저 만든다.
            ShotTracer.Spawn(start, end, parried ? parryTracerMaterial : tracerMaterial, tracerWidth, tracerTime);

            if (parried)
            {
                health.TakeDamage(new DamageInfo(shotDamage * reflectDamageMultiplier, -aimDirection, victim.gameObject));
            }
            else if (victim != null)
            {
                victim.TakeDamage(new DamageInfo(shotDamage, aimDirection, gameObject));
            }
        }

        private void Enter(State next)
        {
            state = next;
            timer = 0f;
            aimLine.enabled = false;
        }
    }
}
