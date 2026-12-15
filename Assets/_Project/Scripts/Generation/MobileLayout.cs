using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Telefonda bölüm haritası (SHA-238): PC'nin 70x44'lük, 4 odalı, 3 dallı haritası telefonda fazla büyük ve uzundu,
    /// 2 hücrelik dallar dar koridorlarda kafa çarpmaya yol açıyordu. Telefonda harita küçük, 2 odalı, dalsız ve daha düz
    /// bir ana yolla kurulur. Parşömenlerin ve sinerjilerin harita etkileri PC'deki varsayılan ayarlara göre farkları
    /// üzerinden ölçeklenir: boyut çarpanı aynen, en fazla +1 oda ve en fazla 1 kısa dal (ör. Keşif: 3 oda, 1 dal, ×1,3 boy).
    /// Düşman yoğunluğu, sandık, tuzak, gizli geçit ve çukur olasılıkları değişmez (yoğunluk alana göre, harita küçülünce
    /// düşman sayısı da azalır).
    /// </summary>
    public static class MobileLayout
    {
        public const int Width = 44;
        public const int Height = 30;
        public const int Rooms = 2;
        /// <summary>Parşömen ne kadar oda eklerse eklesin telefonda en fazla bu kadar fazla oda.</summary>
        public const int MaxExtraRooms = 1;
        /// <summary>Telefonda dal yok; parşömen dal eklerse en fazla bu kadar.</summary>
        public const int MaxBranches = 1;
        public const int RoomMinSize = 10;
        public const int RoomMaxSize = 14;
        public const int BranchMinLength = 4;
        public const int BranchMaxLength = 8;
        /// <summary>Ana yolun kıvrımı (PC 0,35): daha düz yol, daha az labirent.</summary>
        public const float Wander = 0.2f;

        /// <summary>Parşömen farklarının ölçüldüğü PC varsayılanı (Dungeon sahnesindeki ayarlarla aynı).</summary>
        private static readonly GenerationSettings Reference = new GenerationSettings();

        /// <summary>Ayarların telefon hâli (kopya; verilen ayar değişmez).</summary>
        public static GenerationSettings Shape(GenerationSettings settings)
        {
            if (settings == null)
                return null;
            var shaped = settings.Clone();
            shaped.width = Mathf.Max(GenerationSettings.MinWidth,
                Mathf.RoundToInt(Width * settings.width / (float)Reference.width));
            shaped.height = Mathf.Max(GenerationSettings.MinHeight,
                Mathf.RoundToInt(Height * settings.height / (float)Reference.height));
            shaped.roomCount = Mathf.Max(1, Rooms + Mathf.Min(settings.roomCount - Reference.roomCount, MaxExtraRooms));
            shaped.roomMinSize = RoomMinSize;
            shaped.roomMaxSize = RoomMaxSize;
            shaped.branchCount = Mathf.Clamp(settings.branchCount - Reference.branchCount, 0, MaxBranches);
            shaped.branchMinLength = Mathf.Min(settings.branchMinLength, BranchMinLength);
            shaped.branchMaxLength = Mathf.Min(settings.branchMaxLength, BranchMaxLength);
            shaped.mainPathWander = Mathf.Clamp(Wander + settings.mainPathWander - Reference.mainPathWander, 0f,
                GenerationSettings.MaxWander);
            shaped.mainPathWidth = GenerationSettings.MaxPathWidth;
            return shaped;
        }
    }
}
