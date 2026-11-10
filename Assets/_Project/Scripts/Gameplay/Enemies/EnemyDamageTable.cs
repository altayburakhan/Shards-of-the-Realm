using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Düşman türlerinin hasar tipleri (Resources/EnemyDamageTypes): saldırısının tipi ve her tipe direnci. Direnç 0.25 =
    /// %25 az hasar, -0.5 = %50 fazla (zayıflık), 1 = bağışık. Satır kimliği düşmanda EnemyDefinition.id, bossta
    /// BossDefinition asset'inin adı. Tabloda olmayan tür fiziksel vurur, direnci yoktur. Unity'den düzenlenir.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Enemy Damage Types", fileName = ResourceName)]
    public class EnemyDamageTable : ScriptableObject
    {
        public const string ResourceName = "EnemyDamageTypes";

        [Serializable]
        public class Entry
        {
            public string id;
            [Tooltip("Saldırısının (yakın ve ok) hasar tipi.")]
            public DamageType attackType = DamageType.Physical;
            [Range(-1f, 1f)] public float physical;
            [Range(-1f, 1f)] public float fire;
            [Range(-1f, 1f)] public float water;
            [Range(-1f, 1f)] public float lightning;
            [Range(-1f, 1f)] public float sound;
            [Range(-1f, 1f)] public float rot;
            [Range(-1f, 1f)] public float poison;
            [Range(-1f, 1f)] public float blood;
            [Range(-1f, 1f)] public float earth;

            public float Resistance(DamageType type) => type switch
            {
                DamageType.Physical => physical,
                DamageType.Fire => fire,
                DamageType.Water => water,
                DamageType.Lightning => lightning,
                DamageType.Sound => sound,
                DamageType.Rot => rot,
                DamageType.Poison => poison,
                DamageType.Blood => blood,
                DamageType.Earth => earth,
                _ => 0f,
            };

            public void SetResistance(DamageType type, float value)
            {
                switch (type)
                {
                    case DamageType.Physical: physical = value; break;
                    case DamageType.Fire: fire = value; break;
                    case DamageType.Water: water = value; break;
                    case DamageType.Lightning: lightning = value; break;
                    case DamageType.Sound: sound = value; break;
                    case DamageType.Rot: rot = value; break;
                    case DamageType.Poison: poison = value; break;
                    case DamageType.Blood: blood = value; break;
                    case DamageType.Earth: earth = value; break;
                }
            }
        }

        public List<Entry> entries = new List<Entry>();

        private static EnemyDamageTable loaded;
        private static bool triedLoad;

        /// <summary>Oyunun tablosu (Resources'tan; testler Override ile verebilir).</summary>
        public static EnemyDamageTable Current
        {
            get
            {
                if (loaded == null && !triedLoad)
                {
                    triedLoad = true;
                    loaded = Resources.Load<EnemyDamageTable>(ResourceName);
                }
                return loaded;
            }
        }

        public static void Override(EnemyDamageTable table)
        {
            loaded = table;
            triedLoad = table == null ? false : true;
        }

        public Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (var entry in entries)
            {
                if (entry != null && entry.id == id)
                    return entry;
            }
            return null;
        }

        /// <summary>Türün saldırı tipi (tabloda yoksa fiziksel).</summary>
        public static DamageType AttackTypeOf(string id) => Current?.Find(id)?.attackType ?? DamageType.Physical;

        /// <summary>Türün dirençlerini (ve elitse elementinin bonusunu) canlının DamageResistances'ına yazar.</summary>
        public static void ApplyTo(GameObject target, string id, Core.EliteElement elite = Core.EliteElement.None)
        {
            if (target == null)
                return;
            var entry = Current?.Find(id);
            if (entry == null && elite == Core.EliteElement.None && !target.TryGetComponent(out DamageResistances _))
                return;
            var resistances = DamageResistances.On(target);
            for (var i = 0; i < DamageTypes.Count; i++)
            {
                var type = (DamageType)i;
                resistances.Set(type, (entry?.Resistance(type) ?? 0f) + EliteBonus(elite, type));
            }
        }

        /// <summary>Elit elementinin direnç bonusu: ateş eliti Ateş'e, su eliti Su'ya, toprak eliti Toprak'a ve Fiziksel'e dirençli.</summary>
        public const float EliteResistance = 0.5f;
        public const float EarthEliteResistance = 0.25f;

        public static float EliteBonus(Core.EliteElement elite, DamageType type) => (elite, type) switch
        {
            (Core.EliteElement.Fire, DamageType.Fire) => EliteResistance,
            (Core.EliteElement.Water, DamageType.Water) => EliteResistance,
            (Core.EliteElement.Earth, DamageType.Physical) => EarthEliteResistance,
            (Core.EliteElement.Earth, DamageType.Earth) => EliteResistance,
            _ => 0f,
        };
    }
}
