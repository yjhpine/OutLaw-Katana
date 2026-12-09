using System;
using UnityEngine;

namespace OutlawKatana
{
    /// <summary>열려 있을 때 플레이어가 밟으면 한 번 발동하는 이동 지점.</summary>
    public sealed class Portal : MonoBehaviour
    {
        [SerializeField] private float radius = 1.2f;

        private Renderer[] visuals;
        private Material openMaterial;
        private Material lockedMaterial;
        private bool used;

        public event Action Entered;

        public string Label { get; private set; }
        public bool IsOpen { get; private set; }

        public void Setup(string label, Renderer[] renderers, Material open, Material locked, bool startOpen)
        {
            Label = label;
            visuals = renderers;
            openMaterial = open;
            lockedMaterial = locked;
            SetOpen(startOpen);
        }

        public void SetOpen(bool open)
        {
            IsOpen = open;

            foreach (Renderer visual in visuals)
            {
                visual.sharedMaterial = open ? openMaterial : lockedMaterial;
            }
        }

        private void Update()
        {
            if (!IsOpen || used)
            {
                return;
            }

            PlayerMotor player = PlayerMotor.Current;
            if (player == null)
            {
                return;
            }

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;

            if (offset.sqrMagnitude <= radius * radius)
            {
                used = true;
                Entered?.Invoke();
            }
        }
    }
}
