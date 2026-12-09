using UnityEngine;

namespace OutlawKatana
{
    /// <summary>피격 시 모델을 잠깐 밝은 색으로 바꾼다.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class HitFlash : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float duration = 0.1f;

        private Health health;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private float endAt;
        private bool flashing;

        private void Awake()
        {
            health = GetComponent<Health>();
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            Clear();
        }

        private void Update()
        {
            // 히트스톱 중에도 끝나도록 실제 시간을 쓴다.
            if (flashing && Time.unscaledTime >= endAt)
            {
                Clear();
            }
        }

        private void OnDamaged(DamageInfo info)
        {
            foreach (Renderer target in renderers)
            {
                if (target == null || target is LineRenderer)
                {
                    continue;
                }

                target.GetPropertyBlock(block);
                block.SetColor(BaseColor, flashColor);
                target.SetPropertyBlock(block);
            }

            flashing = true;
            endAt = Time.unscaledTime + duration;
        }

        private void Clear()
        {
            if (!flashing)
            {
                return;
            }

            foreach (Renderer target in renderers)
            {
                if (target != null && !(target is LineRenderer))
                {
                    target.SetPropertyBlock(null);
                }
            }

            flashing = false;
        }
    }
}
