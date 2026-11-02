using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Silahı ve kalkanı gövdenin o anki karesine göre ele oturtur: konum, açı, gövdenin önünde/arkasında çizim
    /// ve görünürlük CharacterSockets'tan gelir. Silah görseli yukarıyı gösterir; kabzası tutma noktasına oturur.
    /// Soket gövdenin aynalanmasını isterse (bodyFlip: ör. yukarı/aşağıda kılıç ve kalkan yer değiştirsin) gövde de aynalanır.
    /// Oyuncuda EquipmentTuning varsa onun ince ayarları (kayma, açı, önde/arkada, kalkan görünüşü) soketin üstüne eklenir.
    /// Gövde animatörden sonra çalışsın diye LateUpdate'te uygulanır.
    /// </summary>
    public class EquipmentRig : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private CharacterSockets sockets;
        [Header("Silah")]
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private SpriteRenderer weapon;
        [Tooltip("Silah görselinin ortasının tutma noktasına göre konumu (birim, görsel yukarıyı gösterirken).")]
        [SerializeField] private Vector2 weaponGripOffset;
        [Header("Kalkan")]
        [SerializeField] private Transform shieldPivot;
        [SerializeField] private SpriteRenderer shield;
        [Tooltip("Kalkan görünüşleri: ön, ön çapraz, yan, arka çapraz, arka.")]
        [SerializeField] private Sprite[] shieldViews = new Sprite[0];
        [Tooltip("Gövdenin bir üstü saç katmanının (CharacterLook): öndeki kalkan ve kılıç saçın da önünde.")]
        [SerializeField] private int frontOrderOffset = 2;
        [Tooltip("Kılıç da kalkan da öndeyken kılıç kalkanın üstünde çizilsin (kalkan kılıcı örtmesin).")]
        [SerializeField] private int weaponFrontOrderOffset = 3;
        [SerializeField] private int behindOrderOffset = -1;
        [Header("El")]
        [Tooltip("Kılıç gövdenin önündeyken yumruk (HandMasks) kılıcın üstüne bir kez daha çizilir:\n" +
                 "kabza elin altında kalır, el kılıcı tutuyormuş gibi görünür.")]
        [SerializeField] private bool coverHand = true;
        [Tooltip("Kabza soketin yerine yumruğun ortasına oturur (kılıç yumruğun içinden geçer).")]
        [SerializeField] private bool gripAtHandCenter = true;

        private SpriteRenderer handCover;
        private SpriteMask handMask;
        private MaterialPropertyBlock handBlock;
        private HandMasks hands;
        private bool handsLooked;
        private bool handFound;

        private Sprite applied;
        private EquipmentTuning tuning;
        private bool tuningLooked;
        private int appliedVersion = -1;

        public SpriteRenderer Weapon => weapon;
        public SpriteRenderer Shield => shield;

        public void Configure(SpriteRenderer bodyRenderer, CharacterSockets socketData,
            Transform weaponRoot, SpriteRenderer weaponRenderer, Vector2 gripOffset,
            Transform shieldRoot, SpriteRenderer shieldRenderer, Sprite[] shieldSprites)
        {
            body = bodyRenderer;
            sockets = socketData;
            weaponPivot = weaponRoot;
            weapon = weaponRenderer;
            weaponGripOffset = gripOffset;
            shieldPivot = shieldRoot;
            shield = shieldRenderer;
            shieldViews = shieldSprites ?? new Sprite[0];
            applied = null;
        }

        /// <summary>Takılı silahın görselini değiştirir (null = elde silah yok).</summary>
        public void SetWeapon(Sprite sprite, Vector2 gripOffset)
        {
            if (weapon != null)
                weapon.sprite = sprite;
            weaponGripOffset = gripOffset;
            applied = null;
            Apply();
        }

        /// <summary>Takılı kalkanın görünüşlerini değiştirir (boş = kalkan yok).</summary>
        public void SetShield(Sprite[] views)
        {
            shieldViews = views ?? new Sprite[0];
            if (shield != null && shieldViews.Length == 0)
                shield.sprite = null;
            applied = null;
            Apply();
        }

        /// <summary>
        /// Takılı kalkanın o yön ve animasyonda elde nasıl göründüğü (görünüş, aynalama, açı; ince ayarlar dahil).
        /// Yere dikilen kalkan elde tutuluyormuş gibi görünsün diye kullanılır.
        /// </summary>
        /// <summary>Soket bu gövde karesini aynalatıyor mu (bodyFlip)? Saç da buna göre aynalanır (CharacterLook).</summary>
        public bool MirrorsBody(Sprite frame) => sockets != null && sockets.TryGet(frame, out var socket) && socket.bodyFlip;

        public bool TryGetHeldShield(int direction, EquipmentPose pose, out Sprite sprite, out bool flip, out float angle)
        {
            sprite = null;
            flip = false;
            angle = 0f;
            if (sockets == null || shieldViews.Length == 0)
                return false;
            foreach (var frame in sockets.Frames)
            {
                if (frame.direction != direction || frame.pose != pose)
                    continue;
                if (!tuningLooked)
                {
                    tuning = GetComponent<EquipmentTuning>();
                    tuningLooked = true;
                }
                var settings = tuning != null ? tuning.Adjustments : null;
                var tweak = settings != null ? settings.Resolve(direction, pose) : EquipmentAdjustments.Adjustment.None;
                var view = tweak.shieldView >= 0 ? tweak.shieldView : frame.shieldView;
                sprite = view >= 0 && view < shieldViews.Length ? shieldViews[view] : null;
                flip = frame.shieldFlip;
                angle = tweak.shieldAngle;
                return sprite != null;
            }
            return false;
        }

        /// <summary>Silahın dönüşü: görsel yukarıyı (90°) gösterir, istenen açıya çevrilir.</summary>
        public static float WeaponRotation(float angle) => angle - 90f;

        private void LateUpdate()
        {
            Apply();
            UpdateHandCover();
        }

        /// <summary>Kabzanın üstüne çizilen yumruk (yoksa null).</summary>
        public SpriteRenderer HandCover => handCover;
        public SpriteMask HandCoverMask => handMask;

        public bool CoverHand
        {
            get => coverHand;
            set => coverHand = value;
        }

        public bool GripAtHandCenter
        {
            get => gripAtHandCenter;
            set
            {
                gripAtHandCenter = value;
                applied = null;
            }
        }

        /// <summary>El maskeleri (Resources; testlerde elle verilebilir).</summary>
        public HandMasks Hands
        {
            get
            {
                if (!handsLooked)
                {
                    hands = HandMasks.Current;
                    handsLooked = true;
                }
                return hands;
            }
            set
            {
                hands = value;
                handsLooked = true;
                applied = null;
            }
        }

        /// <summary>
        /// Kılıç öndeyken gövdenin bir kopyası, yalnızca yumruğun pikselleri görünecek şekilde (karenin el maskesi,
        /// SpriteMask) kılıcın bir üstüne çizilir; böylece kabza her açıda yumruğun altında kalır. Kılıç arkadaysa el
        /// zaten önde: kopya kapanır. Gövdeyle aynı kare, aynalama, renk ve malzeme kullanılır (vurulma parlaması dahil).
        /// </summary>
        public void UpdateHandCover()
        {
            var maskSprite = coverHand && body != null && weapon != null && weapon.enabled && weapon.sprite != null &&
                             weapon.sortingOrder > body.sortingOrder && Hands != null && handFound
                ? Hands.MaskSprite(body.sprite)
                : null;
            if (maskSprite == null)
            {
                if (handCover != null)
                    handCover.enabled = false;
                if (handMask != null)
                    handMask.enabled = false;
                return;
            }
            EnsureHandCover();

            handCover.sprite = body.sprite;
            handCover.flipX = body.flipX;
            handCover.color = body.color;
            handCover.sharedMaterial = body.sharedMaterial;
            handCover.sortingLayerID = body.sortingLayerID;
            handCover.sortingOrder = weapon.sortingOrder + 1;
            body.GetPropertyBlock(handBlock);
            handCover.SetPropertyBlock(handBlock);
            handCover.enabled = true;

            // Maske gövdeyle aynı yerde; gövde aynalanınca maske de aynalanır (SpriteMask'ta flipX yok).
            handMask.sprite = maskSprite;
            handMask.transform.localScale = new Vector3(body.flipX ? -1f : 1f, body.flipY ? -1f : 1f, 1f);
            handMask.isCustomRangeActive = true;
            handMask.frontSortingLayerID = body.sortingLayerID;
            handMask.backSortingLayerID = body.sortingLayerID;
            handMask.frontSortingOrder = handCover.sortingOrder;
            handMask.backSortingOrder = handCover.sortingOrder - 1;
            handMask.enabled = true;
        }

        private void EnsureHandCover()
        {
            if (handCover != null && handMask != null)
                return;
            handBlock ??= new MaterialPropertyBlock();
            // Kaydedilmez: sahne/prefab kurulumuna girmez, oyunda ilk gerektiğinde kurulur.
            var cover = new GameObject("HandCover") { hideFlags = HideFlags.DontSave };
            cover.transform.SetParent(body.transform, false);
            handCover = cover.AddComponent<SpriteRenderer>();
            handCover.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            var mask = new GameObject("HandMask") { hideFlags = HideFlags.DontSave };
            mask.transform.SetParent(body.transform, false);
            handMask = mask.AddComponent<SpriteMask>();
            handMask.alphaCutoff = 0.5f;
        }

        /// <summary>Karenin el maskesi.</summary>
        private bool TryHand(SocketFrame frame, out HandMask hand)
        {
            hand = default;
            return Hands != null && Hands.TryGet(frame.body, out hand);
        }

        /// <summary>
        /// Kabzanın oturduğu nokta (soket düzleminde): soket + ince ayar kayması, açıksa yumruğun ortasına düzeltilmiş.
        /// İnce ayar kılıcı yumruğun ortasından kaydırır (maske yeniden kurulmadan).
        /// </summary>
        public Vector2 GripPoint(SocketFrame frame, Vector2 tuningOffset = default,
            EquipmentAdjustments.Hand handRule = EquipmentAdjustments.Hand.Unchanged)
        {
            var grip = HandMask.GripOf(frame.weapon, tuningOffset);
            return gripAtHandCenter && handRule != EquipmentAdjustments.Hand.Under && TryHand(frame, out var hand)
                ? grip + hand.Correction
                : grip;
        }

        /// <summary>Gövdenin şu anki karesine göre silahı/kalkanı yerleştirir (testlerde elle çağrılabilir).</summary>
        public void Apply()
        {
            if (!tuningLooked)
            {
                tuning = GetComponent<EquipmentTuning>();
                tuningLooked = true;
            }
            var settings = tuning != null ? tuning.Adjustments : null;
            var version = settings != null ? settings.Version : 0;
            if (body == null || sockets == null || (body.sprite == applied && version == appliedVersion))
                return;
            applied = body.sprite;
            appliedVersion = version;

            if (!sockets.TryGet(body.sprite, out var frame))
            {
                SetVisible(weapon, false);
                SetVisible(shield, false);
                return;
            }

            body.flipX = frame.bodyFlip;
            var bodyOffset = (Vector2)body.transform.localPosition;
            var order = body.sortingOrder;
            var tweak = settings != null ? settings.Resolve(frame.direction, frame.pose) : EquipmentAdjustments.Adjustment.None;
            var ppu = sockets.PixelsPerUnit;

            if (weapon != null && weaponPivot != null)
            {
                weaponPivot.localPosition = bodyOffset + sockets.ToLocal(GripPoint(frame, tweak.weaponOffset, tweak.hand));
                // "Kabza elin üstünde": yumruk öne çizilmez. "El kabzanın üstünde": bulunduğu her karede çizilir.
                // Seçim yoksa yalnızca animasyonun her karesinde yumruk bulunduysa (bir anda belirip kaybolmasın).
                handFound = tweak.hand != EquipmentAdjustments.Hand.Under && TryHand(frame, out var hand) &&
                            (hand.steady || tweak.hand == EquipmentAdjustments.Hand.Over);
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, WeaponRotation(frame.weaponAngle + tweak.weaponAngle));
                weapon.transform.localPosition = weaponGripOffset;
                var weaponFront = Front(frame.weaponFront, tweak.weaponLayer);
                weapon.sortingOrder = order + (weaponFront ? weaponFrontOrderOffset : behindOrderOffset);
                SetVisible(weapon, frame.weaponVisible && weapon.sprite != null);
            }

            if (shield != null && shieldPivot != null)
            {
                shieldPivot.localPosition = bodyOffset + sockets.ToLocal(frame.shield) + tweak.shieldOffset / ppu;
                shieldPivot.localRotation = Quaternion.Euler(0f, 0f, tweak.shieldAngle);
                var view = tweak.shieldView >= 0 ? tweak.shieldView : frame.shieldView;
                shield.sprite = view >= 0 && view < shieldViews.Length ? shieldViews[view] : null;
                shield.flipX = frame.shieldFlip;
                shield.sortingOrder = order + (Front(frame.shieldFront, tweak.shieldLayer) ? frontOrderOffset : behindOrderOffset);
                SetVisible(shield, shield.sprite != null);
            }
        }

        private static bool Front(bool socketFront, EquipmentAdjustments.Layer layer) =>
            layer == EquipmentAdjustments.Layer.Unchanged ? socketFront : layer == EquipmentAdjustments.Layer.Front;

        private static void SetVisible(SpriteRenderer renderer, bool visible)
        {
            if (renderer != null)
                renderer.enabled = visible;
        }
    }
}
