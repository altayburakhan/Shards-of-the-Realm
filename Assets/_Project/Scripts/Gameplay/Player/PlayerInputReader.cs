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
        private MageCasting caster;
        private PlayerInteractor interactor;
        private IInteractFallback interactFallback;
        private InputAction moveAction;
        private InputAction dodgeAction;
        private InputAction attackAction;
        private InputAction touchAttackAction;
        private InputAction blockAction;
        private InputAction aimStickAction;
        private InputAction interactAction;
        private InputAction specialAction;
        private InputAction shieldSpecialAction;
        private InputAction potionAction;
        private InputAction[] elementActions;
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

        /// <summary>
        /// Telefonda açık (MobileControls): saldırı tuşu basılı tutuldukça saldırır; saldırı ve blok tuşlarından
        /// sürüklemek sağ çubuğa yazar ve nişanı verir; sürüklenmiyorsa yürüme yönüne nişan alınır. Fare yok sayılır.
        /// PC'de kapalı: fare ve gamepad bildiği gibi.
        /// </summary>
        public bool TouchControls { get; set; }

        /// <summary>
        /// Dokunmatik nişan: sağ çubuk (tuştan sürükleme) itiliyorsa o, değilse yürüme yönü; ikisi de yoksa null
        /// (karakter son baktığı yöne vurur).
        /// </summary>
        public static Vector2? ResolveTouchAim(Vector2 stick, Vector2 move)
        {
            if (stick.sqrMagnitude >= AimStickDeadZone * AimStickDeadZone)
                return stick.normalized;
            if (move.sqrMagnitude >= AimStickDeadZone * AimStickDeadZone)
                return move.normalized;
            return null;
        }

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

        /// <summary>Telefondaki saldırı tuşu (yalnızca sanal gamepad; ekrana dokunmak ya da fare saldırmaz).</summary>
        public static InputAction CreateTouchAttackAction() => CreateButton("TouchAttack", "<Gamepad>/buttonWest");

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

        /// <summary>Kalkanın yeteneği (ör. duvar dikmek); varsayılan R. Büyücüde Z ve R tarif tuşudur.</summary>
        public static InputAction CreateShieldSpecialAction() =>
            CreateButton("ShieldSpecial", "<Keyboard>/r", "<Gamepad>/leftShoulder");

        /// <summary>
        /// Büyücünün element tuşları: 1 Ateş, 2 Su, 3 Yıldırım, 4 Toprak (MagicElement sırasıyla). Gamepad ve telefonun
        /// element düğmeleri (MobileControls) boştaki kontrollere bağlı: D-pad sol, doğu düğmesi, D-pad sağ, D-pad aşağı.
        /// </summary>
        public static readonly string[] ElementGamepadPaths =
        {
            "<Gamepad>/dpad/left", "<Gamepad>/buttonEast", "<Gamepad>/dpad/right", "<Gamepad>/dpad/down",
        };

        public static InputAction[] CreateElementActions()
        {
            var actions = new[]
            {
                CreateButton("ElementFire", "<Keyboard>/1", "<Keyboard>/numpad1"),
                CreateButton("ElementWater", "<Keyboard>/2", "<Keyboard>/numpad2"),
                CreateButton("ElementLightning", "<Keyboard>/3", "<Keyboard>/numpad3"),
                CreateButton("ElementEarth", "<Keyboard>/4", "<Keyboard>/numpad4"),
            };
            for (var i = 0; i < actions.Length; i++)
                actions[i].AddBinding(ElementGamepadPaths[i]);
            return actions;
        }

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
            caster = GetComponent<MageCasting>();
            interactor = GetComponent<PlayerInteractor>();
            interactFallback = GetComponent<IInteractFallback>();
            interactAction = CreateInteractAction();
            moveAction = CreateMoveAction();
            dodgeAction = CreateDodgeAction();
            attackAction = CreateAttackAction();
            touchAttackAction = CreateTouchAttackAction();
            blockAction = CreateBlockAction();
            aimStickAction = CreateAimStickAction();
            specialAction = CreateSpecialAction();
            shieldSpecialAction = CreateShieldSpecialAction();
            potionAction = CreatePotionAction();
            elementActions = CreateElementActions();
            ApplyKeyBindings();
            KeyBindings.Changed += ApplyKeyBindings;
        }

        /// <summary>Ayarlardaki tuş atamalarını klavye/fare bağlarına uygular (kol bağları sabit).</summary>
        private void ApplyKeyBindings()
        {
            // Yürüme: 2DVector bileşiğinin parçaları (1 yukarı, 2 aşağı, 3 sol, 4 sağ); ok tuşları yedek.
            var parts = new[] { "up", "down", "left", "right" };
            for (var i = 0; i < parts.Length; i++)
                moveAction.ApplyBindingOverride(i + 1, KeyBindings.Path(parts[i]));
            KeyBindings.Apply(attackAction, "attack");
            KeyBindings.Apply(blockAction, "block");
            KeyBindings.Apply(dodgeAction, "dodge");
            KeyBindings.Apply(interactAction, "interact");
            KeyBindings.Apply(specialAction, "special");
            KeyBindings.Apply(shieldSpecialAction, "shield_special");
            KeyBindings.Apply(potionAction, "potion");
            for (var i = 0; i < elementActions.Length && i < KeyBindings.ElementIds.Length; i++)
                KeyBindings.Apply(elementActions[i], KeyBindings.ElementIds[i]);
        }

        private void OnEnable()
        {
            moveAction.Enable();
            attackAction.Enable();
            touchAttackAction.Enable();
            blockAction.Enable();
            aimStickAction.Enable();
            dodgeAction.Enable();
            interactAction.Enable();
            specialAction.Enable();
            shieldSpecialAction.Enable();
            potionAction.Enable();
            foreach (var action in elementActions)
                action.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            attackAction.Disable();
            touchAttackAction.Disable();
            blockAction.Disable();
            aimStickAction.Disable();
            dodgeAction.Disable();
            interactAction.Disable();
            specialAction.Disable();
            shieldSpecialAction.Disable();
            potionAction.Disable();
            foreach (var action in elementActions)
                action.Disable();
            // Girdi kapanınca (geçiş, parşömen seçimi) son yön basılı kalmasın: karakter yürümeye devam ediyordu.
            if (movement != null)
                movement.SetMoveInput(Vector2.zero);
            if (combat != null)
                combat.SetBlocking(false);
        }

        private void OnDestroy()
        {
            KeyBindings.Changed -= ApplyKeyBindings;
            moveAction.Dispose();
            attackAction.Dispose();
            touchAttackAction.Dispose();
            blockAction.Dispose();
            aimStickAction.Dispose();
            dodgeAction.Dispose();
            interactAction.Dispose();
            specialAction.Dispose();
            shieldSpecialAction.Dispose();
            potionAction?.Dispose();
            if (elementActions != null)
                foreach (var action in elementActions)
                    action.Dispose();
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
            var aim = TouchControls
                ? ResolveTouchAim(aimStick, move)
                : ResolveAim(transform.position, aimStick, MouseWorldPosition());
            if (aim.HasValue)
                combat.SetAim(aim.Value);

            combat.SetBlocking(blockAction.IsPressed());
            // Kalkan tutulurken kılıç savrulmaz (TryAttack reddeder); kalkan yeteneği varsa kalkanla vurur.
            // Telefon: saldırı tuşu basılı kaldıkça saldırır (TryAttack bekleme süresini kendisi tutar); blokta bir
            // basış bir kalkan vuruşu.
            // Bilgisayar: saldırı tuşu (fare, kol) basılı kaldıkça saldırır / büyü atar; bekleme süresini TryAttack ve
            // TryCast tutar. Basış bir arayüz düğmesindeyse tutuş saymaz. Blokta bir basış bir kalkan vuruşu.
            if (attackAction.WasPressedThisFrame())
                attackHeld = !ClickedOnUiButton();
            else if (!attackAction.IsPressed())
                attackHeld = false;
            var attack = TouchControls
                ? (combat.IsBlocking ? touchAttackAction.WasPressedThisFrame() : touchAttackAction.IsPressed())
                : combat.IsBlocking ? attackAction.WasPressedThisFrame() && attackHeld : attackHeld;
            // Büyücü (kılıç kapalı): sol tık büyü atar. Bileşen oyun başında eklenmiş olabilir.
            if (!combat.MeleeEnabled && caster == null)
                caster = GetComponent<MageCasting>();
            // Element tuşları (yalnızca büyücü): atıştan önce, aynı karede basılan element de büyüye girsin.
            if (caster != null && caster.enabled)
                for (var i = 0; i < elementActions.Length; i++)
                    if (elementActions[i].WasPressedThisFrame())
                        caster.AddElement((MagicElement)i);
            var mage = !combat.MeleeEnabled && caster != null && caster.enabled;
            // Telefonda büyücü: büyü tuşundan parmak bir yöne çekildikçe o yöne art arda atar (basılı tutmak gibi; bekleme
            // süresini TryCast tutar). Çekmeden dokunup bırakınca bir kez atar.
            if (mage && TouchControls)
                attack = TouchCastNow(touchAttackAction.IsPressed(), touchAttackAction.WasReleasedThisFrame(),
                    aimStick.sqrMagnitude >= AimStickDeadZone * AimStickDeadZone);
            // Büyücü: sağ tık (blok tuşu) çevrene atar; kalkanı yok.
            if (mage && blockAction.WasPressedThisFrame())
                caster.TryCastAround();
            if (attack && mage)
                caster.TryCastForward();
            else if (attack)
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
            if (mage)
            {
                // Büyücüde Z / R tarif tuşu: basılı tut = çubuğu kaydet, kısa bas = tarifi at.
                HandleRecipe(0, specialAction);
                HandleRecipe(1, shieldSpecialAction);
                return;
            }
            if (specialAction.WasPressedThisFrame())
                SpecialPressed?.Invoke();
            if (shieldSpecialAction.WasPressedThisFrame())
                ShieldSpecialPressed?.Invoke();
        }

        private bool castWhileHeld;

        /// <summary>Saldırı tuşu oyun alanında basıldı ve hâlâ basılı (arayüz tıklaması değil).</summary>
        private bool attackHeld;

        /// <summary>
        /// Telefonda büyücünün ileri atışı bu karede istenir mi: tuş basılı ve nişan çekiliyse her kare (atış hızını
        /// TryCast sınırlar); hiç çekilmeden bırakılırsa bırakınca bir kez.
        /// </summary>
        private bool TouchCastNow(bool held, bool released, bool aiming)
        {
            if (held && aiming)
            {
                castWhileHeld = true;
                return true;
            }
            if (released)
            {
                var tap = !castWhileHeld;
                castWhileHeld = false;
                return tap;
            }
            if (!held)
                castWhileHeld = false;
            return false;
        }

        /// <summary>Tarif tuşu bu kadar basılı tutulunca çubuktaki dizilim kaydedilir (bırakınca atılmaz).</summary>
        public const float RecipeHoldSeconds = 0.4f;

        private readonly float[] recipeHeldSince = { -1f, -1f };
        private readonly bool[] recipeSaved = new bool[2];

        private void HandleRecipe(int slot, InputAction action)
        {
            if (action.WasPressedThisFrame())
            {
                recipeHeldSince[slot] = Time.time;
                recipeSaved[slot] = false;
            }
            if (recipeHeldSince[slot] < 0f)
                return;
            if (action.IsPressed() && !recipeSaved[slot] && Time.time - recipeHeldSince[slot] >= RecipeHoldSeconds)
            {
                // Çubuk boşsa kaydedilmez ama bırakınca da atılmaz.
                caster.SaveRecipe(slot);
                recipeSaved[slot] = true;
            }
            if (!action.IsPressed())
            {
                if (!recipeSaved[slot])
                    caster.TryCastRecipe(slot);
                recipeHeldSince[slot] = -1f;
            }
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
