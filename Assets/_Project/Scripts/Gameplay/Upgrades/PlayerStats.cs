using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    public enum PlayerStat
    {
        MaxHealth,
        MoveSpeed,
        AttackDamage,
        /// <summary>Saldırı sıklığı çarpanı: 1.15 = %15 daha sık saldırı (bekleme süresi bölünür).</summary>
        AttackSpeed,
        CritChance,
        BlockReduction,
        BashCooldown,
    }

    public enum StatOperation
    {
        Add,
        Multiply,
    }

    [Serializable]
    public struct StatModifier
    {
        public PlayerStat stat;
        public StatOperation operation;
        public float value;

        public StatModifier(PlayerStat stat, StatOperation operation, float value)
        {
            this.stat = stat;
            this.operation = operation;
            this.value = value;
        }

        public static StatModifier Add(PlayerStat stat, float value) => new StatModifier(stat, StatOperation.Add, value);
        public static StatModifier Multiply(PlayerStat stat, float value) => new StatModifier(stat, StatOperation.Multiply, value);
    }

    /// <summary>
    /// Oyuncunun değerleri: temel değer + yükseltmeler. Formül parşömenlerle aynı:
    /// (temel + tüm eklemeler) × tüm çarpanlar; sıra önemsiz.
    /// </summary>
    public class PlayerStats
    {
        private readonly float[] baseValues;
        private readonly List<StatModifier> modifiers = new List<StatModifier>();

        public PlayerStats()
        {
            baseValues = new float[Enum.GetValues(typeof(PlayerStat)).Length];
            baseValues[(int)PlayerStat.AttackSpeed] = 1f;
        }

        public event Action Changed;

        public IReadOnlyList<StatModifier> Modifiers => modifiers;

        public void SetBase(PlayerStat stat, float value)
        {
            baseValues[(int)stat] = value;
            Changed?.Invoke();
        }

        public float GetBase(PlayerStat stat) => baseValues[(int)stat];

        public void AddModifiers(IEnumerable<StatModifier> added)
        {
            modifiers.AddRange(added);
            Changed?.Invoke();
        }

        public float Get(PlayerStat stat)
        {
            var add = 0f;
            var multiply = 1f;
            foreach (var modifier in modifiers)
            {
                if (modifier.stat != stat)
                    continue;
                if (modifier.operation == StatOperation.Add)
                    add += modifier.value;
                else
                    multiply *= modifier.value;
            }
            return Clamp(stat, (baseValues[(int)stat] + add) * multiply);
        }

        /// <summary>Anlamsız sonuçları sınırlar (negatif can, %100'ü aşan blok vb.).</summary>
        private static float Clamp(PlayerStat stat, float value)
        {
            switch (stat)
            {
                case PlayerStat.MaxHealth: return Mathf.Max(1f, value);
                case PlayerStat.CritChance: return Mathf.Clamp01(value);
                case PlayerStat.BlockReduction: return Mathf.Clamp(value, 0f, 0.95f);
                case PlayerStat.AttackSpeed: return Mathf.Max(0.1f, value);
                default: return Mathf.Max(0f, value);
            }
        }
    }
}
