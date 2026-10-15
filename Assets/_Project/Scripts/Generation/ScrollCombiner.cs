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

        /// <summary>Temel ayarları değiştirmeden, parşömenler uygulanmış yeni ayarlar döner.</summary>
        public static GenerationSettings Combine(GenerationSettings baseSettings, IReadOnlyList<ScrollDefinition> scrolls)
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
                if (scroll == null)
                    continue;

                foreach (var modifier in scroll.modifiers)
                {
                    var index = (int)modifier.parameter;
                    if (modifier.operation == ModifierOperation.Add)
                        additions[index] += modifier.value;
                    else
                        multipliers[index] *= modifier.value;
                }
            }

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
