using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Kalkan yeteneği şu an kendiliğinden tetiklenmemeli mi (ör. dikilmiş duvar: ikinci basış onu söker). Telefonda
    /// kendiliğinden yetenek kullanımı bakar (SHA-152).
    /// </summary>
    public interface IAutoSpecialBlocker
    {
        bool BlocksAutoShieldSpecial { get; }
    }

    /// <summary>
    /// Klavye/fare ve gamepad girişini okuyup PlayerMovement ve PlayerCombat'a iletir.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerInputReader : MonoBehaviour
    {
        private PlayerMovement movement;
        private int moveSector = -1;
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
        public bool IsSpecialPressed => specialAction != null && specialAction.enabled && Pressed(specialAction);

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
        public static Vector2? ResolveTouchAim(Vector2 stick, Vector2 move) => ResolveTouchAim(stick, null, move);

        /// <summary>
        /// Dokunmatik nişan (SHA-133): tuştan sürükleme varsa o, yoksa görüşteki en yakın düşman (otomatik nişan), o da
        /// yoksa yürüme yönü; hiçbiri yoksa null.
        /// </summary>
        public static Vector2? ResolveTouchAim(Vector2 stick, Vector2? nearestEnemy, Vector2 move)
        {
            if (stick.sqrMagnitude >= AimStickDeadZone * AimStickDeadZone)
                return stick.normalized;
            if (nearestEnemy.HasValue && nearestEnemy.Value.sqrMagnitude > 0f)
                return nearestEnemy.Value.normalized;
            if (move.sqrMagnitude >= AimStickDeadZone * AimStickDeadZone)
                return move.normalized;
            return null;
        }

        /// <summary>Telefonda büyücünün düşman aradığı uzaklık: ok menzili kadar (savaşçı TouchCombatAssist.AimRange).</summary>
        public const float AutoTargetRange = 7f;

        private PlayerGrit grit;

        /// <summary>Telefonda otomatik nişan ve otomatik blok (yalnızca TouchControls açıkken).</summary>
        private readonly TouchCombatAssist assist = new TouchCombatAssist();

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

        // Telefonda dokunmatik kontrol aynı karede TouchInput'a yazar; eylemin "<Gamepad>/..." bağı oradaki anahtardır.
        // Sanal gamepad'den okumak bir kare geç kalır (Input System olayı sonraki karede işler).
        private readonly System.Collections.Generic.Dictionary<InputAction, string> touchPaths =
            new System.Collections.Generic.Dictionary<InputAction, string>();

        private string TouchPath(InputAction action)
        {
            if (!TouchControls || action == null)
                return null;
            if (touchPaths.TryGetValue(action, out var path))
                return path;
            foreach (var binding in action.bindings)
            {
                if (binding.path != null && binding.path.StartsWith("<Gamepad>/", System.StringComparison.Ordinal))
                {
                    path = binding.path;
                    break;
                }
            }
            touchPaths[action] = path;
            return path;
        }

        private Vector2 Vector(InputAction action) =>
            TouchInput.TryGetVector(TouchPath(action), out var value) ? value : action.ReadValue<Vector2>();

        private bool Pressed(InputAction action)
        {
            var path = TouchPath(action);
            return TouchInput.Knows(path) ? TouchInput.IsPressed(path) : action.IsPressed();
        }

        private bool PressedNow(InputAction action)
        {
            var path = TouchPath(action);
            return TouchInput.Knows(path) ? TouchInput.WasPressedThisFrame(path) : action.WasPressedThisFrame();
        }

        private bool ReleasedNow(InputAction action)
        {
            var path = TouchPath(action);
            return TouchInput.Knows(path) ? TouchInput.WasReleasedThisFrame(path) : action.WasReleasedThisFrame();
        }

        private void Update()
        {
            // Telefonda çubuk az itilse de tam hız (SHA-164): kayma hissi yok, yön analog kalır.
            // Telefonda yürüme serbest joystick (SHA-209); 8 yön kilidi (SHA-205) MobileTuning.EightWayMove ile açılır.
            var move = TouchControls ? Core.MobileTuning.StickToMove(Vector(moveAction)) : Vector(moveAction);
            if (TouchControls && Core.MobileTuning.EightWayMove)
                move = Core.MobileTuning.SnapToEightDirections(move, ref moveSector);
            movement.SetMoveInput(move);
            if (PressedNow(interactAction) && (interactor == null || !interactor.TryInteract()))
                interactFallback?.TryUse();
            // İksir sersemken de içilebilir (kaçamıyorken kurtarsın).
            if (potionAction != null && PressedNow(potionAction))
                (potions != null ? potions : potions = GetComponent<PotionBelt>())?.TryDrink();
            // Telefonda iksir tuşu yok (SHA-226): can azalınca kendiliğinden.
            if (TouchControls)
                AutoPotion();
            if (TouchControls)
                AutoUse(move);

            if (combat == null || !combat.enabled)
                return;
            // Sersemken (ör. Dev Minotor'un hücumu) saldıramaz, bloklayamaz, atılamaz.
            if (stagger != null && stagger.IsStunned)
            {
                combat.SetBlocking(false);
                return;
            }

            // Nişan saldırıdan önce güncellenir: tıklanan karede de doğru yöne vurulsun.
            var aimStick = Vector(aimStickAction);
            var enemyDistance = float.PositiveInfinity;
            var nearestEnemy = TouchControls
                ? TouchCombatAssist.NearestEnemyDirection(transform.position,
                    combat.MeleeEnabled ? TouchCombatAssist.AimRange : AutoTargetRange, out enemyDistance)
                : null;
            var aim = TouchControls
                ? ResolveTouchAim(aimStick, nearestEnemy, move)
                : ResolveAim(transform.position, aimStick, MouseWorldPosition());
            if (aim.HasValue)
                combat.SetAim(aim.Value);

            // Telefonda savaşçının Blok tuşu yok: darbe inmek üzereyken kalkan kendiliğinden o yöne kalkar (takla atarken değil).
            Vector2? guard = null;
            if (TouchControls && combat.MeleeEnabled)
            {
                if (dodge != null && dodge.IsDodging)
                    assist.Release();
                else
                {
                    // Nişan (en yakın düşman) yukarıda verildi: kalkan yalnız o yöndeki tehdide kalkar (SHA-196),
                    // her saldırıya değil, blok şansıyla (SHA-200).
                    assist.BlockChance = combat.AutoBlockChance;
                    guard = assist.GuardDirection(transform, combat.Aim);
                }
            }
            if (guard.HasValue)
                combat.SetAim(guard.Value);
            combat.SetBlocking(Pressed(blockAction) || guard.HasValue);
            // Kalkan tutulurken kılıç savrulmaz (TryAttack reddeder); kalkan yeteneği varsa kalkanla vurur.
            // Telefon: saldırı tuşu basılı kaldıkça saldırır (TryAttack bekleme süresini kendisi tutar); blokta bir
            // basış bir kalkan vuruşu.
            // Bilgisayar: saldırı tuşu (fare, kol) basılı kaldıkça saldırır / büyü atar; bekleme süresini TryAttack ve
            // TryCast tutar. Basış bir arayüz düğmesindeyse tutuş saymaz. Blokta bir basış bir kalkan vuruşu.
            if (PressedNow(attackAction))
                attackHeld = !ClickedOnUiButton();
            else if (!Pressed(attackAction))
                attackHeld = false;
            var attack = !TouchControls && (combat.IsBlocking ? PressedNow(attackAction) && attackHeld : attackHeld);
            // Büyücü (kılıç kapalı): sol tık büyü atar. Bileşen oyun başında eklenmiş olabilir.
            if (!combat.MeleeEnabled && caster == null)
                caster = GetComponent<MageCasting>();
            // Element tuşları (yalnızca büyücü): atıştan önce, aynı karede basılan element de büyüye girsin.
            if (caster != null && caster.enabled)
                for (var i = 0; i < elementActions.Length; i++)
                    if (PressedNow(elementActions[i]))
                        caster.AddElement((MagicElement)i);
            var mage = !combat.MeleeEnabled && caster != null && caster.enabled;
            if (mage)
                caster.AutoCharge = TouchControls;
            // Telefonda saldırı kendiliğinden (SHA-139; yürürken de): savaşçı kılıç menzilindeki, büyücü ok menzilindeki en yakın
            // düşmana. Kalkan (otomatik blok) kalkmışken Gerilim
            // doluysa Kalkan Darbesi kendiliğinden vurulur.
            if (TouchControls && nearestEnemy.HasValue)
            {
                if (mage)
                    // Telefonda büyücü kendiliğinden yalnız temel ok atar; ok kombonun elementini çubuğa ekler (SHA-145).
                    attack = enemyDistance <= caster.BoltRange * TouchCombatAssist.AutoCastRangeFraction;
                else if (combat.IsBlocking)
                    attack = (grit != null || (grit = GetComponent<PlayerGrit>()) != null) && bash != null && bash.enabled && grit != null && grit.Fraction >= 0.999f &&
                             enemyDistance <= combat.AttackRange + TouchCombatAssist.AutoAttackMargin;
                else
                    attack = enemyDistance <= combat.AttackRange + TouchCombatAssist.AutoAttackMargin;
            }
            // Telefonda yakında düşman yoksa kırılabilir eşyalara (fıçı, küp, vazo) da kendiliğinden vurulur; Meteorit
            // Kılıcı takılıyken kılıç menzilindeki tuzaklara da (SHA-213), hangisi yakınsa.
            else if (TouchControls && !combat.IsBlocking && !guard.HasValue)
            {
                var propRange = mage ? TouchCombatAssist.PropCastRange : combat.AttackRange + TouchCombatAssist.AutoAttackMargin;
                var prop = Combat.AutoTargetProps.Nearest(transform.position, propRange, out var propDistance);
                if (!mage && combat.BreaksTraps)
                {
                    var trap = Combat.AutoTargetProps.NearestTrap(transform.position, propRange, out var trapDistance);
                    if (trap.HasValue && trapDistance < propDistance)
                        prop = trap;
                }
                if (prop.HasValue)
                {
                    combat.SetAim(prop.Value);
                    attack = true;
                }
            }
            // Büyücü: sağ tık (blok tuşu) çevrene atar; kalkanı yok.
            if (mage && PressedNow(blockAction))
                caster.TryCastAround();
            // Telefonda büyücü (SHA-150): çubuk dolunca büyü kendiliğinden; kuşatılmışsa çevreye, değilse en güçlü hedefe
            // (boss > seçkin > en yakın). O kare temel ok atılmaz.
            if (TouchControls && mage && caster.Queue.IsFull && TryAutoCastCharged())
                attack = false;
            // Telefonda ışınlanma ve takla hep oyuncunun tuşunda (SHA-192): kendiliğinden kaçış yok.
            if (attack && mage && TouchControls)
                caster.TryCastBasic();
            else if (attack && mage)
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
            if (dodge != null && dodge.enabled && PressedNow(dodgeAction))
                dodge.TryDodge(move);
            // Telefonda takla yok (SHA-227): düşman yakındayken bekleme her dolduğunda yerinde atılım anı.
            else if (TouchControls && dodge != null && dodge.enabled && enemyDistance <= AutoPulseRange)
                dodge.TryPulse(nearestEnemy ?? move);
            // Telefonda büyücünün tuşu yok: büyü dolunca kendiliğinden, yol sandık kartlarıyla (SHA-150/151).
            if (mage && TouchControls)
                return;
            if (mage)
            {
                // Büyücüde Z / R tarif tuşu: basılı tut = çubuğu kaydet, kısa bas = tarifi at.
                HandleRecipe(0, specialAction);
                HandleRecipe(1, shieldSpecialAction);
                return;
            }
            if (PressedNow(specialAction))
                SpecialPressed?.Invoke();
            if (PressedNow(shieldSpecialAction))
                ShieldSpecialPressed?.Invoke();
            if (TouchControls)
                AutoWarrior(nearestEnemy.HasValue ? enemyDistance : float.PositiveInfinity);
        }

        private Combat.Health ownHealth;

        private void AutoPotion()
        {
            if (ownHealth == null && (ownHealth = GetComponent<Combat.Health>()) == null)
                return;
            if (ownHealth.IsDead || ownHealth.Max <= 0 ||
                ownHealth.Current > ownHealth.Max * Core.MobileTuning.AutoPotionHealthFraction)
                return;
            (potions != null ? potions : potions = GetComponent<PotionBelt>())?.TryDrink();
        }

        /// <summary>Telefonda kullanılabilir bir şeyin yanında bu kadar durunca (yürümeden) kendiliğinden kullanılır (sn).</summary>
        public const float AutoInteractDelay = 0.45f;

        /// <summary>Telefonda atılım anı bu yakınlıkta düşman varken (birim; SHA-227).</summary>
        public const float AutoPulseRange = 2.5f;

        /// <summary>Kalkan duvarı gibi şeyler telefonda bu yarıçapta düşman yokken kendiliğinden alınır (birim; SHA-222).</summary>
        public const float CalmRadius = 5f;

        private IInteractable lingerTarget;
        private float lingerSince;

        /// <summary>
        /// Telefonda Kullan tuşu yok (SHA-153): sandık, sunak, eşya gibi şeylerin yanında yürümeden kısa süre durunca
        /// kendiliğinden kullanılır (yanından geçerken değil). İksiri oyuncu küçük tuşla kendisi içer (SHA-161).
        /// Kendi dikilmiş kalkan duvarı kendiliğinden sökülmez.
        /// </summary>
        private void AutoUse(Vector2 move)
        {
            // Diken ve çukurun önünde kendiliğinden takla yok: takla telefonda düğmeyle.
            var target = interactor != null && interactor.isActiveAndEnabled ? interactor.Focused : null;
            var blocked = target is INoAutoInteract &&
                          !(target is ICalmAutoInteract && TouchCombatAssist.EnemiesWithin(transform.position, CalmRadius) == 0);
            if (blocked || move.sqrMagnitude > 0.04f || target == null || !target.CanInteract)
            {
                lingerTarget = null;
                return;
            }
            if (!ReferenceEquals(target, lingerTarget))
            {
                lingerTarget = target;
                lingerSince = Time.time;
                return;
            }
            if (Time.time - lingerSince < AutoInteractDelay)
                return;
            lingerTarget = null;
            interactor.TryInteract();
        }

        /// <summary>Telefonda savaşçı yetenekleri bu kadar yakında düşman varken kendiliğinden (birim).</summary>
        public const float AutoSkillRange = 3.5f;
        /// <summary>Kendiliğinden yetenek denemeleri arası (sn; bekleme süresini yeteneğin kendisi tutar).</summary>
        public const float AutoSkillInterval = 0.5f;

        private float nextAutoSkillAt;
        private Equipment.EquipmentEffects equipmentEffects;
        private IAutoSpecialBlocker[] specialBlockers;

        /// <summary>
        /// Telefonda savaşçı (SHA-152; tuşu yok): kılıç ve kalkan yetenekleri yakında düşman varken kendiliğinden. Kalkan
        /// yeteneği geri alma / geri dönme gibi ikinci basışlarda tetiklenmez (dikilen duvar kendiliğinden sökülmez, hayalet
        /// görüntüye kendiliğinden dönülmez). Takla oyuncunun tuşunda (SHA-192).
        /// </summary>
        private void AutoWarrior(float enemyDistance)
        {
            if (enemyDistance > AutoSkillRange || Time.time < nextAutoSkillAt)
                return;
            nextAutoSkillAt = Time.time + AutoSkillInterval;
            if (equipmentEffects == null)
                equipmentEffects = GetComponent<Equipment.EquipmentEffects>();
            specialBlockers ??= GetComponents<IAutoSpecialBlocker>();
            SpecialPressed?.Invoke();
            var blocked = equipmentEffects != null && equipmentEffects.HasGhostImage;
            foreach (var blocker in specialBlockers)
                blocked |= blocker != null && blocker.BlocksAutoShieldSpecial;
            if (!blocked)
                ShieldSpecialPressed?.Invoke();
        }

        /// <summary>Dolu çubuğu atar: kuşatılmışsa çevreye, yoksa menzildeki en güçlü hedefe (SHA-150).</summary>
        /// <summary>Yörünge kartı varken telefonda çevreye atış bu kadar düşmanda (SHA-156; yoksa SurroundCount).</summary>
        public const int OrbitSurroundCount = 2;

        private bool TryAutoCastCharged()
        {
            var from = (Vector2)transform.position;
            var surround = caster.HasOrbit ? OrbitSurroundCount : TouchCombatAssist.SurroundCount;
            if (TouchCombatAssist.EnemiesWithin(from, TouchCombatAssist.SurroundRadius) >= surround)
                return caster.TryCastCharged(true);
            var target = TouchCombatAssist.PriorityTargetDirection(from, caster.BoltRange * TouchCombatAssist.AutoCastRangeFraction, out _);
            if (!target.HasValue)
                return false;
            combat.SetAim(target.Value);
            return caster.TryCastCharged(false);
        }

        /// <summary>Saldırı tuşu oyun alanında basıldı ve hâlâ basılı (arayüz tıklaması değil).</summary>
        private bool attackHeld;

        /// <summary>Tarif tuşu bu kadar basılı tutulunca çubuktaki dizilim kaydedilir (bırakınca atılmaz).</summary>
        public const float RecipeHoldSeconds = 0.4f;

        private readonly float[] recipeHeldSince = { -1f, -1f };
        private readonly bool[] recipeSaved = new bool[2];

        private void HandleRecipe(int slot, InputAction action)
        {
            if (PressedNow(action))
            {
                recipeHeldSince[slot] = Time.time;
                recipeSaved[slot] = false;
            }
            if (recipeHeldSince[slot] < 0f)
                return;
            if (Pressed(action) && !recipeSaved[slot] && Time.time - recipeHeldSince[slot] >= RecipeHoldSeconds)
            {
                // Çubuk boşsa kaydedilmez ama bırakınca da atılmaz.
                caster.SaveRecipe(slot);
                recipeSaved[slot] = true;
            }
            if (!Pressed(action))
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
