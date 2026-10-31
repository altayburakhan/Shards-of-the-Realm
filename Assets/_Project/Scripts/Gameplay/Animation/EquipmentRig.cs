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

        private void LateUpdate() => Apply();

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
                weaponPivot.localPosition = bodyOffset + sockets.ToLocal(frame.weapon) + tweak.weaponOffset / ppu;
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
