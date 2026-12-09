using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OutlawKatana
{
    /// <summary>GameInput 액션 에셋의 Player 맵을 읽어 다른 컴포넌트에 넘긴다.</summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionMap playerMap;
        private InputAction move;
        private InputAction aimStick;
        private InputAction point;
        private InputAction attack;

        public event Action AttackPressed;

        public Vector2 Move => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        public Vector2 AimStick => aimStick.ReadValue<Vector2>();
        public Vector2 PointerPosition => point.ReadValue<Vector2>();

        private void Awake()
        {
            playerMap = actions.FindActionMap("Player", true);
            move = playerMap.FindAction("Move", true);
            aimStick = playerMap.FindAction("AimStick", true);
            point = playerMap.FindAction("Point", true);
            attack = playerMap.FindAction("Attack", true);
        }

        private void OnEnable()
        {
            attack.performed += OnAttack;
            playerMap.Enable();
        }

        private void OnDisable()
        {
            attack.performed -= OnAttack;
            playerMap.Disable();
        }

        private void OnAttack(InputAction.CallbackContext context)
        {
            AttackPressed?.Invoke();
        }
    }
}
