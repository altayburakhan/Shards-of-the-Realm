using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    public enum EquipmentSlot
    {
        Weapon,
        Shield,
        /// <summary>Zırh: karakterde görünmez (görünüş sınıfın sabit zırhı, ClassArmor), yalnız değerleri işler.</summary>
        Armor,
        /// <summary>Ayakkabı: karakterde görünmez, yalnız değerleri işler.</summary>
        Boots,
        /// <summary>Eldiven: karakterde görünmez, yalnız değerleri işler.</summary>
        Gloves,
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

        public const string StarterWeaponId = "wooden_sword";
        public const string StarterShieldId = "wooden_shield";
        /// <summary>Büyücünün başlangıç asası (düşmez, atılamaz).</summary>
        public const string StarterStaffId = "wooden_staff";
        /// <summary>Büyücünün başlangıç odağı (kalkan yuvası; düşmez, atılamaz).</summary>
        public const string StarterFocusId = "apprentice_focus";

        public string id = "equipment";

        /// <summary>Başlangıç takımı (Tahta Kılıç ve Kalkan): yere atılamaz, hep envanterde kalır.</summary>
        public bool IsStarter => id == StarterWeaponId || id == StarterShieldId || id == StarterStaffId || id == StarterFocusId;

        [Tooltip("Hangi sınıfa düşer: boş = savaşçıya (kılıç, kalkan, savaşçı giysileri); \"mage\" = asa, odak, cübbe ve büyücü giysileri.")]
        public string classId = string.Empty;

        /// <summary>
        /// Bu sınıfın oyuncusuna düşer mi? SHA-38: büyücüye kılıç/kalkan, savaşçıya asa/odak düşmez. SHA-112: giysiler de
        /// sınıfa göre (savaşçının zırh/çizme/eldivenleri büyücüye düşmez; büyücünün kendi cübbe takımları var).
        /// </summary>
        public bool FitsClass(string playerClass)
        {
            if (!string.IsNullOrEmpty(classId))
                return classId == playerClass;
            return playerClass != Core.PlayerClasses.Mage;
        }
        public string displayName = "Equipment";

        /// <summary>Oyunda görünen ad: tr.txt'den (equipment.&lt;id&gt;.name), yoksa displayName.</summary>
        public string Name => Core.Localization.Loc.GetOr($"equipment.{id}.name", displayName);

        public IEnumerable<(string key, string text)> LocalizableTexts()
        {
            yield return ($"equipment.{id}.name", displayName);
        }
        public EquipmentSlot slot = EquipmentSlot.Weapon;
        [Tooltip("Silah: yukarıyı gösteren görsel. Kalkan: kullanılmaz.")]
        public Sprite weaponSprite;
        [Tooltip("Silahın tutulduğu piksel (sol üstten).")]
        public Vector2 gripPixel;
        [Tooltip("Kalkan görünüşleri: ön, ön çapraz, yan, arka çapraz, arka.")]
        public Sprite[] shieldViews = new Sprite[0];
        [Tooltip("Zırh, ayakkabı, eldiven: yerde ve menüde görünen resmi.")]
        public Sprite armorIcon;
        [Tooltip("Silah: vuruşlarının hasar tipi (ör. Magma Kılıcı Ateş). Öteki parçalarda kullanılmaz.")]
        public Combat.DamageType damageType = Combat.DamageType.Physical;
        [Tooltip("Takılıyken oyuncuya kattığı değerler (ör. silah hasarı, blok).")]
        public List<StatModifier> modifiers = new List<StatModifier>();
        [Tooltip("Değerlerin dışındaki etkileri (tier eklemeleri bunlara toplanır).")]
        public List<EquipmentEffectValue> effects = new List<EquipmentEffectValue>();
        [Tooltip("Takılıyken kazandırdığı yetenek.")]
        public EquipmentAbility ability = EquipmentAbility.None;
        [Tooltip("Takılıyken sonraki bölümlerde sandık çıkma olasılığına ekleme (0.05 = +%5).")]
        public float chestChanceBonus;
        [Tooltip("Yeşil ve üstü tierde etrafında tier renginde aura olur mu (tahta eşyalarda kapalı).")]
        public bool tierGlow = true;
        [Tooltip("Beş tierin (beyaz, yeşil, mavi, mor, turuncu) bu eşyaya kattıkları; sırası EquipmentTier.")]
        public EquipmentTierData[] tiers = NewTiers();

        [Tooltip("Tieri var mı? Yoksa (ör. Lanetli Kılıç) hep beyaz takılır, tier eklemeleri kullanılmaz.")]
        public bool hasTiers = true;

        /// <summary>Takılacak tier: tiersiz parçada hep beyaz.</summary>
        public EquipmentTier TierFor(EquipmentTier tier) => hasTiers ? tier : EquipmentTier.White;

        public static EquipmentTierData[] NewTiers()
        {
            var list = new EquipmentTierData[EquipmentTiers.Count];
            for (var i = 0; i < list.Length; i++)
                list[i] = new EquipmentTierData();
            return list;
        }

        /// <summary>
        /// Bu tierdeki eşyanın oyuncuya kattıkları: temel değerler ve tierin eklemeleri (eklemeler eşya seviyesine göre
        /// ölçeklenir, ItemLevel).
        /// </summary>
        public List<StatModifier> ModifiersFor(EquipmentTier tier, int level = ItemLevel.Max)
        {
            var result = new List<StatModifier>(modifiers);
            var index = (int)tier;
            if (tiers != null && index >= 0 && index < tiers.Length && tiers[index] != null)
            {
                foreach (var modifier in tiers[index].modifiers)
                    result.Add(ItemLevel.Apply(modifier, level));
            }
            var blockChance = ShieldBlockChance(tier);
            if (blockChance > 0f)
                result.Add(StatModifier.Add(PlayerStat.AutoBlockChance, blockChance));
            // Telefonda takla değerleri başka değerlere döner (SHA-246).
            MobileDodgeSwap.Apply(result, effect => RawEffectValue(effect, tier));
            return result;
        }

        /// <summary>
        /// Kalkanın telefondaki otomatik blok şansına eklemesi (SHA-200), tier'a göre: beyazdan turuncuya +%5..+%18.
        /// Tahta (başlangıç) kalkan eklemez. PC'de blok elle olduğu için bu değer kullanılmaz.
        /// </summary>
        public static readonly float[] ShieldBlockChanceByTier = { 0.05f, 0.08f, 0.11f, 0.14f, 0.18f };

        public float ShieldBlockChance(EquipmentTier tier)
        {
            if (slot != EquipmentSlot.Shield || IsStarter)
                return 0f;
            var index = Mathf.Clamp((int)tier, 0, ShieldBlockChanceByTier.Length - 1);
            return ShieldBlockChanceByTier[index];
        }

        /// <summary>
        /// Bu tierde etkinin değeri: temel değer + tierin eklemesi (yoksa 0). Sabit hasar etkileri bölümle büyür
        /// (EffectDamageScale).
        /// </summary>
        public float EffectValue(EquipmentEffect effect, EquipmentTier tier)
        {
            // Telefonda yerini başka değere bırakan takla etkileri çalışmaz ve kartta görünmez (SHA-246).
            if (MobileDodgeSwap.Replaces(effect))
                return 0f;
            return EffectDamageScale.Apply(effect, RawEffectValue(effect, tier));
        }

        /// <summary>Etkinin ölçeksiz, telefon dönüşümsüz toplamı (temel + tier).</summary>
        private float RawEffectValue(EquipmentEffect effect, EquipmentTier tier)
        {
            var total = Sum(effects, effect);
            var index = (int)tier;
            if (tiers != null && index >= 0 && index < tiers.Length && tiers[index] != null)
                total += Sum(tiers[index].effects, effect);
            return total;
        }

        private static float Sum(List<EquipmentEffectValue> list, EquipmentEffect effect)
        {
            var total = 0f;
            if (list == null)
                return total;
            foreach (var entry in list)
            {
                if (entry.effect == effect)
                    total += entry.value;
            }
            return total;
        }

        /// <summary>Takımın adı: id'nin kılıç/kalkan eki atılmış hali (iron_sword ve iron_shield: "iron").</summary>
        public string SetKey
        {
            get
            {
                // Her karede çağrılıyor (durum şeridi, takım etkileri): id değişmedikçe önceki sonuç (çöp üretmesin).
                if (setKeyFor == id && setKey != null)
                    return setKey;
                setKeyFor = id;
                setKey = ComputeSetKey(id);
                return setKey;
            }
        }

        [System.NonSerialized] private string setKey;
        [System.NonSerialized] private string setKeyFor;
        private static readonly string[] SetSuffixes = { "_sword", "_shield", "_staff", "_focus" };

        private static string ComputeSetKey(string id)
        {
            if (string.IsNullOrEmpty(id))
                return string.Empty;
            foreach (var suffix in SetSuffixes)
            {
                if (id.EndsWith(suffix, System.StringComparison.Ordinal))
                    return id.Substring(0, id.Length - suffix.Length);
            }
            return id;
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
            _ => armorIcon != null,
        };
    }
}
