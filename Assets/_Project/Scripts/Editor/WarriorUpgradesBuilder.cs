using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Savaşçıya özel tier'lı yükseltmeler (Dengeleme_Degerleri.txt, 1.2 A). Değerler burada tutulur; sahne kurulurken
    /// Data/Upgrades altındaki asset'ler bunlarla güncellenir. Alt sınıflar: Fighter (vuruş gücü), Sentinel (can ve kalkan).
    /// Her tier öncekinin yerini alır: bir tier'ın değerleri o tier'daki tam durumu anlatır.
    /// </summary>
    public static class WarriorUpgradesBuilder
    {
        public const string Fighter = "Fighter";
        public const string Sentinel = "Sentinel";

        private static UpgradeTier Tier(string description, params StatModifier[] modifiers) =>
            new UpgradeTier { description = description, modifiers = new List<StatModifier>(modifiers) };

        private static StatModifier Mul(PlayerStat stat, float value) => StatModifier.Multiply(stat, value);
        private static StatModifier Add(PlayerStat stat, float value) => StatModifier.Add(stat, value);

        /// <summary>Asset'leri oluşturur/günceller; eski kill_shield (artık Yüzyüze) silinir.</summary>
        public static void Apply()
        {
            Upgrade("heavy_blow", "Ağır Darbe", Fighter, UpgradeEffect.None,
                Tier("Kılıç hasarı +%30\nSaldırı hızı -%10\nİtme +2 birim",
                    Mul(PlayerStat.AttackDamage, 1.3f), Mul(PlayerStat.AttackSpeed, 0.9f), Add(PlayerStat.Knockback, 2f)),
                Tier("Kılıç hasarı +%60\nSaldırı hızı -%20\nİtme +3 birim",
                    Mul(PlayerStat.AttackDamage, 1.6f), Mul(PlayerStat.AttackSpeed, 0.8f), Add(PlayerStat.Knockback, 3f)),
                Tier("Kılıç hasarı +%100\nİtme +5 birim",
                    Mul(PlayerStat.AttackDamage, 2f), Add(PlayerStat.Knockback, 5f)));

            Upgrade("wide_range", "Geniş Yelpaze", Fighter, UpgradeEffect.None,
                Tier("Savurma açısı +10°\nSaldırı menzili +1 birim",
                    Add(PlayerStat.AttackArc, 10f), Add(PlayerStat.AttackRange, 1f)),
                Tier("Savurma açısı +30°\nSaldırı menzili +2 birim",
                    Add(PlayerStat.AttackArc, 30f), Add(PlayerStat.AttackRange, 2f)),
                Tier("Savurma açısı +80°\nSaldırı menzili +4 birim",
                    Add(PlayerStat.AttackArc, 80f), Add(PlayerStat.AttackRange, 4f)));

            Upgrade("sturdy_shield", "Sağlam Kalkan", Sentinel, UpgradeEffect.None,
                Tier("Blok önden gelen hasarın %90'ını keser",
                    Add(PlayerStat.BlockReduction, 0.15f)),
                Tier("Blok önden gelen hasarın tamamını keser\nBlok yaparken yavaşlamazsın",
                    Add(PlayerStat.BlockReduction, 0.25f), Add(PlayerStat.BlockMoveMultiplier, 0.5f)),
                Tier("Blok önden gelen hasarın tamamını keser\nBlok yaparken yavaşlamazsın",
                    Add(PlayerStat.BlockReduction, 0.25f), Add(PlayerStat.BlockMoveMultiplier, 0.5f)));

            Upgrade("face_to_face", "Yüzyüze", Sentinel, UpgradeEffect.KillShield,
                Tier("Düşman öldürünce 1 sn boyunca aldığın hasar %30 azalır",
                    Add(PlayerStat.KillShieldSeconds, 1f), Add(PlayerStat.KillShieldReduction, 0.3f)),
                Tier("Düşman öldürünce 2 sn boyunca aldığın hasar %50 azalır",
                    Add(PlayerStat.KillShieldSeconds, 2f), Add(PlayerStat.KillShieldReduction, 0.5f)),
                Tier("Düşman öldürünce 2 sn boyunca aldığın hasar %90 azalır",
                    Add(PlayerStat.KillShieldSeconds, 2f), Add(PlayerStat.KillShieldReduction, 0.9f)));

            // Karşı Saldırı'nın tier'ları yeni mekanik ister (Aşama 3); şimdilik yalnızca alt sınıfı işlenir.
            var counter = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf("counter_attack"));
            if (counter != null)
            {
                counter.subclass = Sentinel;
                EditorUtility.SetDirty(counter);
            }

            if (AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf("kill_shield")) != null)
                AssetDatabase.DeleteAsset(PathOf("kill_shield"));
            AssetDatabase.SaveAssets();
        }

        public static string PathOf(string id) => $"{DungeonSceneBuilder.UpgradeFolder}/{id}.asset";

        private static void Upgrade(string id, string displayName, string subclass, UpgradeEffect effect, params UpgradeTier[] tiers)
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(id));
            if (upgrade == null)
            {
                upgrade = UpgradeDefinition.Create(id, displayName);
                AssetDatabase.CreateAsset(upgrade, PathOf(id));
            }
            upgrade.displayName = displayName;
            upgrade.category = UpgradeCategory.Class;
            upgrade.classId = "warrior";
            upgrade.subclass = subclass;
            upgrade.effect = effect;
            upgrade.modifiers.Clear();
            upgrade.tiers = new List<UpgradeTier>(tiers);
            upgrade.description = tiers[0].description;
            upgrade.Validate();
            EditorUtility.SetDirty(upgrade);
        }
    }
}
