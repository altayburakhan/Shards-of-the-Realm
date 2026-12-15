using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşman ölünce malzemeler ölüm yerine düşer (SHA-99, MaterialPickup); oyuncu üstüne gidince ortak kalıcı envantere
    /// yazılır (Grant, SHA-95): koşu biterken de ölünce de kalırlar, oyun kapansa bile kaybolmaz. Health.AnyDied'ı dinlediği
    /// için zindanda da Sandbox'ta da çalışır (hile panelinden doğan düşmanlar dahil). Gained her toplanan malzeme için
    /// (HUD'daki ganimet levhası gösterir).
    /// </summary>
    public static class MaterialCollector
    {
        /// <summary>Bir malzeme envantere girdi.</summary>
        public static event Action<MaterialDrop> Gained;

        /// <summary>Testler ve hile paneli kapatabilir.</summary>
        public static bool Enabled { get; set; } = true;

        private static readonly System.Random rng = new System.Random();
        private static bool subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Subscribe()
        {
            if (subscribed)
                return;
            Health.AnyDied += OnAnyDied;
            subscribed = true;
        }

        private static void OnAnyDied(Health target)
        {
            if (!Enabled || !Application.isPlaying || target == null || target.Faction != Faction.Enemy || !target.CountsAsKill)
                return;
            var boss = target.GetComponent<BossController>() != null;
            var enemy = target.TryGetComponent(out EnemyController controller) ? controller.Definition : null;
            if (!boss && enemy == null)
                return;
            var elite = target.TryGetComponent(out EnemyElite marker) ? marker.Element : EliteElement.None;
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerUpgrades>();
            var classId = player != null ? player.ClassId : PlayerClasses.Selected;
            var director = UnityEngine.Object.FindFirstObjectByType<SpawnDirector>();
            var room = director != null ? director.RoomNumber : 1;
            var drops = MaterialDrops.Roll(enemy, elite, boss, classId, SubclassOf(player), room, rng);
            // Telefonda yarı alanlı haritada düşman da yarı: haritadaki düşmanın malzemesi 2 kat (SHA-239).
            if (director != null && director.IsMapEnemy(target))
                drops = Multiplied(drops, Core.MobileTuning.EnemyLootMultiplier);
            DropOnGround(drops, target.transform.position, director);
        }

        /// <summary>Her malzemenin adedi bu katına (yukarı yuvarlanır); çarpan 1 ise liste aynen döner.</summary>
        public static List<MaterialDrop> Multiplied(List<MaterialDrop> drops, float multiplier)
        {
            if (drops == null || Mathf.Approximately(multiplier, 1f))
                return drops;
            var result = new List<MaterialDrop>(drops.Count);
            foreach (var drop in drops)
                result.Add(new MaterialDrop(drop.Material, drop.Tier, Mathf.Max(1, Mathf.CeilToInt(drop.Count * multiplier))));
            return result;
        }

        /// <summary>Malzemeleri yere savurur; zindanda bölümün nesnelerine katılır (bölüm temizlenince kalkar).</summary>
        public static void DropOnGround(IReadOnlyList<MaterialDrop> drops, Vector3 position, SpawnDirector director)
        {
            if (drops == null)
                return;
            Func<Vector3, bool> walkable = director != null ? director.IsWalkable : (Func<Vector3, bool>)null;
            for (var i = 0; i < drops.Count; i++)
            {
                var pickup = MaterialPickup.Spawn(drops[i], position, i, walkable);
                if (director != null)
                    director.Adopt(pickup.gameObject);
            }
        }

        /// <summary>Malzemeleri kalıcı envantere yazar (tek okuma / yazma) ve her biri için Gained.</summary>
        public static void Grant(IReadOnlyList<MaterialDrop> drops)
        {
            if (drops == null || drops.Count == 0)
                return;
            var data = ProgressStore.Load();
            foreach (var drop in drops)
                data.AddMaterial(CraftMaterials.Key(drop.Material), (int)drop.Tier, drop.Count);
            ProgressStore.Save(data);
            foreach (var drop in drops)
                Gained?.Invoke(drop);
        }

        /// <summary>Oyuncunun bu koşudaki alt sınıfı: alt sınıf yükseltmesi en çok olan (yoksa boş).</summary>
        public static string SubclassOf(PlayerUpgrades player)
        {
            if (player == null)
                return string.Empty;
            var counts = new Dictionary<string, int>();
            foreach (var upgrade in player.Owned)
                if (upgrade != null && !string.IsNullOrEmpty(upgrade.subclass))
                    counts[upgrade.subclass] = counts.TryGetValue(upgrade.subclass, out var n) ? n + 1 : 1;
            var best = string.Empty;
            var bestCount = 0;
            foreach (var pair in counts)
            {
                if (pair.Value > bestCount)
                {
                    best = pair.Key;
                    bestCount = pair.Value;
                }
            }
            return best;
        }
    }
}
