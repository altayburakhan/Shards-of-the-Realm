using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Genel yükseltmelerin büyücü karşılıkları (SHA-35): kılıca bağlı genel yükseltmeler (Güç, Seri Kılıç) yalnızca
    /// savaşçıya çıkar; büyücüye aynı değerlerle Büyü Gücü (büyü hasarı) ve Hızlı Söz (atış hızı) çıkar. Diğer genel
    /// yükseltmeler (Çeviklik, Dayanıklılık, Keskin Göz, İyileşme, Fiziksel Direnç) iki sınıfta da aynıdır.
    /// Büyücü karşılığı ilk kurulurken savaşçınınkinin o anki değerleri kopyalanır; sonra Unity'deki ayarlar korunur.
    /// </summary>
    public static class MageUpgradesBuilder
    {
        /// <summary>(savaşçı yükseltmesi, büyücü karşılığı, yedek ad ve açıklama; oyunda tr.txt'deki kullanılır).</summary>
        public static readonly (string warrior, string mage, string name, string description)[] Counterparts =
        {
            ("strength", "spell_power", "Büyü Gücü", "Büyü hasarı +%{0}"),
            ("quick_blade", "quick_word", "Hızlı Söz", "Atış hızı +%{0}"),
        };

        private static string PathOf(string id) => $"{DungeonSceneBuilder.UpgradeFolder}/{id}.asset";

        public static void Apply()
        {
            foreach (var (warriorId, mageId, name, description) in Counterparts)
            {
                var warrior = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(warriorId));
                if (warrior == null)
                    continue;
                if (warrior.classId != PlayerUpgrades.WarriorClassId)
                {
                    warrior.classId = PlayerUpgrades.WarriorClassId;
                    EditorUtility.SetDirty(warrior);
                }

                var mage = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(PathOf(mageId));
                if (mage == null)
                {
                    mage = UpgradeDefinition.Create(mageId, name);
                    mage.modifiers = new List<StatModifier>(warrior.modifiers);
                    mage.maxStacks = warrior.maxStacks;
                    mage.description = description;
                    AssetDatabase.CreateAsset(mage, PathOf(mageId));
                }
                mage.category = UpgradeCategory.General;
                mage.classId = PlayerUpgrades.MageClassId;
                mage.subclass = string.Empty;
                if (mage.icon == null)
                    mage.icon = AssetDatabase.LoadAssetAtPath<Sprite>(DungeonSceneBuilder.UpgradeIconPath(mageId));
                mage.Validate();
                EditorUtility.SetDirty(mage);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
