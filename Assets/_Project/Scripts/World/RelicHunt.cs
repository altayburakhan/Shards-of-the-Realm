using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Yadigârın run boyunca verdiği güç.</summary>
    public enum RelicBonus
    {
        Speed,
        Damage,
        Health,
    }

    /// <summary>
    /// Kayıp Yadigârlar (Keşif Parşömeni) kuralları: yadigârlar nereye konur, ne verir. Yerleşim ve bonus bölümün
    /// seed'ine bağlıdır (aynı bölüm hep aynı).
    /// </summary>
    public static class RelicHunt
    {
        public const int RelicCount = Generation.RuleValues.RelicCount;
        /// <summary>Yadigârlar birbirine ve başlangıca en az bu kadar (hücre) uzak.</summary>
        public const int MinSpacing = 6;
        public const float SpeedBonus = 1.01f;
        public const float DamageBonus = 1.01f;
        public const float HealthBonus = 1f;
        public static readonly ulong RelicStream = SeedHash.FromString("relics");

        public static string NameOf(RelicBonus bonus)
        {
            switch (bonus)
            {
                case RelicBonus.Speed: return Core.Localization.Loc.Get("relic.name.speed");
                case RelicBonus.Damage: return Core.Localization.Loc.Get("relic.name.damage");
                default: return Core.Localization.Loc.Get("relic.name.health");
            }
        }

        /// <summary>"+%1 hareket hızı" gibi; {0} yadigârın değeri (ModifierOf).</summary>
        public static string EffectOf(RelicBonus bonus) =>
            Core.Localization.Loc.Format(EffectKeyOf(bonus), Core.Localization.Loc.Number(ModifierOf(bonus).ShownValue));

        public static string EffectKeyOf(RelicBonus bonus)
        {
            switch (bonus)
            {
                case RelicBonus.Speed: return "relic.effect.speed";
                case RelicBonus.Damage: return "relic.effect.damage";
                default: return "relic.effect.health";
            }
        }

        public static StatModifier ModifierOf(RelicBonus bonus)
        {
            switch (bonus)
            {
                case RelicBonus.Speed: return new StatModifier(PlayerStat.MoveSpeed, StatOperation.Multiply, SpeedBonus);
                case RelicBonus.Damage: return new StatModifier(PlayerStat.AttackDamage, StatOperation.Multiply, DamageBonus);
                default: return new StatModifier(PlayerStat.MaxHealth, StatOperation.Add, HealthBonus);
            }
        }

        /// <summary>index'inci yadigârın gücü (aynı seed hep aynı).</summary>
        public static RelicBonus RollBonus(ulong mapSeed, int index) =>
            (RelicBonus)new SeededRandom(SeedHash.Combine(mapSeed, RelicStream, (ulong)index)).Range(0, 3);

        /// <summary>
        /// Yadigârların hücreleri: önce çıkmaz uçlar (başlangıca uzak olanlar önde), yetmezse odaların başlangıca en uzak
        /// hücreleri. Başlangıç, çıkış ve birbirlerine MinSpacing'den yakın hücreler atlanır. Yer kalmazsa daha az döner.
        /// </summary>
        public static List<Vector2Int> PickCells(MapData map, ulong mapSeed, int count = RelicCount,
            IReadOnlyCollection<Vector2Int> avoid = null)
        {
            var result = new List<Vector2Int>();
            if (map == null || count <= 0)
                return result;
            var random = new SeededRandom(SeedHash.Combine(mapSeed, RelicStream));
            var deadEnds = new List<Vector2Int>();
            foreach (var cell in map.DeadEnds)
            {
                if (map.IsWalkable(cell))
                    deadEnds.Add(cell);
            }
            // Karışık sıra, sonra uzaklığa göre: eşit uzaklıklar seed'e göre farklı.
            Shuffle(deadEnds, random);
            deadEnds.Sort((a, b) => Distance(map.Start, b).CompareTo(Distance(map.Start, a)));
            TakeSpaced(map, deadEnds, result, count, avoid);
            if (result.Count >= count)
                return result;

            var roomCells = new List<Vector2Int>();
            foreach (var room in map.Rooms)
            {
                var center = new Vector2Int(room.x + room.width / 2, room.y + room.height / 2);
                if (map.IsWalkable(center))
                    roomCells.Add(center);
            }
            Shuffle(roomCells, random);
            roomCells.Sort((a, b) => Distance(map.Start, b).CompareTo(Distance(map.Start, a)));
            TakeSpaced(map, roomCells, result, count, avoid);
            return result;
        }

        private static void TakeSpaced(MapData map, List<Vector2Int> candidates, List<Vector2Int> result, int count,
            IReadOnlyCollection<Vector2Int> avoid)
        {
            foreach (var cell in candidates)
            {
                if (result.Count >= count)
                    return;
                if (cell == map.Exit || Distance(cell, map.Start) < MinSpacing || Distance(cell, map.Exit) < 2)
                    continue;
                if (avoid != null && Near(cell, avoid))
                    continue;
                var spaced = true;
                foreach (var taken in result)
                {
                    if (Distance(cell, taken) < MinSpacing)
                    {
                        spaced = false;
                        break;
                    }
                }
                if (spaced)
                    result.Add(cell);
            }
        }

        private static int Distance(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        /// <summary>Kaçınılacak bir hücreye 2 adımdan yakın mı?</summary>
        private static bool Near(Vector2Int cell, IReadOnlyCollection<Vector2Int> cells)
        {
            foreach (var other in cells)
            {
                if (Distance(cell, other) < 2)
                    return true;
            }
            return false;
        }

        private static void Shuffle(List<Vector2Int> list, SeededRandom random)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
