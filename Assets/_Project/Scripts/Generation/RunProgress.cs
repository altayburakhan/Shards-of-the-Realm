using System;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Bir run'ın ilerleyişi: run seed'i, şu anki bölüm ve her bölümün harita seed'i.
    /// Aynı run seed'i ve aynı tarifler her zaman aynı bölüm dizisini üretir.
    /// </summary>
    public class RunProgress
    {
        public RunProgress(ulong runSeed, int totalRooms, ulong firstRecipeId = 0)
        {
            if (totalRooms < 1)
                throw new ArgumentOutOfRangeException(nameof(totalRooms), "Run en az 1 bölüm olmalı");

            RunSeed = runSeed;
            TotalRooms = totalRooms;
            RecipeId = firstRecipeId;
        }

        public ulong RunSeed { get; }
        public int TotalRooms { get; }

        /// <summary>0'dan başlar. Ekranda göstermek için DisplayRoomNumber kullanın.</summary>
        public int RoomIndex { get; private set; }

        /// <summary>Bu bölümü oluşturan parşömen tarifi (Faz 5'e kadar 0).</summary>
        public ulong RecipeId { get; private set; }

        public bool IsComplete { get; private set; }

        public int DisplayRoomNumber => RoomIndex + 1;
        public bool IsFinalRoom => RoomIndex == TotalRooms - 1;

        public ulong CurrentMapSeed => MapGenerator.ComputeMapSeed(RunSeed, RoomIndex, RecipeId);

        /// <summary>Sonraki bölüme geçer. Son bölümden sonra run tamamlanır ve false döner.</summary>
        public bool Advance(ulong nextRecipeId = 0)
        {
            if (IsComplete)
                return false;

            if (IsFinalRoom)
            {
                IsComplete = true;
                return false;
            }

            RoomIndex++;
            RecipeId = nextRecipeId;
            return true;
        }
    }
}
