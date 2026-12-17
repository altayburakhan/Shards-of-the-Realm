using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Bir kalıcı gelişimin alınmış seviyesi.</summary>
    [Serializable]
    public class UpgradeLevel
    {
        public string id;
        public int level;
    }

    /// <summary>Ortak kalıcı envanterde saklanan bir eşya (koşu sonunda gelir, kampta eritilir; SHA-97).</summary>
    [Serializable]
    public class StoredItem
    {
        public string id;
        public int tier;
        public int level;
    }

    /// <summary>Ortak kalıcı envanterde bir malzemenin bir tierdeki miktarı (crafting, SHA-95).</summary>
    [Serializable]
    public class MaterialStack
    {
        public string id;
        public int tier;
        public int count;
    }

    /// <summary>
    /// Run'lar arası kalan her şey: kasadaki altın, kalıcı gelişim seviyeleri, yarıda kalmış bir run'ın altını
    /// (oyun kapanırsa bir sonraki açılışta ölüm gibi sayılır) ve tanıtımı gösterilmiş düşmanlar.
    /// </summary>
    [Serializable]
    public class ProgressData
    {
        public int bank;
        public List<UpgradeLevel> upgrades = new List<UpgradeLevel>();
        public bool runPending;
        public int pendingSecured;
        public int pendingAtRisk;
        /// <summary>Tanıtım penceresi bir kez gösterilmiş karşılaşmalar (düşman kimliği, "boss:..", "elite").</summary>
        public List<string> seenEncounters = new List<string>();
        /// <summary>Toplanan kristal parçaları: "tablet:sıra" (ör. "dungeon:0"); kalıcıdır (CrystalShards).</summary>
        public List<string> shards = new List<string>();
        /// <summary>Bütün sınıfların ortak kalıcı malzeme envanteri (crafting; ölünce de kalır).</summary>
        public List<MaterialStack> materials = new List<MaterialStack>();
        /// <summary>Son bossu yenilerek bitirilen bölgeler (Regions; sonraki bölgeyi açar).</summary>
        public List<string> completedRegions = new List<string>();
        /// <summary>
        /// Gizli Kararlılık (BossResolve): boss başına yenilgi yükü, "BossAsset=n". Oyuncuya gösterilmez; boss yenilince
        /// silinir.
        /// </summary>
        public List<string> bossResolve = new List<string>();

        /// <summary>Boss'un yenilgi yükü (yoksa 0).</summary>
        public int ResolveOf(string bossId)
        {
            if (bossResolve == null || string.IsNullOrEmpty(bossId))
                return 0;
            var prefix = bossId + "=";
            foreach (var entry in bossResolve)
            {
                if (entry.StartsWith(prefix) && int.TryParse(entry.Substring(prefix.Length), out var value))
                    return value;
            }
            return 0;
        }

        /// <summary>Boss'un yenilgi yükünü yazar (0 ise kaydı siler).</summary>
        public void SetResolve(string bossId, int stacks)
        {
            if (string.IsNullOrEmpty(bossId))
                return;
            bossResolve ??= new List<string>();
            bossResolve.RemoveAll(entry => entry.StartsWith(bossId + "="));
            if (stacks > 0)
                bossResolve.Add(bossId + "=" + stacks);
        }

        public bool HasCompletedRegion(string id) => completedRegions != null && completedRegions.Contains(id);

        /// <summary>Bölgeyi bitirildi sayar; ilk kez bitirildiyse true.</summary>
        public bool CompleteRegion(string id)
        {
            completedRegions ??= new List<string>();
            if (string.IsNullOrEmpty(id) || completedRegions.Contains(id))
                return false;
            completedRegions.Add(id);
            return true;
        }

        public int MaterialCount(string id, int tier)
        {
            if (materials == null)
                return 0;
            foreach (var stack in materials)
                if (stack.id == id && stack.tier == tier)
                    return stack.count;
            return 0;
        }

        /// <summary>Malzemenin bütün tierlerdeki toplamı.</summary>
        public int MaterialTotal(string id)
        {
            var total = 0;
            if (materials != null)
                foreach (var stack in materials)
                    if (stack.id == id)
                        total += stack.count;
            return total;
        }

        /// <summary>Ortak kalıcı envanterdeki eşyalar (koşu sonunda çantadakiler ve takılılar; başlangıç takımı hariç).</summary>
        public List<StoredItem> storedItems = new List<StoredItem>();

        /// <summary>Alt sınıf ekipmanının seviyeleri (crafting; Kamp sıfırlamasından etkilenmez).</summary>
        public List<UpgradeLevel> craftLevels = new List<UpgradeLevel>();
        /// <summary>Sınıfların seçili başlangıç takımı: "warrior=Fighter" gibi.</summary>
        public List<string> craftKits = new List<string>();

        public int CraftLevelOf(string id)
        {
            if (craftLevels != null)
                foreach (var entry in craftLevels)
                    if (entry.id == id)
                        return entry.level;
            return 0;
        }

        public void SetCraftLevel(string id, int level)
        {
            craftLevels ??= new List<UpgradeLevel>();
            foreach (var entry in craftLevels)
            {
                if (entry.id == id)
                {
                    entry.level = level;
                    return;
                }
            }
            craftLevels.Add(new UpgradeLevel { id = id, level = level });
        }

        public string KitOf(string classId)
        {
            if (craftKits != null)
                foreach (var entry in craftKits)
                    if (entry.StartsWith(classId + "="))
                        return entry.Substring(classId.Length + 1);
            return null;
        }

        public void SetKit(string classId, string subclass)
        {
            craftKits ??= new List<string>();
            craftKits.RemoveAll(e => e.StartsWith(classId + "="));
            craftKits.Add(classId + "=" + subclass);
        }

        /// <summary>Malzemeyi düşer (en çok olan kadar); boşalan yığın silinir.</summary>
        public void RemoveMaterial(string id, int tier, int count)
        {
            if (materials == null || count <= 0)
                return;
            for (var i = 0; i < materials.Count; i++)
            {
                if (materials[i].id != id || materials[i].tier != tier)
                    continue;
                materials[i].count -= Math.Min(count, materials[i].count);
                if (materials[i].count <= 0)
                    materials.RemoveAt(i);
                return;
            }
        }

        /// <summary>
        /// Malzemenin tier'ından World.CraftMaterials.UpgradeCost tanesini bir üst tierin bir tanesine çevirir (SHA-102);
        /// Turuncu en üst. Yetmiyorsa false.
        /// </summary>
        public bool UpgradeMaterial(string id, int tier, int cost)
        {
            if (cost <= 0 || tier < 0 || tier >= (int)ShardsOfTheRealm.Gameplay.Equipment.EquipmentTier.Orange || MaterialCount(id, tier) < cost)
                return false;
            RemoveMaterial(id, tier, cost);
            AddMaterial(id, tier + 1, 1);
            return true;
        }

        public void AddMaterial(string id, int tier, int count)
        {
            if (string.IsNullOrEmpty(id) || count <= 0)
                return;
            materials ??= new List<MaterialStack>();
            foreach (var stack in materials)
            {
                if (stack.id == id && stack.tier == tier)
                {
                    stack.count += count;
                    return;
                }
            }
            materials.Add(new MaterialStack { id = id, tier = tier, count = count });
        }

        public bool HasShard(string tablet, int index) => shards != null && shards.Contains(CrystalShards.Key(tablet, index));

        /// <summary>Parçayı ekler; yeni eklendiyse true.</summary>
        public bool AddShard(string tablet, int index)
        {
            shards ??= new List<string>();
            var key = CrystalShards.Key(tablet, index);
            if (string.IsNullOrEmpty(tablet) || index < 0 || shards.Contains(key))
                return false;
            shards.Add(key);
            return true;
        }

        public int ShardCount(string tablet)
        {
            var count = 0;
            for (var i = 0; i < CrystalShards.PiecesPerTablet; i++)
            {
                if (HasShard(tablet, i))
                    count++;
            }
            return count;
        }

        public bool IsTabletComplete(string tablet) => ShardCount(tablet) >= CrystalShards.PiecesPerTablet;

        public bool HasSeen(string encounterId) => seenEncounters != null && seenEncounters.Contains(encounterId);

        /// <summary>Karşılaşmayı görüldü sayar; yeni eklendiyse true.</summary>
        public bool MarkSeen(string encounterId)
        {
            seenEncounters ??= new List<string>();
            if (string.IsNullOrEmpty(encounterId) || seenEncounters.Contains(encounterId))
                return false;
            seenEncounters.Add(encounterId);
            return true;
        }

        public int LevelOf(string id)
        {
            var entry = upgrades.Find(u => u.id == id);
            return entry != null ? entry.level : 0;
        }

        public void SetLevel(string id, int level)
        {
            var entry = upgrades.Find(u => u.id == id);
            if (entry == null)
                upgrades.Add(entry = new UpgradeLevel { id = id });
            entry.level = Mathf.Max(0, level);
        }

        /// <summary>Yarıda kalmış run'ın altını ölüm kuralıyla kasaya geçirir. Bir şey geçtiyse true.</summary>
        /// <summary>
        /// Kamp ağacından kaldırılan gelişimler (SHA-178: Takla / Işınlanma dalı) ve seviye fiyatları. Kayıtta seviyesi varsa
        /// silinir, harcanan altının tamamı kasaya döner.
        /// </summary>
        public static readonly Dictionary<string, int[]> RetiredUpgrades = new Dictionary<string, int[]>
        {
            ["roll"] = new[] { 45, 125, 235 },
            ["roll_guard"] = new[] { 120, 200, 250 },
            ["roll_tackle"] = new[] { 150, 250, 350 },
            ["shadow_step"] = new[] { 450 },
            ["blast_roll"] = new[] { 300, 550 },
            ["swift_hand"] = new[] { 150, 250, 375, 525, 700 },
            ["nimble_body"] = new[] { 150, 275, 425, 600 },
            ["blink_master"] = new[] { 45, 125, 235 },
            ["echo_time"] = new[] { 120, 200, 250 },
            ["blink_strike"] = new[] { 150, 250, 350 },
            ["shadow_blink"] = new[] { 450 },
            ["blink_blast"] = new[] { 300, 550 },
            ["swift_blink"] = new[] { 150, 275, 425, 600 },
        };

        /// <summary>Kaldırılan gelişimlerin parasını iade eder (SHA-178). Bir şey değiştiyse true; kaydetmek çağıranın işi.</summary>
        public bool RefundRetiredUpgrades()
        {
            var changed = false;
            for (var i = upgrades.Count - 1; i >= 0; i--)
            {
                var entry = upgrades[i];
                if (entry == null || !RetiredUpgrades.TryGetValue(entry.id, out var costs))
                    continue;
                for (var level = 0; level < entry.level && level < costs.Length; level++)
                    bank += costs[level];
                upgrades.RemoveAt(i);
                changed = true;
            }
            return changed;
        }

        public bool SettlePendingRun()
        {
            if (!runPending)
                return false;
            bank += RunGold.KeptOnDeath(pendingSecured, pendingAtRisk);
            ClearPendingRun();
            return true;
        }

        public void SetPendingRun(int secured, int atRisk)
        {
            runPending = true;
            pendingSecured = Mathf.Max(0, secured);
            pendingAtRisk = Mathf.Max(0, atRisk);
        }

        public void ClearPendingRun()
        {
            runPending = false;
            pendingSecured = 0;
            pendingAtRisk = 0;
        }
    }

    /// <summary>
    /// İlerlemeyi Application.persistentDataPath/progress.json dosyasında tutar. Dosya yoksa ya da bozuksa boş ilerleme
    /// döner. Testler PathOverride ile başka bir dosya kullanır.
    /// </summary>
    public static class ProgressStore
    {
        public const string FileName = "progress.json";

        /// <summary>Boş değilse bu dosya kullanılır (testler için).</summary>
        public static string PathOverride { get; set; }

        public static string FilePath =>
            string.IsNullOrEmpty(PathOverride) ? Path.Combine(Application.persistentDataPath, FileName) : PathOverride;

        public static ProgressData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonUtility.FromJson<ProgressData>(File.ReadAllText(FilePath)) ?? new ProgressData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"İlerleme okunamadı ({FilePath}): {e.Message}");
            }
            return new ProgressData();
        }

        public static void Save(ProgressData data)
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data ?? new ProgressData(), true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"İlerleme yazılamadı ({FilePath}): {e.Message}");
            }
        }

        /// <summary>Kaydı okur; yarıda kalmış bir run varsa ölüm kuralıyla kasaya geçirip kaydeder.</summary>
        public static ProgressData LoadSettled()
        {
            var data = Load();
            var refunded = data.RefundRetiredUpgrades();
            if (data.SettlePendingRun() | refunded)
                Save(data);
            return data;
        }

        /// <summary>Her şeyi siler: kasa 0, gelişim yok.</summary>
        public static void Reset()
        {
            try
            {
                if (File.Exists(FilePath))
                    File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"İlerleme silinemedi ({FilePath}): {e.Message}");
            }
        }
    }
}
