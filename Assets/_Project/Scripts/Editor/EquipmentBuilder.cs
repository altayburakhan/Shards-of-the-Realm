using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Silah ve kalkan tanımlarını (Data/Equipment) oluşturur. Var olan tanımın görseli ve yeteneği güncellenir,
    /// değerlerine (Inspector'da yapılan dengelemeye) dokunulmaz.
    /// Görseller: Art/Characters/Weapons/{id}.png (yukarıyı gösteren kılıç),
    /// Art/Characters/Shields/{id}_{ön|ön çapraz|yan|arka çapraz|arka}.png.
    /// </summary>
    public static class EquipmentBuilder
    {
        public const string Folder = "Assets/_Project/Data/Equipment";
        public const string WeaponArtFolder = "Assets/_Project/Art/Characters/Weapons/";
        public const string ShieldArtFolder = "Assets/_Project/Art/Characters/Shields/";
        public static readonly string[] ShieldViewNames = { "south", "south-west", "west", "north-west", "north" };

        public const string StartingWeaponId = "wooden_sword";
        public const string StartingShieldId = "wooden_shield";

        public static string AssetPath(string id) => $"{Folder}/{id}.asset";

        /// <summary>Tahta kılıç ve tahta kalkan: başlangıç ekipmanı, ek değer vermez.</summary>
        public static (EquipmentDefinition weapon, EquipmentDefinition shield) StartingSet() =>
            (Weapon(StartingWeaponId, "Tahta Kılıç", new Vector2(4f, 25f)),
             Shield(StartingShieldId, "Tahta Kalkan"));

        /// <summary>
        /// Düşmanlardan düşebilecek takımlar (ilk taslak değerler; Inspector'dan dengelenir):
        /// demir +4 hasar / +%5 blok, altın +8 / +%10, meteorit +14 / +%15. Demir Kalkan kalkan vuruşu yapabilir.
        /// </summary>
        public static EquipmentDefinition[] LootSets() => new[]
        {
            Weapon("iron_sword", "Demir Kılıç", new Vector2(5f, 26f), StatModifier.Add(PlayerStat.AttackDamage, 4f)),
            WithAbility(Shield("iron_shield", "Demir Kalkan", StatModifier.Add(PlayerStat.BlockReduction, 0.05f)),
                EquipmentAbility.ShieldBash),
            Weapon("gold_sword", "Altın Kılıç", new Vector2(6f, 26f), StatModifier.Add(PlayerStat.AttackDamage, 8f)),
            Shield("gold_shield", "Altın Kalkan", StatModifier.Add(PlayerStat.BlockReduction, 0.10f)),
            Weapon("meteorite_sword", "Meteorit Kılıç", new Vector2(7f, 25f), StatModifier.Add(PlayerStat.AttackDamage, 14f)),
            Shield("meteorite_shield", "Meteorit Kalkan", StatModifier.Add(PlayerStat.BlockReduction, 0.15f)),
        };

        public static EquipmentDefinition Weapon(string id, string displayName, Vector2 gripPixel, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, EquipmentSlot.Weapon, defaults);
            item.weaponSprite = SandboxSceneBuilder.LoadSprite($"{WeaponArtFolder}{id}.png");
            item.gripPixel = gripPixel;
            return Save(item);
        }

        public static EquipmentDefinition Shield(string id, string displayName, params StatModifier[] defaults)
        {
            var item = GetOrCreate(id, displayName, EquipmentSlot.Shield, defaults);
            item.shieldViews = new Sprite[ShieldViewNames.Length];
            for (var i = 0; i < ShieldViewNames.Length; i++)
                item.shieldViews[i] = SandboxSceneBuilder.LoadSprite($"{ShieldArtFolder}{id}_{ShieldViewNames[i]}.png");
            return Save(item);
        }

        /// <summary>Parçanın yeteneği (Demir Kalkan: kalkan vuruşu).</summary>
        public static EquipmentDefinition WithAbility(EquipmentDefinition item, EquipmentAbility ability)
        {
            item.ability = ability;
            return Save(item);
        }

        private static EquipmentDefinition GetOrCreate(string id, string displayName, EquipmentSlot slot, StatModifier[] defaults)
        {
            SandboxSceneBuilder.EnsureFolder(Folder);
            var item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetPath(id));
            if (item != null)
                return item;
            item = ScriptableObject.CreateInstance<EquipmentDefinition>();
            item.id = id;
            item.displayName = displayName;
            item.slot = slot;
            item.modifiers = new List<StatModifier>(defaults);
            AssetDatabase.CreateAsset(item, AssetPath(id));
            return item;
        }

        private static EquipmentDefinition Save(EquipmentDefinition item)
        {
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(item);
            return item;
        }
    }
}
