using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>
    /// Sprite'ın renkleri değiştirilmiş kopyası (ten, göz, saç rengi). Kopya bir kez üretilir ve saklanır; kaynağın adı,
    /// pivotu ve birim başına pikseli korunur (ışıklı malzemeyle çizilmeye devam eder). Kaynak doku okunabilir olmalı.
    /// </summary>
    public class SpriteRecolor
    {
        private readonly Dictionary<Color32, Color32> map = new Dictionary<Color32, Color32>(new Color32Comparer());
        private readonly Dictionary<Sprite, Sprite> copies = new Dictionary<Sprite, Sprite>();
        private readonly HashSet<Sprite> produced = new HashSet<Sprite>();

        public SpriteRecolor(IReadOnlyList<Color32> from, IReadOnlyList<Color32> to)
        {
            for (var i = 0; i < from.Count && i < to.Count; i++)
                map[from[i]] = to[i];
        }

        public int CopyCount => copies.Count;

        /// <summary>Bu nesnenin ürettiği bir kopya mı (yeniden boyanmasın).</summary>
        public bool IsCopy(Sprite sprite) => sprite != null && produced.Contains(sprite);

        public Sprite Get(Sprite source)
        {
            if (source == null || map.Count == 0 || IsCopy(source))
                return source;
            if (copies.TryGetValue(source, out var copy))
                return copy;
            copy = Recolor(source, map);
            copies[source] = copy;
            produced.Add(copy);
            return copy;
        }

        /// <summary>Kaynağın dokusundaki eşleşen pikselleri değiştirip yeni bir sprite yapar (okunamazsa kaynağı döner).</summary>
        public static Sprite Recolor(Sprite source, IReadOnlyDictionary<Color32, Color32> map)
        {
            var texture = source.texture;
            if (!texture.isReadable)
                return source;
            var pixels = texture.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a == 0)
                    continue;
                var key = new Color32(p.r, p.g, p.b, 255);
                if (map.TryGetValue(key, out var to))
                    pixels[i] = new Color32(to.r, to.g, to.b, p.a);
            }
            var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = texture.name,
            };
            copy.SetPixels32(pixels);
            copy.Apply(false, true);
            var rect = source.rect;
            var pivot = new Vector2(source.pivot.x / rect.width, source.pivot.y / rect.height);
            var sprite = Sprite.Create(copy, rect, pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = source.name;
            return sprite;
        }

        private class Color32Comparer : IEqualityComparer<Color32>
        {
            public bool Equals(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
            public int GetHashCode(Color32 c) => (c.r << 24) | (c.g << 16) | (c.b << 8) | c.a;
        }
    }
}
