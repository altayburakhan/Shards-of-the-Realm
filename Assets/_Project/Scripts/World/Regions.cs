using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Bir bölge: kimlik (kayıt ve dil anahtarı), bölüm sayısı ve ara bossların geldiği bölümler.</summary>
    public sealed class RegionInfo
    {
        public readonly string Id;
        public readonly int RoomCount;
        /// <summary>Ara bosslar bu bölümlerin çıkışından sonra gelir (sırayla); son boss RoomCount'tan sonra.</summary>
        public readonly int[] MidBossRooms;
        /// <summary>Altın çarpanı (düşman, bölüm geçme, boss): sonraki bölgeler daha zor, daha çok kazandırır.</summary>
        public readonly float GoldMultiplier;

        public RegionInfo(string id, int roomCount, float goldMultiplier, params int[] midBossRooms)
        {
            Id = id;
            RoomCount = roomCount;
            GoldMultiplier = goldMultiplier;
            MidBossRooms = midBossRooms;
        }

        public string Name => Core.Localization.Loc.Get("region." + Id + ".name");
    }

    /// <summary>
    /// Bölgeler (SHA-265/266): bir bölge 12 bölüm, 4. ve 8. bölümden sonra ara boss, 12'den sonra son boss; son boss
    /// yenilince bölge biter ve sonraki bölge açılır. Seçili bölge PlayerPrefs'te; bitirilenler ProgressData'da.
    /// </summary>
    public static class Regions
    {
        public const string SilentDungeon = "silent_dungeon";
        public const string MossTemple = "moss_temple";
        public const string SelectedKey = "Shards.Region";

        public static readonly RegionInfo[] All =
        {
            new RegionInfo(SilentDungeon, 12, 1f, 4, 8),
            // SHA-271: ormanın yuttuğu yılan kültü tapınağı; kendi düşmanları, bossları ve harita seti (RegionContent).
            new RegionInfo(MossTemple, 12, 1.5f, 4, 8),
        };

        public static RegionInfo First => All[0];

        public static int IndexOf(string id)
        {
            for (var i = 0; i < All.Length; i++)
                if (All[i].Id == id)
                    return i;
            return -1;
        }

        public static RegionInfo Find(string id)
        {
            var index = IndexOf(id);
            return index >= 0 ? All[index] : null;
        }

        /// <summary>İlk bölge hep açık; sonrakiler bir öncekini bitirince.</summary>
        public static bool IsUnlocked(ProgressData data, int index) =>
            index == 0 || (index > 0 && index < All.Length && data != null && data.HasCompletedRegion(All[index - 1].Id));

        /// <summary>Koşunun bölgesi: seçili ve açıksa o, değilse ilk bölge.</summary>
        public static RegionInfo Selected
        {
            get
            {
                var index = IndexOf(PlayerPrefs.GetString(SelectedKey, SilentDungeon));
                if (index <= 0)
                    return First;
                return IsUnlocked(ProgressStore.Load(), index) ? All[index] : First;
            }
        }

        public static void Select(string id)
        {
            if (IndexOf(id) < 0)
                return;
            PlayerPrefs.SetString(SelectedKey, id);
            PlayerPrefs.Save();
        }
    }
}
