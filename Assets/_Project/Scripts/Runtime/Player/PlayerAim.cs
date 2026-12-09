using UnityEngine;

namespace OutlawKatana
{
    /// <summary>마우스 위치나 오른쪽 스틱으로 조준 방향을 정하고 몸체를 그쪽으로 돌린다.</summary>
    public sealed class PlayerAim : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PixelCamera pixelCamera;
        [SerializeField] private Transform body;
        [SerializeField] private float turnSpeed = 1440f;
        [SerializeField, Range(0f, 1f)] private float stickDeadzone = 0.3f;

        private bool usingStick;
        private Vector2 lastPointer;

        /// <summary>지면 위 조준 방향(정규화).</summary>
        public Vector3 Direction { get; private set; } = Vector3.forward;

        /// <summary>몸체를 즉시 조준 방향으로 돌린다.</summary>
        public void SnapBody()
        {
            body.rotation = Quaternion.LookRotation(Direction, Vector3.up);
        }

        private void Update()
        {
            Vector2 stick = input.AimStick;
            Vector2 pointer = input.PointerPosition;
            bool stickActive = stick.sqrMagnitude > stickDeadzone * stickDeadzone;

            // 마지막으로 쓴 장치를 따른다.
            if (stickActive)
            {
                usingStick = true;
            }
            else if ((pointer - lastPointer).sqrMagnitude > 1f)
            {
                usingStick = false;
            }

            lastPointer = pointer;

            if (usingStick)
            {
                if (stickActive)
                {
                    Direction = PlanarDirection.FromView(pixelCamera.transform, stick).normalized;
                }
            }
            else
            {
                AimAtPointer(pointer);
            }

            Quaternion targetRotation = Quaternion.LookRotation(Direction, Vector3.up);
            body.rotation = Quaternion.RotateTowards(body.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        private void AimAtPointer(Vector2 pointer)
        {
            Ray ray = pixelCamera.ScreenPointToRay(pointer);
            var ground = new Plane(Vector3.up, transform.position);

            if (!ground.Raycast(ray, out float distance))
            {
                return;
            }

            Vector3 toPoint = ray.GetPoint(distance) - transform.position;
            toPoint.y = 0f;

            if (toPoint.sqrMagnitude > 0.01f)
            {
                Direction = toPoint.normalized;
            }
        }
    }
}
