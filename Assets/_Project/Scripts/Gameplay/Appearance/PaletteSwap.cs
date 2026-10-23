using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>Palet değiştirme gölgelendiricisine (Shards/UI Palette Swap) renk çiftlerini verir.</summary>
    public static class PaletteSwap
    {
        /// <summary>Gölgelendiricinin aynı anda değiştirebildiği renk sayısı (MAX_SWAPS).</summary>
        public const int MaxSwaps = 12;

        private static readonly int SrcColors = Shader.PropertyToID("_SrcColors");
        private static readonly int DstColors = Shader.PropertyToID("_DstColors");
        private static readonly int SwapCount = Shader.PropertyToID("_SwapCount");

        /// <summary>from[i] rengindeki pikseller to[i] olur (renkler gama uzayında; fazlası yok sayılır).</summary>
        public static void Apply(Material material, IReadOnlyList<Color32> from, IReadOnlyList<Color32> to)
        {
            var count = Mathf.Min(MaxSwaps, Mathf.Min(from.Count, to.Count));
            var source = new Vector4[MaxSwaps];
            var target = new Vector4[MaxSwaps];
            for (var i = 0; i < count; i++)
            {
                source[i] = (Color)from[i];
                target[i] = (Color)to[i];
            }
            material.SetVectorArray(SrcColors, source);
            material.SetVectorArray(DstColors, target);
            material.SetFloat(SwapCount, count);
        }
    }
}
