using System;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Oyuncunun taktığı silah ve kalkan. Equip ile takılan parçanın görseli ele oturur (EquipmentRig) ve
    /// değerleri oyuncuya işlenir; aynı yuvadaki eski parçanın etkisi kalkar. Oyun başında başlangıç ekipmanı takılır.
    /// Her parça bir tierle takılır (EquipmentTier; başlangıç ekipmanı beyaz); tierin eklemeleri de işlenir.
    /// </summary>
    [RequireComponent(typeof(EquipmentRig))]
    public class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private EquipmentDefinition startingWeapon;
        [SerializeField] private EquipmentDefinition startingShield;
        [Tooltip("Tier aurasının malzemesi (silüet).")]
        [SerializeField] private Material tierGlowMaterial;

        private EquipmentRig rig;
        private PlayerUpgrades upgrades;

        public EquipmentDefinition Weapon { get; private set; }
        public EquipmentDefinition Shield { get; private set; }
        public EquipmentTier WeaponTier { get; private set; }

        /// <summary>Kılıç vuruşlarının hasar tipi (kılıç yoksa fiziksel).</summary>
        public Combat.DamageType WeaponType => Weapon != null ? Weapon.damageType : Combat.DamageType.Physical;
        public EquipmentTier ShieldTier { get; private set; }
        /// <summary>Giyilen zırh (yoksa null). Karakterde görünmez, yalnız değerleri işler.</summary>
        public EquipmentDefinition Armor { get; private set; }
        public EquipmentTier ArmorTier { get; private set; }
        /// <summary>Ayakkabı ve eldiven: karakterde görünmez, yalnız değerleri işler (yoksa null).</summary>
        public EquipmentDefinition Boots { get; private set; }
        public EquipmentTier BootsTier { get; private set; }
        public EquipmentDefinition Gloves { get; private set; }
        public EquipmentTier GlovesTier { get; private set; }
        /// <summary>Takılı parçaların eşya seviyesi (ItemLevel; bulundukları bölüm).</summary>
        public int WeaponLevel { get; private set; } = ItemLevel.Max;
        public int ShieldLevel { get; private set; } = ItemLevel.Max;
        public int ArmorLevel { get; private set; } = ItemLevel.Max;
        public int BootsLevel { get; private set; } = ItemLevel.Max;
        public int GlovesLevel { get; private set; } = ItemLevel.Max;

        public int LevelOf(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Weapon => WeaponLevel,
            EquipmentSlot.Shield => ShieldLevel,
            EquipmentSlot.Boots => BootsLevel,
            EquipmentSlot.Gloves => GlovesLevel,
            _ => ArmorLevel,
        };

        public EquipmentTier TierOf(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Weapon => WeaponTier,
            EquipmentSlot.Shield => ShieldTier,
            EquipmentSlot.Boots => BootsTier,
            EquipmentSlot.Gloves => GlovesTier,
            _ => ArmorTier,
        };

        public EquipmentDefinition ItemIn(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Weapon => Weapon,
            EquipmentSlot.Shield => Shield,
            EquipmentSlot.Boots => Boots,
            EquipmentSlot.Gloves => Gloves,
            _ => Armor,
        };

        public event Action<EquipmentDefinition> Equipped;
        public event Action<EquipmentSlot> Unequipped;

        /// <summary>Takılı silah ya da kalkan bu yeteneği kazandırıyor mu?</summary>
        public bool HasAbility(EquipmentAbility ability) =>
            ability != EquipmentAbility.None &&
            ((Weapon != null && Weapon.ability == ability) || (Shield != null && Shield.ability == ability));

        /// <summary>Takılı parçaların sandık olasılığı eklemelerinin toplamı (üretimde sandık şansına eklenir).</summary>
        public float ChestChanceBonus =>
            (Weapon != null ? Weapon.chestChanceBonus : 0f) + (Shield != null ? Shield.chestChanceBonus : 0f) +
            Effect(EquipmentEffect.ChestChance);

        /// <summary>Kılıç ve kalkan aynı takımdan mı (ör. Demir Kılıç ve Demir Kalkan)?</summary>
        public bool HasFullSet => Weapon != null && Shield != null && Weapon.SetKey == Shield.SetKey;

        /// <summary>Takılı kılıç ve kalkanın bu etkideki değerlerinin toplamı (tierleriyle).</summary>
        public float Effect(EquipmentEffect effect) =>
            (Weapon != null ? Weapon.EffectValue(effect, WeaponTier) : 0f) +
            (Shield != null ? Shield.EffectValue(effect, ShieldTier) : 0f);

        /// <summary>Takılı giysilerin (zırh, ayakkabı, eldiven) bu etkideki değerlerinin toplamı (takım bonusu hariç).</summary>
        public float WearEffect(EquipmentEffect effect) =>
            (Armor != null ? Armor.EffectValue(effect, ArmorTier) : 0f) +
            (Boots != null ? Boots.EffectValue(effect, BootsTier) : 0f) +
            (Gloves != null ? Gloves.EffectValue(effect, GlovesTier) : 0f);

        /// <summary>Giysi takımı bonusu: takımı tam olan giysilerin (WearSets) bu etkideki değerlerinin toplamı.</summary>
        public float WearSetEffect(EquipmentEffect effect)
        {
            var total = 0f;
            var armor = Armor != null ? Armor.id : null;
            var boots = Boots != null ? Boots.id : null;
            var gloves = Gloves != null ? Gloves.id : null;
            if (Armor != null && WearSets.IsActive(armor, armor, boots, gloves))
                total += Armor.EffectValue(effect, ArmorTier);
            if (Boots != null && WearSets.IsActive(boots, armor, boots, gloves))
                total += Boots.EffectValue(effect, BootsTier);
            if (Gloves != null && WearSets.IsActive(gloves, armor, boots, gloves))
                total += Gloves.EffectValue(effect, GlovesTier);
            return total;
        }

        /// <summary>Takım bonusu: kılıç ve kalkan aynı takımdansa iki parçadaki değerin büyüğü, değilse 0.</summary>
        public float SetEffect(EquipmentEffect effect) =>
            HasFullSet ? Mathf.Max(Weapon.EffectValue(effect, WeaponTier), Shield.EffectValue(effect, ShieldTier)) : 0f;

        /// <summary>Kalkan elden bırakıldı (ör. yere duvar olarak dikildi); kalkan takılınca biter. Bu sürede blok yok.</summary>
        public bool ShieldRemoved { get; private set; }

        public void SetTierGlowMaterial(Material material) => tierGlowMaterial = material;

        /// <summary>Run başında takılacak kalkan (büyücü de taşır ama görünmez; Odak gelene kadar, SHA-38).</summary>
        public EquipmentDefinition StartingShield => startingShield;

        public void Configure(EquipmentDefinition weapon, EquipmentDefinition shield)
        {
            startingWeapon = weapon;
            startingShield = shield;
        }

        private void Awake()
        {
            // Eşya etkilerini uygulayan bileşen (eski prefab'larda yoksa eklenir).
            if (!TryGetComponent(out EquipmentEffects _))
                gameObject.AddComponent<EquipmentEffects>();
            // Giysilerin (zırh, eldiven, ayakkabı) etkileri.
            if (!TryGetComponent(out WearEffects _))
                gameObject.AddComponent<WearEffects>();
            rig = GetComponent<EquipmentRig>();
            upgrades = GetComponent<PlayerUpgrades>();
        }

        // Start: PlayerUpgrades.Awake değerleri kurduktan sonra.
        private void Start()
        {
            if (startingWeapon != null)
                Equip(startingWeapon);
            if (startingShield != null)
                Equip(startingShield);
        }

        /// <summary>Parçayı verilen tier ve seviyeyle kendi yuvasına takar; görsel ve değerler güncellenir.</summary>
        public void Equip(EquipmentDefinition item, EquipmentTier tier = EquipmentTier.White, int level = ItemLevel.Max)
        {
            if (item == null || !item.IsValid)
                return;
            tier = item.TierFor(tier);
            if (rig == null)
                rig = GetComponent<EquipmentRig>();
            if (upgrades == null)
                upgrades = GetComponent<PlayerUpgrades>();

            if (item.slot == EquipmentSlot.Weapon)
            {
                Weapon = item;
                WeaponTier = tier;
                WeaponLevel = level;
                rig.SetWeapon(item.weaponSprite, EquipmentDefinition.GripOffset(item.weaponSprite, item.gripPixel));
            }
            else if (item.slot == EquipmentSlot.Shield)
            {
                Shield = item;
                ShieldTier = tier;
                ShieldLevel = level;
                ShieldRemoved = false;
                rig.SetShield(item.shieldViews);
            }
            else if (item.slot == EquipmentSlot.Boots)
            {
                Boots = item;
                BootsTier = tier;
                BootsLevel = level;
            }
            else if (item.slot == EquipmentSlot.Gloves)
            {
                Gloves = item;
                GlovesTier = tier;
                GlovesLevel = level;
            }
            else
            {
                Armor = item;
                ArmorTier = tier;
                ArmorLevel = level;
            }

            // Tier aurası: yeşilden itibaren elde tutulan eşyanın çevresinde tier renginde.
            if (item.slot == EquipmentSlot.Weapon || item.slot == EquipmentSlot.Shield)
            {
                var glow = TierGlow.On(item.slot == EquipmentSlot.Weapon ? rig.Weapon : rig.Shield, tierGlowMaterial);
                if (glow != null)
                    glow.Show(item, tier);
            }

            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetEquipmentModifiers(item.slot.ToString(), item.ModifiersFor(tier, level));
            Equipped?.Invoke(item);
        }

        /// <summary>Zırhı çıkarır: değerleri kalkar.</summary>
        public void UnequipArmor()
        {
            if (Armor == null)
                return;
            Armor = null;
            if (upgrades == null)
                upgrades = GetComponent<PlayerUpgrades>();
            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetEquipmentModifiers(EquipmentSlot.Armor.ToString(), System.Array.Empty<StatModifier>());
            Unequipped?.Invoke(EquipmentSlot.Armor);
        }

        /// <summary>Ayakkabıyı ya da eldiveni çıkarır: değerleri kalkar.</summary>
        public void UnequipWear(EquipmentSlot slot)
        {
            if (ItemIn(slot) == null)
                return;
            if (slot == EquipmentSlot.Boots)
                Boots = null;
            else if (slot == EquipmentSlot.Gloves)
                Gloves = null;
            else
                return;
            if (upgrades == null)
                upgrades = GetComponent<PlayerUpgrades>();
            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetEquipmentModifiers(slot.ToString(), System.Array.Empty<StatModifier>());
            Unequipped?.Invoke(slot);
        }

        /// <summary>Kalkanı elden bırakır (ör. yere duvar olarak dikilince): görsel ve değerleri kalkar, blok yapılamaz.</summary>
        public void UnequipShield()
        {
            if (Shield == null)
                return;
            if (rig == null)
                rig = GetComponent<EquipmentRig>();
            if (upgrades == null)
                upgrades = GetComponent<PlayerUpgrades>();
            Shield = null;
            ShieldRemoved = true;
            rig.SetShield(null);
            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetEquipmentModifiers(EquipmentSlot.Shield.ToString(), System.Array.Empty<StatModifier>());
            if (TryGetComponent(out Player.PlayerCombat combat))
                combat.SetBlocking(false);
            Unequipped?.Invoke(EquipmentSlot.Shield);
        }
    }
}
