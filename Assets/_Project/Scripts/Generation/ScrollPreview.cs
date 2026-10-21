using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Parşömen seçiminin harita ayarlarını nasıl değiştireceğini okunur metne çevirir ("Oda: 4 → 7").
    /// </summary>
    public static class ScrollPreview
    {
        public readonly struct Change
        {
            public readonly GenerationParameter Parameter;
            public readonly float Before;
            public readonly float After;

            public Change(GenerationParameter parameter, float before, float after)
            {
                Parameter = parameter;
                Before = before;
                After = after;
            }

            public override string ToString() => $"{Label(Parameter)}: {Format(Parameter, Before)} → {Format(Parameter, After)}";
        }

        /// <summary>Seçim uygulanınca değişen ayarlar (değişmeyenler listelenmez).</summary>
        public static List<Change> Changes(GenerationSettings baseSettings, IReadOnlyList<ScrollDefinition> selection,
            IReadOnlyList<ScrollSynergy> synergyCatalog = null)
        {
            var before = baseSettings?.Clone() ?? new GenerationSettings();
            before.Validate();
            var after = ScrollCombiner.Combine(before, selection, synergyCatalog);

            var changes = new List<Change>();
            foreach (GenerationParameter parameter in Enum.GetValues(typeof(GenerationParameter)))
            {
                var a = GenerationParameters.Get(before, parameter);
                var b = GenerationParameters.Get(after, parameter);
                if (!Mathf.Approximately(a, b))
                    changes.Add(new Change(parameter, a, b));
            }
            return changes;
        }

        /// <summary>
        /// Önce etkin sinerjiler ("Sinerji: Korunan Hazine - ..."), sonra her ayar değişikliği bir satır.
        /// Hiçbiri yoksa boş metin.
        /// </summary>
        public static string Describe(GenerationSettings baseSettings, IReadOnlyList<ScrollDefinition> selection,
            IReadOnlyList<ScrollSynergy> synergyCatalog = null)
        {
            var lines = new List<string>();
            foreach (var synergy in ScrollCombiner.ActiveSynergies(selection, synergyCatalog))
                lines.Add(SynergyLine(synergy));
            foreach (var change in Changes(baseSettings, selection, synergyCatalog))
                lines.Add(change.ToString());
            return string.Join("\n", lines);
        }

        public static string SynergyLine(ScrollSynergy synergy) =>
            string.IsNullOrEmpty(synergy.description)
                ? $"Sinerji: {synergy.displayName}"
                : $"Sinerji: {synergy.displayName} - {synergy.description}";

        public static string Label(GenerationParameter parameter)
        {
            switch (parameter)
            {
                case GenerationParameter.Width: return "Genişlik";
                case GenerationParameter.Height: return "Yükseklik";
                case GenerationParameter.MainPathWidth: return "Yol genişliği";
                case GenerationParameter.MainPathWander: return "Yol kıvrımı";
                case GenerationParameter.RoomCount: return "Oda";
                case GenerationParameter.RoomMinSize: return "En küçük oda";
                case GenerationParameter.RoomMaxSize: return "En büyük oda";
                case GenerationParameter.BranchCount: return "Yan yol";
                case GenerationParameter.BranchMinLength: return "En kısa yan yol";
                case GenerationParameter.BranchMaxLength: return "En uzun yan yol";
                case GenerationParameter.BranchRoomChance: return "Yan yol sonu oda";
                case GenerationParameter.EnemyDensity: return "Düşman";
                case GenerationParameter.ChestChance: return "Sandık";
                case GenerationParameter.TrapChance: return "Tuzak";
                case GenerationParameter.SecretChance: return "Gizli geçit";
                case GenerationParameter.PitChance: return "Çukur";
                default: return parameter.ToString();
            }
        }

        /// <summary>Tamsayılar tam, olasılıklar yüzde, düşman yoğunluğu ondalıklı gösterilir.</summary>
        public static string Format(GenerationParameter parameter, float value)
        {
            if (GenerationParameters.IsInteger(parameter))
                return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
            if (parameter == GenerationParameter.EnemyDensity)
                return value.ToString("0.#", CultureInfo.InvariantCulture);
            return "%" + Mathf.RoundToInt(value * 100f).ToString(CultureInfo.InvariantCulture);
        }
    }
}
