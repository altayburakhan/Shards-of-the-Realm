using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>Parşömen türlerinin renkleri: HUD sayacı ve yerdeki parşömenler aynı rengi kullanır.</summary>
    public static class ScrollPalette
    {
        public static readonly Color War = new Color(0.95f, 0.4f, 0.35f);
        public static readonly Color Treasure = new Color(1f, 0.82f, 0.3f);
        public static readonly Color Exploration = new Color(0.45f, 0.9f, 0.45f);
        public static readonly Color Mystery = new Color(0.72f, 0.5f, 1f);
        public static readonly Color Darkness = new Color(0.45f, 0.4f, 0.6f);
        public static readonly Color GiantHunt = new Color(1f, 0.6f, 0.2f);
        public static readonly Color BoneLegion = new Color(0.9f, 0.88f, 0.78f);
        public static readonly Color BloodMoon = new Color(0.85f, 0.15f, 0.2f);
        public static readonly Color GoldRush = new Color(1f, 0.7f, 0.15f);

        public static Color For(string id)
        {
            switch (id)
            {
                case "war": return War;
                case "treasure": return Treasure;
                case "exploration": return Exploration;
                case "mystery": return Mystery;
                case "darkness": return Darkness;
                case "giant_hunt": return GiantHunt;
                case "bone_legion": return BoneLegion;
                case "blood_moon": return BloodMoon;
                case "gold_rush": return GoldRush;
                default: return Color.white;
            }
        }

        /// <summary>Yerdeki parşömen için yumuşatılmış renk (kâğıt tamamen boyanmasın).</summary>
        public static Color PickupTint(string id) => Color.Lerp(Color.white, For(id), 0.65f);
    }
}
