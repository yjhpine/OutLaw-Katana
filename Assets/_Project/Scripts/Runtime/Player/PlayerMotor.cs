using UnityEngine;

namespace OutlawKatana
{
    /// <summary>카메라 기준 방향으로 지면 위를 이동한다. 루트는 회전하지 않는다.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform viewCamera;
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float acceleration = 60f;
        [SerializeField] private float gravity = -25f;

        private CharacterController controller;
        private Vector3 planarVelocity;
        private float verticalVelocity;

        /// <summary>현재 활성화된 플레이어. 적이 목표를 찾을 때 쓴다.</summary>
        public static PlayerMotor Current { get; private set; }

        public Vector3 Velocity => planarVelocity;

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
            {
                Current = null;
            }

            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            Vector2 moveInput = input.Move;
            Vector3 desired = PlanarDirection.FromView(viewCamera, moveInput) * moveSpeed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, acceleration * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
    }

    internal static class PlanarDirection
    {
        /// <summary>2D 입력을 카메라가 보는 방향 기준의 지면(XZ) 벡터로 바꾼다.</summary>
        public static Vector3 FromView(Transform view, Vector2 input)
        {
            Vector3 forward = view.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = view.right;
            right.y = 0f;
            right.Normalize();

            return right * input.x + forward * input.y;
        }
    }
}
