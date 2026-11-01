using ShardsOfTheRealm.Core.Localization;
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

            public override string ToString() =>
                Loc.Format("scrolls.change_line", Label(Parameter), Format(Parameter, Before), Format(Parameter, After));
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
            string.IsNullOrEmpty(synergy.Description)
                ? Loc.Format("scrolls.synergy_short", synergy.Name)
                : Loc.Format("scrolls.synergy_line", synergy.Name, synergy.Description);

        public static string Label(GenerationParameter parameter)
        {
            switch (parameter)
            {
                case GenerationParameter.Width: return Loc.Get("param.width");
                case GenerationParameter.Height: return Loc.Get("param.height");
                case GenerationParameter.MainPathWidth: return Loc.Get("param.main_path_width");
                case GenerationParameter.MainPathWander: return Loc.Get("param.main_path_wander");
                case GenerationParameter.RoomCount: return Loc.Get("param.room_count");
                case GenerationParameter.RoomMinSize: return Loc.Get("param.room_min_size");
                case GenerationParameter.RoomMaxSize: return Loc.Get("param.room_max_size");
                case GenerationParameter.BranchCount: return Loc.Get("param.branch_count");
                case GenerationParameter.BranchMinLength: return Loc.Get("param.branch_min_length");
                case GenerationParameter.BranchMaxLength: return Loc.Get("param.branch_max_length");
                case GenerationParameter.BranchRoomChance: return Loc.Get("param.branch_room_chance");
                case GenerationParameter.EnemyDensity: return Loc.Get("param.enemy_density");
                case GenerationParameter.ChestChance: return Loc.Get("param.chest_chance");
                case GenerationParameter.TrapChance: return Loc.Get("param.trap_chance");
                case GenerationParameter.SecretChance: return Loc.Get("param.secret_chance");
                case GenerationParameter.PitChance: return Loc.Get("param.pit_chance");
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
