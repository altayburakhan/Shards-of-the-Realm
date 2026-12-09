using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>Bir gövde karesinde silah elinin (yumruğun) pikselleri.</summary>
    [Serializable]
    public struct HandMask
    {
        public Sprite body;
        [Tooltip("Yumruğun pikselleri: ten ve çevresindeki koyu çizgi (karenin dokusunda, sol alttan; aynalanmamış). " +
                 "Boşsa bu karede yumruk bulunamadı: yalnızca kabza düzeltmesi kullanılır.")]
        public Vector2Int[] pixels;
        [Tooltip("Yumruğun ortası (soketlerle aynı düzlemde: sol üstten, y aşağı; kare aynalanıyorsa aynalanmış görüntüde).")]
        public Vector2 center;
        [Tooltip("Yumruğun arandığı tutma noktası: soket + kurulum anındaki ince ayar kayması (soket düzleminde).")]
        public Vector2 grip;
        [Tooltip("Animasyonun kılıcın önde olduğu bütün karelerinde yumruk bulundu mu? Değilse yumruk kendiliğinden öne " +
                 "çizilmez (bir anda belirmesin); ince ayardaki \"El kabzanın üstünde\" yine de çizdirir.")]
        public bool steady;

        /// <summary>
        /// Kabzayı yumruğun ortasına taşıyan düzeltme (piksel, soket düzleminde). Kurulumdan sonra yapılan ince ayar bunun
        /// üstüne eklenir: kılıç yumruğa göre kayar, maske eskimez.
        /// </summary>
        public Vector2 Correction => center - grip;

        /// <summary>Soket + ince ayar kayması (piksel, ekrana göre +y yukarı) -> soket düzleminde tutma noktası (y aşağı).</summary>
        public static Vector2 GripOf(Vector2 socket, Vector2 tuningOffset) => socket + new Vector2(tuningOffset.x, -tuningOffset.y);
    }

    /// <summary>
    /// Gövde karelerinin el maskeleri (HandMasksBuilder kareleri tarayıp kurar). EquipmentRig kılıç öndeyken gövdenin
    /// yalnızca bu piksellerini kılıcın üstüne bir kez daha çizer: kabza her açıda yumruğun altında kalır.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Hand Masks", fileName = "HandMasks")]
    public class HandMasks : ScriptableObject
    {
        public const string ResourcePath = "HandMasks";

        [SerializeField] private List<HandMask> masks = new List<HandMask>();

        private Dictionary<string, HandMask> lookup;
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static HandMasks current;
        private static bool looked;

        public IReadOnlyList<HandMask> Masks => masks;

        /// <summary>Resources'taki el maskeleri (yoksa null).</summary>
        public static HandMasks Current
        {
            get
            {
                if (!looked)
                {
                    current = Resources.Load<HandMasks>(ResourcePath);
                    looked = true;
                }
                return current;
            }
        }

        public void Set(List<HandMask> handMasks)
        {
            masks = handMasks ?? new List<HandMask>();
            lookup = null;
            sprites.Clear();
        }

        /// <summary>Karenin el maskesi; kare adıyla aranır (görünüme göre boyanmış kopyalar da bulunsun).</summary>
        public bool TryGet(Sprite body, out HandMask mask)
        {
            mask = default;
            if (body == null)
                return false;
            if (lookup == null)
            {
                lookup = new Dictionary<string, HandMask>();
                foreach (var m in masks)
                {
                    if (m.body != null)
                        lookup[m.body.name] = m;
                }
            }
            return lookup.TryGetValue(Core.NameCache.Of(body), out mask);
        }

        /// <summary>
        /// Karenin el maskesi sprite'ı: gövde karesiyle aynı boyut, pivot ve piksel yoğunluğu; yalnızca yumruk dolu.
        /// İlk istekte kurulur, sonra saklanır.
        /// </summary>
        public Sprite MaskSprite(Sprite body)
        {
            // Yumruğu öne çizilmeyen karenin (pikselsiz) yalnızca kabza düzeltmesi vardır.
            if (body == null || !TryGet(body, out var mask) || mask.pixels == null || mask.pixels.Length == 0)
                return null;
            if (sprites.TryGetValue(Core.NameCache.Of(body), out var cached) && cached != null)
                return cached;
            var rect = body.rect;
            var width = Mathf.RoundToInt(rect.width);
            var height = Mathf.RoundToInt(rect.height);
            var texture = new Texture2D(width, height, TextureFormat.Alpha8, false)
                { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Point };
            var clear = new Color32[width * height];
            texture.SetPixels32(clear);
            foreach (var pixel in mask.pixels)
            {
                if (pixel.x >= 0 && pixel.y >= 0 && pixel.x < width && pixel.y < height)
                    texture.SetPixel(pixel.x, pixel.y, Color.white);
            }
            texture.Apply();
            var pivot = new Vector2(body.pivot.x / rect.width, body.pivot.y / rect.height);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, body.pixelsPerUnit);
            sprite.hideFlags = HideFlags.DontSave;
            sprite.name = body.name + "_hand";
            sprites[body.name] = sprite;
            return sprite;
        }
    }
}
