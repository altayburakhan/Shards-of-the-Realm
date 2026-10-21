using System;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>Parşömenlerin değiştirebildiği üretim ayarları.</summary>
    public enum GenerationParameter
    {
        Width,
        Height,
        MainPathWidth,
        MainPathWander,
        RoomCount,
        RoomMinSize,
        RoomMaxSize,
        BranchCount,
        BranchMinLength,
        BranchMaxLength,
        BranchRoomChance,
        EnemyDensity,
        ChestChance,
        TrapChance,
        SecretChance,
        /// <summary>Odada çukur olasılığı (sona eklendi: kayıtlı parşömenlerin sıraları değişmesin).</summary>
        PitChance,
    }

    public enum ModifierOperation
    {
        /// <summary>Değere eklenir (ör. oda sayısı +2).</summary>
        Add,
        /// <summary>Değerle çarpılır (ör. düşman yoğunluğu ×1.5).</summary>
        Multiply,
    }

    /// <summary>Tek bir etki: "şu ayarı şu kadar ekle/çarp".</summary>
    [Serializable]
    public struct GenerationModifier
    {
        public GenerationParameter parameter;
        public ModifierOperation operation;
        public float value;

        public GenerationModifier(GenerationParameter parameter, ModifierOperation operation, float value)
        {
            this.parameter = parameter;
            this.operation = operation;
            this.value = value;
        }

        public static GenerationModifier Add(GenerationParameter parameter, float value) =>
            new GenerationModifier(parameter, ModifierOperation.Add, value);

        public static GenerationModifier Multiply(GenerationParameter parameter, float value) =>
            new GenerationModifier(parameter, ModifierOperation.Multiply, value);

        public override string ToString() =>
            operation == ModifierOperation.Add
                ? $"{parameter} {(value >= 0f ? "+" : "")}{value}"
                : $"{parameter} ×{value}";
    }

    /// <summary>GenerationSettings alanlarını GenerationParameter üzerinden okur/yazar.</summary>
    public static class GenerationParameters
    {
        public static bool IsInteger(GenerationParameter parameter)
        {
            switch (parameter)
            {
                case GenerationParameter.MainPathWander:
                case GenerationParameter.BranchRoomChance:
                case GenerationParameter.EnemyDensity:
                case GenerationParameter.ChestChance:
                case GenerationParameter.TrapChance:
                case GenerationParameter.SecretChance:
                case GenerationParameter.PitChance:
                    return false;
                default:
                    return true;
            }
        }

        public static float Get(GenerationSettings s, GenerationParameter parameter)
        {
            switch (parameter)
            {
                case GenerationParameter.Width: return s.width;
                case GenerationParameter.Height: return s.height;
                case GenerationParameter.MainPathWidth: return s.mainPathWidth;
                case GenerationParameter.MainPathWander: return s.mainPathWander;
                case GenerationParameter.RoomCount: return s.roomCount;
                case GenerationParameter.RoomMinSize: return s.roomMinSize;
                case GenerationParameter.RoomMaxSize: return s.roomMaxSize;
                case GenerationParameter.BranchCount: return s.branchCount;
                case GenerationParameter.BranchMinLength: return s.branchMinLength;
                case GenerationParameter.BranchMaxLength: return s.branchMaxLength;
                case GenerationParameter.BranchRoomChance: return s.branchRoomChance;
                case GenerationParameter.EnemyDensity: return s.enemyDensity;
                case GenerationParameter.ChestChance: return s.chestChance;
                case GenerationParameter.TrapChance: return s.trapChance;
                case GenerationParameter.SecretChance: return s.secretChance;
                case GenerationParameter.PitChance: return s.pitChance;
                default: throw new ArgumentOutOfRangeException(nameof(parameter), parameter, null);
            }
        }

        /// <summary>Tamsayı ayarlarda değer en yakın tamsayıya yuvarlanır.</summary>
        public static void Set(GenerationSettings s, GenerationParameter parameter, float value)
        {
            var rounded = Mathf.RoundToInt(value);
            switch (parameter)
            {
                case GenerationParameter.Width: s.width = rounded; break;
                case GenerationParameter.Height: s.height = rounded; break;
                case GenerationParameter.MainPathWidth: s.mainPathWidth = rounded; break;
                case GenerationParameter.MainPathWander: s.mainPathWander = value; break;
                case GenerationParameter.RoomCount: s.roomCount = rounded; break;
                case GenerationParameter.RoomMinSize: s.roomMinSize = rounded; break;
                case GenerationParameter.RoomMaxSize: s.roomMaxSize = rounded; break;
                case GenerationParameter.BranchCount: s.branchCount = rounded; break;
                case GenerationParameter.BranchMinLength: s.branchMinLength = rounded; break;
                case GenerationParameter.BranchMaxLength: s.branchMaxLength = rounded; break;
                case GenerationParameter.BranchRoomChance: s.branchRoomChance = value; break;
                case GenerationParameter.EnemyDensity: s.enemyDensity = value; break;
                case GenerationParameter.ChestChance: s.chestChance = value; break;
                case GenerationParameter.TrapChance: s.trapChance = value; break;
                case GenerationParameter.SecretChance: s.secretChance = value; break;
                case GenerationParameter.PitChance: s.pitChance = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(parameter), parameter, null);
            }
        }
    }
}
