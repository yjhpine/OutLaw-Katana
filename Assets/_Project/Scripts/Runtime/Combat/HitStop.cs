using UnityEngine;

namespace OutlawKatana
{
    /// <summary>타격 순간 게임을 잠깐 멈춰 둔탁한 타격감을 만든다.</summary>
    public sealed class HitStop : MonoBehaviour
    {
        private static HitStop instance;

        private float resumeAt;
        private bool active;

        public static void Trigger(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }

            if (instance == null)
            {
                var host = new GameObject("HitStop");
                DontDestroyOnLoad(host);
                instance = host.AddComponent<HitStop>();
            }

            instance.resumeAt = Mathf.Max(instance.resumeAt, Time.unscaledTime + duration);
            instance.active = true;
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (active && Time.unscaledTime >= resumeAt)
            {
                Restore();
            }
        }

        private void OnDestroy()
        {
            if (active)
            {
                Restore();
            }
        }

        private void Restore()
        {
            Time.timeScale = 1f;
            active = false;
        }
    }
}
