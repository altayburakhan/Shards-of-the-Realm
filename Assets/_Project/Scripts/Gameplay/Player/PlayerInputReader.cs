using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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
        private PlayerDodge dodge;
        private Combat.Stagger stagger;
        private ShieldBash bash;
        private PlayerInteractor interactor;
        private IInteractFallback interactFallback;
        private InputAction moveAction;
        private InputAction dodgeAction;
        private InputAction attackAction;
        private InputAction blockAction;
        private InputAction aimStickAction;
        private InputAction interactAction;
        private InputAction specialAction;
        private InputAction shieldSpecialAction;
        private InputAction potionAction;
        private PotionBelt potions;
        private Camera cachedCamera;

        /// <summary>
        /// Özel yetenek tuşuna (Z) basıldı. Kılıç ve kalkanın özel yetenekleri bunu dinleyecek; şimdilik dinleyen yok.
        /// Sersemken ya da savaş kapalıyken gelmez.
        /// </summary>
        public event System.Action SpecialPressed;

        /// <summary>Kalkan yeteneği tuşuna (R) basıldı (ör. Meteorit Kalkan duvarı). Sersemken gelmez.</summary>
        public event System.Action ShieldSpecialPressed;

        /// <summary>Özel tuş basılı mı (HUD kutusu parlar).</summary>
        public bool IsSpecialPressed => specialAction != null && specialAction.enabled && specialAction.IsPressed();

        /// <summary>Sağ çubuk bu kadar itilmeden nişan değişmez.</summary>
        public const float AimStickDeadZone = 0.3f;

        /// <summary>İkiz çubuk (telefon): sağ çubuk bu kadar itilince o yöne saldırır (basılı tuttukça, bekleme süresiyle).</summary>
        public const float AttackStickThreshold = 0.6f;

        /// <summary>
        /// Telefonda açık (MobileControls): sağ çubuk hem nişan alır hem saldırır. PC'de kapalı: gamepad'in sağ çubuğu
        /// yalnızca nişan alır, saldırı tuşu ayrı.
        /// </summary>
        public bool AttackWithAimStick { get; set; }

        /// <summary>Sağ çubuk saldıracak kadar itildi mi?</summary>
        public static bool StickAttacks(Vector2 stick) => stick.sqrMagnitude >= AttackStickThreshold * AttackStickThreshold;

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

        private static readonly System.Collections.Generic.List<RaycastResult> UiHits =
            new System.Collections.Generic.List<RaycastResult>();

        /// <summary>Fareyle bir arayüz düğmesine (ör. HUD'daki Menü) tıklandı mı? O tık kılıç savurmaz.</summary>
        private static bool ClickedOnUiButton()
        {
            var mouse = Mouse.current;
            var events = EventSystem.current;
            if (mouse == null || events == null || !mouse.leftButton.wasPressedThisFrame)
                return false;
            UiHits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = mouse.position.ReadValue() }, UiHits);
            foreach (var hit in UiHits)
                if (hit.gameObject != null && hit.gameObject.GetComponentInParent<Selectable>() != null)
                    return true;
            return false;
        }

        public static InputAction CreateAttackAction() =>
            CreateButton("Attack", "<Mouse>/leftButton", "<Keyboard>/j", "<Gamepad>/buttonWest");

        public static InputAction CreateBlockAction() =>
            CreateButton("Block", "<Mouse>/rightButton", "<Keyboard>/k", "<Gamepad>/leftTrigger");

        /// <summary>Yerdeki silahı almak gibi etkileşimler.</summary>
        public static InputAction CreateInteractAction() =>
            CreateButton("Interact", "<Keyboard>/e", "<Gamepad>/buttonNorth");

        public static InputAction CreateDodgeAction() =>
            CreateButton("Dodge", "<Keyboard>/space", "<Gamepad>/buttonSouth");

        /// <summary>Özel yetenek (kılıç/kalkanın yeteneği); varsayılan Z.</summary>
        public static InputAction CreateSpecialAction() =>
            CreateButton("Special", "<Keyboard>/z", "<Gamepad>/rightShoulder");

        /// <summary>Can iksiri içmek (PotionBelt); varsayılan Q.</summary>
        public static InputAction CreatePotionAction() =>
            CreateButton("Potion", "<Keyboard>/q", "<Gamepad>/dpad/up");

        /// <summary>Kalkanın yeteneği (ör. duvar dikmek); varsayılan R.</summary>
        public static InputAction CreateShieldSpecialAction() =>
            CreateButton("ShieldSpecial", "<Keyboard>/r", "<Gamepad>/leftShoulder");

        public static InputAction CreateAimStickAction()
        {
            var action = new InputAction("AimStick", InputActionType.Value, expectedControlType: "Vector2");
            action.AddBinding("<Gamepad>/rightStick");
            return action;
        }

        /// <summary>
        /// Nişan yönü: gamepad sağ çubuğu itiliyorsa o; değilse fare imlecine doğru. İkisi de yoksa null.
        /// </summary>
        public static Vector2? ResolveAim(Vector2 playerPosition, Vector2 stick, Vector2? mouseWorld)
        {
            if (stick.sqrMagnitude >= AimStickDeadZone * AimStickDeadZone)
                return stick.normalized;
            if (mouseWorld.HasValue)
            {
                var delta = mouseWorld.Value - playerPosition;
                if (delta.sqrMagnitude > 0.0001f)
                    return delta.normalized;
            }
            return null;
        }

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
            dodge = GetComponent<PlayerDodge>();
            stagger = GetComponent<Combat.Stagger>();
            bash = GetComponent<ShieldBash>();
            interactor = GetComponent<PlayerInteractor>();
            interactFallback = GetComponent<IInteractFallback>();
            interactAction = CreateInteractAction();
            moveAction = CreateMoveAction();
            dodgeAction = CreateDodgeAction();
            attackAction = CreateAttackAction();
            blockAction = CreateBlockAction();
            aimStickAction = CreateAimStickAction();
            specialAction = CreateSpecialAction();
            shieldSpecialAction = CreateShieldSpecialAction();
            potionAction = CreatePotionAction();
        }

        private void OnEnable()
        {
            moveAction.Enable();
            attackAction.Enable();
            blockAction.Enable();
            aimStickAction.Enable();
            dodgeAction.Enable();
            interactAction.Enable();
            specialAction.Enable();
            shieldSpecialAction.Enable();
            potionAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            attackAction.Disable();
            blockAction.Disable();
            aimStickAction.Disable();
            dodgeAction.Disable();
            interactAction.Disable();
            specialAction.Disable();
            shieldSpecialAction.Disable();
            potionAction.Disable();
            // Girdi kapanınca (geçiş, parşömen seçimi) son yön basılı kalmasın: karakter yürümeye devam ediyordu.
            if (movement != null)
                movement.SetMoveInput(Vector2.zero);
            if (combat != null)
                combat.SetBlocking(false);
        }

        private void OnDestroy()
        {
            moveAction.Dispose();
            attackAction.Dispose();
            blockAction.Dispose();
            aimStickAction.Dispose();
            dodgeAction.Dispose();
            interactAction.Dispose();
            specialAction.Dispose();
            shieldSpecialAction.Dispose();
            potionAction?.Dispose();
        }

        private void Update()
        {
            var move = moveAction.ReadValue<Vector2>();
            movement.SetMoveInput(move);
            if (interactAction.WasPressedThisFrame() && (interactor == null || !interactor.TryInteract()))
                interactFallback?.TryUse();
            // İksir sersemken de içilebilir (kaçamıyorken kurtarsın).
            if (potionAction != null && potionAction.WasPressedThisFrame())
                (potions != null ? potions : potions = GetComponent<PotionBelt>())?.TryDrink();

            if (combat == null || !combat.enabled)
                return;
            // Sersemken (ör. Dev Minotor'un hücumu) saldıramaz, bloklayamaz, atılamaz.
            if (stagger != null && stagger.IsStunned)
            {
                combat.SetBlocking(false);
                return;
            }

            // Nişan saldırıdan önce güncellenir: tıklanan karede de doğru yöne vurulsun.
            var aimStick = aimStickAction.ReadValue<Vector2>();
            var aim = ResolveAim(transform.position, aimStick, AttackWithAimStick ? null : MouseWorldPosition());
            if (aim.HasValue)
                combat.SetAim(aim.Value);

            combat.SetBlocking(blockAction.IsPressed());
            // Kalkan tutulurken kılıç savrulmaz (TryAttack reddeder); kalkan yeteneği varsa kalkanla vurur.
            // İkiz çubuk (telefon): çubuk itili kaldıkça saldırır (TryAttack bekleme süresini kendisi tutar); ekrana
            // dokunmak (önizlemede fare tıklaması) saldırmaz.
            var attack = AttackWithAimStick
                ? StickAttacks(aimStick) && !combat.IsBlocking
                : attackAction.WasPressedThisFrame() && !ClickedOnUiButton();
            if (attack)
            {
                if (combat.IsBlocking)
                {
                    if (bash != null && bash.enabled)
                        bash.TryBash();
                }
                else
                    combat.TryAttack();
            }
            if (dodge != null && dodge.enabled && dodgeAction.WasPressedThisFrame())
                dodge.TryDodge(move);
            if (specialAction.WasPressedThisFrame())
                SpecialPressed?.Invoke();
            if (shieldSpecialAction.WasPressedThisFrame())
                ShieldSpecialPressed?.Invoke();
        }

        /// <summary>İmlecin dünyadaki yeri (fare yoksa null; ör. Yıldız Kılıcı'nın yıldız düşürmesi).</summary>
        public Vector2? CursorWorld => MouseWorldPosition();

        private Vector2? MouseWorldPosition()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return null;
            if (cachedCamera == null)
                cachedCamera = Camera.main;
            if (cachedCamera == null)
                return null;

            return cachedCamera.ScreenToWorldPoint(mouse.position.ReadValue());
        }
    }
}
