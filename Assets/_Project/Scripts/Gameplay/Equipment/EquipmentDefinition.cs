using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    public enum EquipmentSlot
    {
        Weapon,
        Shield,
        /// <summary>Gövdeye giyilen zırh: gövdenin her karesine o karenin zırh katmanı yapıştırılır (CharacterLook).</summary>
        Armor,
    }

    /// <summary>Parçanın kazandırdığı yetenek (değerlerin dışında).</summary>
    public enum EquipmentAbility
    {
        None,
        /// <summary>Kalkan tutulurken saldırı tuşu: kalkanla öne vurur (ShieldBash).</summary>
        ShieldBash,
        /// <summary>Kılıç savurması değdiği tuzakları kırar (Meteorit Kılıç).</summary>
        BreakTraps,
        /// <summary>Etkileşim tuşu (yakında alınacak bir şey yokken): kalkan önüne duvar olarak dikilir (Meteorit Kalkan).</summary>
        PlaceableWall,
    }

    /// <summary>
    /// Takılıp çıkarılabilen bir silah ya da kalkan: görseli ve oyuncuya kattığı değerler.
    /// Silah görseli yukarıyı gösterir, gripPixel kabzanın tutulduğu piksel (sol üstten).
    /// Kalkanın 5 görünüşü vardır: ön, ön çapraz, yan, arka çapraz, arka (doğu yönleri aynalanır).
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Equipment Definition", fileName = "Equipment")]
    public class EquipmentDefinition : ScriptableObject
    {
        public const int ShieldViewCount = 5;

        public string id = "equipment";
        public string displayName = "Ekipman";
        public EquipmentSlot slot = EquipmentSlot.Weapon;
        [Tooltip("Silah: yukarıyı gösteren görsel. Kalkan: kullanılmaz.")]
        public Sprite weaponSprite;
        [Tooltip("Silahın tutulduğu piksel (sol üstten).")]
        public Vector2 gripPixel;
        [Tooltip("Kalkan görünüşleri: ön, ön çapraz, yan, arka çapraz, arka.")]
        public Sprite[] shieldViews = new Sprite[0];
        [Tooltip("Zırh: gövde karelerinin zırh katmanları (adları gövde karesiyle aynı, ör. body_idle_south_0).")]
        public Sprite[] armorFrames = new Sprite[0];
        [Tooltip("Zırh: yerde ve menüde görünen resmi.")]
        public Sprite armorIcon;
        [Tooltip("Takılıyken oyuncuya kattığı değerler (ör. silah hasarı, blok).")]
        public List<StatModifier> modifiers = new List<StatModifier>();
        [Tooltip("Takılıyken kazandırdığı yetenek.")]
        public EquipmentAbility ability = EquipmentAbility.None;
        [Tooltip("Takılıyken sonraki bölümlerde sandık çıkma olasılığına ekleme (0.05 = +%5).")]
        public float chestChanceBonus;
        [Tooltip("Yeşil ve üstü tierde etrafında tier renginde aura olur mu (tahta eşyalarda kapalı).")]
        public bool tierGlow = true;
        [Tooltip("Beş tierin (beyaz, yeşil, mavi, mor, turuncu) bu eşyaya kattıkları; sırası EquipmentTier.")]
        public EquipmentTierData[] tiers = NewTiers();

        public static EquipmentTierData[] NewTiers()
        {
            var list = new EquipmentTierData[EquipmentTiers.Count];
            for (var i = 0; i < list.Length; i++)
                list[i] = new EquipmentTierData();
            return list;
        }

        /// <summary>Bu tierdeki eşyanın oyuncuya kattıkları: temel değerler ve tierin eklemeleri.</summary>
        public List<StatModifier> ModifiersFor(EquipmentTier tier)
        {
            var result = new List<StatModifier>(modifiers);
            var index = (int)tier;
            if (tiers != null && index >= 0 && index < tiers.Length && tiers[index] != null)
                result.AddRange(tiers[index].modifiers);
            return result;
        }

        /// <summary>Silah görselinin ortasının tutma noktasına göre konumu (birim): kabza pivotta olsun diye görsel kaydırılır.</summary>
        public static Vector2 GripOffset(Sprite sprite, Vector2 gripPixel)
        {
            if (sprite == null)
                return Vector2.zero;
            var size = sprite.rect.size;
            return new Vector2(size.x / 2f - (gripPixel.x + 0.5f), (gripPixel.y + 0.5f) - size.y / 2f) / sprite.pixelsPerUnit;
        }

        public bool IsValid => slot switch
        {
            EquipmentSlot.Weapon => weaponSprite != null,
            EquipmentSlot.Shield => shieldViews != null && shieldViews.Length == ShieldViewCount,
            _ => armorFrames != null && armorFrames.Length > 0,
        };
    }
}
