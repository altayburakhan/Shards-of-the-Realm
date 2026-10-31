using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Seçilen parşömenleri birleştirir: üretim ayarlarını hesaplar ve tarif kimliğini (RecipeId) üretir.
    /// Kural: sonuç = (temel + tüm eklemeler) × tüm çarpanlar. Bu yüzden parşömenlerin sırası önemsizdir.
    /// </summary>
    public static class ScrollCombiner
    {
        public const int MaxScrolls = 3;

        /// <summary>Temel ayarları değiştirmeden, parşömenler uygulanmış yeni ayarlar döner (sinerjisiz).</summary>
        public static GenerationSettings Combine(GenerationSettings baseSettings, IReadOnlyList<ScrollDefinition> scrolls) =>
            Combine(baseSettings, scrolls, null);

        /// <summary>
        /// Parşömenleri ve seçimle eşleşen sinerjileri uygular. Sinerji etkileri de aynı
        /// (temel + eklemeler) × çarpanlar formülüne katılır; sıra yine önemsizdir.
        /// </summary>
        public static GenerationSettings Combine(GenerationSettings baseSettings, IReadOnlyList<ScrollDefinition> scrolls,
            IReadOnlyList<ScrollSynergy> synergyCatalog)
        {
            var result = baseSettings?.Clone() ?? new GenerationSettings();
            if (scrolls == null || scrolls.Count == 0)
            {
                result.Validate();
                return result;
            }

            var parameterCount = Enum.GetValues(typeof(GenerationParameter)).Length;
            var additions = new float[parameterCount];
            var multipliers = new float[parameterCount];
            for (var i = 0; i < parameterCount; i++)
                multipliers[i] = 1f;

            foreach (var scroll in scrolls)
            {
                if (scroll != null)
                    Accumulate(scroll.modifiers, additions, multipliers);
            }

            foreach (var synergy in ActiveSynergies(scrolls, synergyCatalog))
                Accumulate(synergy.modifiers, additions, multipliers);

            for (var i = 0; i < parameterCount; i++)
            {
                if (additions[i] == 0f && multipliers[i] == 1f)
                    continue;

                var parameter = (GenerationParameter)i;
                var value = (GenerationParameters.Get(result, parameter) + additions[i]) * multipliers[i];
                GenerationParameters.Set(result, parameter, value);
            }

            result.Validate();
            return result;
        }

        /// <summary>
        /// Bu seçimle etkin sinerji: sinerjiler birleşmez, en fazla bir tane. Birden çoğu eşleşirse en çok parşömen
        /// isteyen kazanır (Savaş + Gizem + Keşif → Tehlikeli Labirent, Lanetli Arena olmaz); eşitlikte katalogda önce gelen.
        /// </summary>
        public static List<ScrollSynergy> ActiveSynergies(IReadOnlyList<ScrollDefinition> scrolls, IReadOnlyList<ScrollSynergy> synergyCatalog)
        {
            var active = new List<ScrollSynergy>();
            if (scrolls == null || synergyCatalog == null)
                return active;

            ScrollSynergy best = null;
            foreach (var synergy in synergyCatalog)
            {
                if (synergy != null && synergy.Matches(scrolls) &&
                    (best == null || synergy.requiredScrollIds.Count > best.requiredScrollIds.Count))
                    best = synergy;
            }
            if (best != null)
                active.Add(best);
            return active;
        }

        private static void Accumulate(List<GenerationModifier> modifiers, float[] additions, float[] multipliers)
        {
            foreach (var modifier in modifiers)
            {
                var index = (int)modifier.parameter;
                if (modifier.operation == ModifierOperation.Add)
                    additions[index] += modifier.value;
                else
                    multipliers[index] *= modifier.value;
            }
        }

        /// <summary>
        /// Parşömen kombinasyonunun kimliği. Sıradan bağımsızdır (kimlikler sıralanır),
        /// aynı parşömenin tekrarını sayar. Parşömen yoksa 0 (tarifsiz bölüm).
        /// </summary>
        public static ulong RecipeId(IReadOnlyList<ScrollDefinition> scrolls)
        {
            if (scrolls == null || scrolls.Count == 0)
                return 0UL;

            var ids = new List<string>(scrolls.Count);
            foreach (var scroll in scrolls)
            {
                if (scroll == null || string.IsNullOrEmpty(scroll.id))
                    throw new ArgumentException("Parşömenin id'si boş olamaz", nameof(scrolls));
                ids.Add(scroll.id);
            }
            ids.Sort(StringComparer.Ordinal);

            var hash = SeedHash.FromString("recipe");
            foreach (var id in ids)
                hash = SeedHash.Combine(hash, SeedHash.FromString(id));
            return hash;
        }
    }
}
