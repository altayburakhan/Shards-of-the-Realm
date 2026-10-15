using UnityEngine;
using UnityEngine.InputSystem;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Klavye/fare ve gamepad girişini okuyup PlayerMovement ve PlayerCombat'a iletir.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerInputReader : MonoBehaviour
    {
        private PlayerMovement movement;
        private PlayerCombat combat;
        private InputAction moveAction;
        private InputAction attackAction;
        private InputAction blockAction;
        private InputAction abilityAction;

        public static InputAction CreateMoveAction()
        {
            var action = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");

            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            action.AddBinding("<Gamepad>/leftStick");

            return action;
        }

        public static InputAction CreateAttackAction() =>
            CreateButton("Attack", "<Mouse>/leftButton", "<Keyboard>/j", "<Gamepad>/buttonWest");

        public static InputAction CreateBlockAction() =>
            CreateButton("Block", "<Mouse>/rightButton", "<Keyboard>/k", "<Gamepad>/leftTrigger");

        public static InputAction CreateAbilityAction() =>
            CreateButton("Ability", "<Keyboard>/e", "<Keyboard>/l", "<Gamepad>/buttonNorth");

        private static InputAction CreateButton(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var binding in bindings)
                action.AddBinding(binding);
            return action;
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            moveAction = CreateMoveAction();
            attackAction = CreateAttackAction();
            blockAction = CreateBlockAction();
            abilityAction = CreateAbilityAction();
        }

        private void OnEnable()
        {
            moveAction.Enable();
            attackAction.Enable();
            blockAction.Enable();
            abilityAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            attackAction.Disable();
            blockAction.Disable();
            abilityAction.Disable();
        }

        private void OnDestroy()
        {
            moveAction.Dispose();
            attackAction.Dispose();
            blockAction.Dispose();
            abilityAction.Dispose();
        }

        private void Update()
        {
            movement.SetMoveInput(moveAction.ReadValue<Vector2>());

            if (combat == null || !combat.enabled)
                return;

            combat.SetBlocking(blockAction.IsPressed());
            if (attackAction.WasPressedThisFrame())
                combat.TryAttack();
            if (abilityAction.WasPressedThisFrame())
                combat.TryShieldBash();
        }
    }
}
