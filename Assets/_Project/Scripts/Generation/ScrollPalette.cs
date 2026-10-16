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

        public static Color For(string id)
        {
            switch (id)
            {
                case "war": return War;
                case "treasure": return Treasure;
                case "exploration": return Exploration;
                case "mystery": return Mystery;
                default: return Color.white;
            }
        }

        /// <summary>Yerdeki parşömen için yumuşatılmış renk (kâğıt tamamen boyanmasın).</summary>
        public static Color PickupTint(string id) => Color.Lerp(Color.white, For(id), 0.65f);
    }
}
