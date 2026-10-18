using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Silahı ve kalkanı gövdenin o anki karesine göre ele oturtur: konum, açı, gövdenin önünde/arkasında çizim
    /// ve görünürlük CharacterSockets'tan gelir. Silah görseli yukarıyı gösterir; kabzası tutma noktasına oturur.
    /// Soket gövdenin aynalanmasını isterse (bodyFlip: ör. yukarı/aşağıda kılıç ve kalkan yer değiştirsin) gövde de aynalanır.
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
        [SerializeField] private int frontOrderOffset = 1;
        [Tooltip("Kılıç da kalkan da öndeyken kılıç kalkanın üstünde çizilsin (kalkan kılıcı örtmesin).")]
        [SerializeField] private int weaponFrontOrderOffset = 2;
        [SerializeField] private int behindOrderOffset = -1;

        private Sprite applied;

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

        /// <summary>Silahın dönüşü: görsel yukarıyı (90°) gösterir, istenen açıya çevrilir.</summary>
        public static float WeaponRotation(float angle) => angle - 90f;

        private void LateUpdate() => Apply();

        /// <summary>Gövdenin şu anki karesine göre silahı/kalkanı yerleştirir (testlerde elle çağrılabilir).</summary>
        public void Apply()
        {
            if (body == null || sockets == null || body.sprite == applied)
                return;
            applied = body.sprite;

            if (!sockets.TryGet(body.sprite, out var frame))
            {
                SetVisible(weapon, false);
                SetVisible(shield, false);
                return;
            }

            body.flipX = frame.bodyFlip;
            var bodyOffset = (Vector2)body.transform.localPosition;
            var order = body.sortingOrder;

            if (weapon != null && weaponPivot != null)
            {
                weaponPivot.localPosition = bodyOffset + sockets.ToLocal(frame.weapon);
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, WeaponRotation(frame.weaponAngle));
                weapon.transform.localPosition = weaponGripOffset;
                weapon.sortingOrder = order + (frame.weaponFront ? weaponFrontOrderOffset : behindOrderOffset);
                SetVisible(weapon, frame.weaponVisible && weapon.sprite != null);
            }

            if (shield != null && shieldPivot != null)
            {
                shieldPivot.localPosition = bodyOffset + sockets.ToLocal(frame.shield);
                shield.sprite = frame.shieldView >= 0 && frame.shieldView < shieldViews.Length ? shieldViews[frame.shieldView] : null;
                shield.flipX = frame.shieldFlip;
                shield.sortingOrder = order + (frame.shieldFront ? frontOrderOffset : behindOrderOffset);
                SetVisible(shield, shield.sprite != null);
            }
        }

        private static void SetVisible(SpriteRenderer renderer, bool visible)
        {
            if (renderer != null)
                renderer.enabled = visible;
        }
    }
}
