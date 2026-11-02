using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Sinerjinin harita ayarı dışında yapacağı iş. Yerleşim (Faz 6) bunları okur.
    /// </summary>
    public enum SynergyFeature
    {
        None,
        /// <summary>Sandıkların yanına koruyucu düşmanlar konur.</summary>
        GuardedChests,
        /// <summary>Bazı düşmanlar güçlendirilmiş (elit) olur.</summary>
        EliteEnemies,
        /// <summary>Haritada bir görünmez sandık olur; soluk bir parıltı yerini belli eder, kılıçla açılır (Saklı Zenginlik).</summary>
        HiddenChest,
        /// <summary>Haritadaki bütün düşmanlar oyuncunun yerini baştan bilir ve onu her yerde kovalar (Tehlikeli Labirent).</summary>
        HuntingEnemies,
        /// <summary>Haritada birbirine bağlı ışınlanma kapısı çiftleri; biri sandıklı uzak bir çıkmaza açılır (Kayıp Harabeler).</summary>
        RuinPortals,
    }

    /// <summary>
    /// Belirli parşömenler birlikte birleştirilince devreye giren ek etki (ör. Hazine + Savaş = Korunan Hazine).
    /// Gerekli parşömenler seçimde varsa (fazlası olabilir) etkin olur.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Scroll Synergy", fileName = "Synergy")]
    public class ScrollSynergy : ScriptableObject
    {
        public string id = "synergy";
        public string displayName = "Synergy";
        [TextArea] public string description;

        [Tooltip("Gereken parşömen id'leri; aynı id iki kez yazılırsa iki tane gerekir.")]
        public List<string> requiredScrollIds = new List<string>();

        public List<GenerationModifier> modifiers = new List<GenerationModifier>();
        public SynergyFeature feature = SynergyFeature.None;

        // Oyunda görünen yazılar tr.txt'den (synergy.<id>.name, .description); alanlar yedektir.
        public string Name => Core.Localization.Loc.GetOr($"synergy.{id}.name", displayName);
        public string Description => RuleValues.Text($"synergy.{id}.description", description ?? string.Empty);

        public IEnumerable<(string key, string text)> LocalizableTexts()
        {
            yield return ($"synergy.{id}.name", displayName);
            yield return ($"synergy.{id}.description", description);
        }

        public static ScrollSynergy Create(string id, string displayName, string[] required,
            SynergyFeature feature = SynergyFeature.None, params GenerationModifier[] modifiers)
        {
            var synergy = CreateInstance<ScrollSynergy>();
            synergy.id = id;
            synergy.name = id;
            synergy.displayName = displayName;
            synergy.requiredScrollIds.AddRange(required);
            synergy.feature = feature;
            synergy.modifiers.AddRange(modifiers);
            return synergy;
        }

        /// <summary>Seçim gerekli parşömenlerin hepsini (tekrarlar dahil) içeriyor mu?</summary>
        public bool Matches(IReadOnlyList<ScrollDefinition> selection)
        {
            if (selection == null || requiredScrollIds.Count == 0)
                return false;

            var available = new Dictionary<string, int>();
            foreach (var scroll in selection)
            {
                if (scroll == null)
                    continue;
                available.TryGetValue(scroll.id, out var n);
                available[scroll.id] = n + 1;
            }

            var needed = new Dictionary<string, int>();
            foreach (var id in requiredScrollIds)
            {
                needed.TryGetValue(id, out var n);
                needed[id] = n + 1;
            }

            foreach (var pair in needed)
            {
                if (!available.TryGetValue(pair.Key, out var have) || have < pair.Value)
                    return false;
            }
            return true;
        }
    }
}
