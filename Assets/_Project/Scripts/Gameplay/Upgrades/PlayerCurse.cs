using ShardsOfTheRealm.Core.Localization;
using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>Lanetli sandığın verdiği lanetler (havuz). Sıra kayıtlı değil, yine de sona eklenir.</summary>
    public enum CurseId
    {
        /// <summary>Alınan hasar +%30.</summary>
        Frailty,
        /// <summary>Verilen hasar -%25.</summary>
        Weakness,
        /// <summary>Hareket hızı -%20.</summary>
        Sluggish,
        /// <summary>Azami can -%25.</summary>
        Withering,
        /// <summary>Sonraki bölümlerde düşman sayısı +%50.</summary>
        Horde,
    }

    /// <summary>
    /// Oyuncunun laneti: lanetli sandık açılınca (CursedChest) bir lanet alır; o bölüm ve sonraki DurationOf(lanet) - 1 bölüm
    /// sürer (SHA-56: ağır lanet kısa, hafif lanet uzun) (DungeonRun her bölüm geçişinde AdvanceRoom). Aynı anda tek lanet: lanetliyken yeni lanetli sandık açılmaz.
    /// Değer lanetleri PlayerUpgrades'in geçici grubuna yazılır; Kırılganlık gelen hasarı büyütür (zırhı aşan vuruşlarda da),
    /// Kalabalık'ı SpawnDirector düşman yoğunluğuna katar.
    /// </summary>
    public class PlayerCurse : MonoBehaviour, IIncomingDamageFilter
    {
        /// <summary>En uzun lanet süresi (Kalabalık).</summary>
        public const int DurationRooms = 3;

        /// <summary>Lanetin süresi (bölüm): Ağır Adımlar 1; Kırılganlık, Zayıflık, Solgunluk 2; Kalabalık 3.</summary>
        public static int DurationOf(CurseId curse)
        {
            switch (curse)
            {
                case CurseId.Sluggish: return 1;
                case CurseId.Frailty:
                case CurseId.Weakness:
                case CurseId.Withering: return 2;
                default: return DurationRooms;
            }
        }
        public const float FrailtyMultiplier = 1.3f;
        public const float WeaknessMultiplier = 0.75f;
        public const float SluggishMultiplier = 0.8f;
        public const float WitheringMultiplier = 0.75f;
        public const float HordeDensity = 1.5f;
        public const string ModifierKey = "curse";

        public static readonly CurseId[] Pool = (CurseId[])Enum.GetValues(typeof(CurseId));

        private PlayerUpgrades upgrades;

        /// <summary>Lanet geldi, bir bölüm azaldı ya da bitti.</summary>
        public event Action Changed;

        public CurseId Current { get; private set; }
        /// <summary>Kalan bölüm (bulunulan dahil); 0 = lanet yok.</summary>
        public int RoomsLeft { get; private set; }
        public bool IsCursed => RoomsLeft > 0;
        public float EnemyDensityMultiplier => IsCursed && Current == CurseId.Horde ? HordeDensity : 1f;

        private PlayerUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<PlayerUpgrades>();

        public static string NameOf(CurseId curse)
        {
            switch (curse)
            {
                case CurseId.Frailty: return Loc.Get("curse.name.frailty");
                case CurseId.Weakness: return Loc.Get("curse.name.weakness");
                case CurseId.Sluggish: return Loc.Get("curse.name.sluggish");
                case CurseId.Withering: return Loc.Get("curse.name.withering");
                default: return Loc.Get("curse.name.horde");
            }
        }

        /// <summary>Lanetin açıklaması; {0} çarpanın değişim yüzdesi (×1.3 ve ×0.7 -> 30, işaret metinde).</summary>
        public static string DescriptionOf(CurseId curse) =>
            Loc.Format(DescriptionKeyOf(curse), Loc.Percent(Mathf.Abs(MultiplierOf(curse) - 1f)));

        public static string DescriptionKeyOf(CurseId curse)
        {
            switch (curse)
            {
                case CurseId.Frailty: return "curse.description.frailty";
                case CurseId.Weakness: return "curse.description.weakness";
                case CurseId.Sluggish: return "curse.description.sluggish";
                case CurseId.Withering: return "curse.description.withering";
                default: return "curse.description.horde";
            }
        }

        /// <summary>Lanetin çarpanı (alınan hasar, verilen hasar, hız, can ya da düşman yoğunluğu).</summary>
        public static float MultiplierOf(CurseId curse)
        {
            switch (curse)
            {
                case CurseId.Frailty: return FrailtyMultiplier;
                case CurseId.Weakness: return WeaknessMultiplier;
                case CurseId.Sluggish: return SluggishMultiplier;
                case CurseId.Withering: return WitheringMultiplier;
                default: return HordeDensity;
            }
        }

        /// <summary>Lanetin değer etkisi (Kırılganlık ve Kalabalık değer değiştirmez: boş).</summary>
        public static List<StatModifier> ModifiersFor(CurseId curse)
        {
            var list = new List<StatModifier>();
            switch (curse)
            {
                case CurseId.Weakness:
                    list.Add(StatModifier.Multiply(PlayerStat.AttackDamage, WeaknessMultiplier));
                    break;
                case CurseId.Sluggish:
                    list.Add(StatModifier.Multiply(PlayerStat.MoveSpeed, SluggishMultiplier));
                    break;
                case CurseId.Withering:
                    list.Add(StatModifier.Multiply(PlayerStat.MaxHealth, WitheringMultiplier));
                    break;
            }
            return list;
        }

        /// <summary>Lanetli değilse laneti alır (DurationOf bölüm) ve true döner.</summary>
        public bool Apply(CurseId curse)
        {
            if (IsCursed)
                return false;
            Current = curse;
            RoomsLeft = DurationOf(curse);
            Push();
            return true;
        }

        /// <summary>Yeni bölüme geçildi: lanet bir bölüm azalır, biterse etkisi kalkar.</summary>
        public void AdvanceRoom()
        {
            if (!IsCursed)
                return;
            RoomsLeft--;
            Push();
        }

        /// <summary>Laneti hemen kaldırır (run başı).</summary>
        public void Clear()
        {
            if (!IsCursed)
                return;
            RoomsLeft = 0;
            Push();
        }

        public DamageInfo Filter(DamageInfo hit) =>
            IsCursed && Current == CurseId.Frailty && hit.Amount > 0
                ? hit.With(Mathf.CeilToInt(hit.Amount * FrailtyMultiplier), hit.Knockback)
                : hit;

        private void Push()
        {
            if (Upgrades != null)
                Upgrades.SetTemporaryModifiers(ModifierKey, IsCursed ? ModifiersFor(Current) : null);
            Changed?.Invoke();
        }
    }
}
