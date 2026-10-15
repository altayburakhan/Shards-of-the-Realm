using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    public enum UpgradeCategory
    {
        General,
        Weapon,
        Class,
    }

    /// <summary>Sayı değiştirmek yerine oynanışı değiştiren özel etki.</summary>
    public enum UpgradeEffect
    {
        None,
        /// <summary>Başarılı bloktan sonraki ilk kılıç vuruşu 2× hasar.</summary>
        CounterAttack,
        /// <summary>Düşman öldürünce kısa süre gelen hasar azalır.</summary>
        KillShield,
    }

    /// <summary>
    /// Bir yükseltme: değer değişiklikleri ve/veya anında iyileşme. Sandıktan çıkan 3 seçenekten biri.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Upgrade Definition", fileName = "Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        public string id = "upgrade";
        public string displayName = "Yükseltme";
        [TextArea] public string description;
        public Sprite icon;
        public UpgradeCategory category = UpgradeCategory.General;

        [Tooltip("Sadece bu sınıfa çıkar (boş = herkese). Örn. \"warrior\".")]
        public string classId = "";

        public List<StatModifier> modifiers = new List<StatModifier>();

        [Tooltip("Alındığı anda azami canın bu oranı kadar iyileştirir (0-1).")]
        [Range(0f, 1f)] public float healPercent;

        [Tooltip("Oynanışı değiştiren özel etki (yoksa None).")]
        public UpgradeEffect effect = UpgradeEffect.None;

        [Tooltip("Bir run'da en fazla kaç kez alınabilir.")]
        public int maxStacks = 3;

        public static UpgradeDefinition Create(string id, string displayName, params StatModifier[] modifiers)
        {
            var upgrade = CreateInstance<UpgradeDefinition>();
            upgrade.id = id;
            upgrade.name = id;
            upgrade.displayName = displayName;
            upgrade.modifiers.AddRange(modifiers);
            return upgrade;
        }

        /// <summary>Bu sınıfın oyuncusuna çıkabilir mi?</summary>
        public bool IsAvailableFor(string playerClassId) =>
            string.IsNullOrEmpty(classId) || classId == playerClassId;

        public void Validate()
        {
            maxStacks = Mathf.Max(1, maxStacks);
            healPercent = Mathf.Clamp01(healPercent);
        }

        private void OnValidate() => Validate();
    }
}
