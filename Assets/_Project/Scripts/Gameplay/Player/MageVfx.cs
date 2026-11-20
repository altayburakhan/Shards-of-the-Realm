using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün görselleri (PixelLab): Resources/Effects/Mage altındaki element simgeleri (icon_ateş...: HUD çubuğu, düşman
    /// başındaki iz, türetme ve tepkime anı), element mermileri (bolt_su...: Ateş mermisi Anka ateş topunun kareleri) ve
    /// renksiz dalga kareleri (wave_ buz dalgasından, sound_ ses dalgasından; oyunda elementin rengine boyanır). Diğer
    /// kareler eşya efektlerinden (EquipmentEffects) gelir. Kareler yoksa çağıranlar eski kodla çizilen görsele düşer.
    /// </summary>
    public static class MageVfx
    {
        public const string Folder = "Effects/Mage";
        public const int SortingOrder = EquipmentVfx.SortingOrder;

        private static readonly Sprite[] icons = new Sprite[ElementRecipes.ElementCount];
        private static readonly Sprite[] bolts = new Sprite[ElementRecipes.ElementCount];
        private static Dictionary<string, Sprite> loaded;
        private static Sprite[] waveFrames;
        private static Sprite[] soundFrames;
        private static readonly Dictionary<string, Sprite[]> sequences = new Dictionary<string, Sprite[]>();

        private static string FileName(MagicElement element) => element.ToString().ToLowerInvariant();

        private static Sprite Find(string name)
        {
            if (loaded == null)
            {
                loaded = new Dictionary<string, Sprite>();
                foreach (var sprite in Resources.LoadAll<Sprite>(Folder))
                    loaded[sprite.name] = sprite;
            }
            return loaded.TryGetValue(name, out var found) ? found : null;
        }

        /// <summary>Elementin simgesi (yoksa null).</summary>
        public static Sprite Icon(MagicElement element)
        {
            var i = (int)element;
            return icons[i] != null ? icons[i] : icons[i] = Find("icon_" + FileName(element));
        }

        /// <summary>Elementin mermisi, sağa bakar (Ateş'te ve yoksa null).</summary>
        public static Sprite Bolt(MagicElement element)
        {
            var i = (int)element;
            return bolts[i] != null ? bolts[i] : bolts[i] = Find("bolt_" + FileName(element));
        }

        /// <summary>Renksiz koni dalgası (boyanır).</summary>
        public static Sprite[] WaveFrames => waveFrames ??= Sequence("wave");

        /// <summary>Renksiz ses dalgası (boyanır).</summary>
        public static Sprite[] SoundFrames => soundFrames ??= Sequence("sound");

        // Türetilmiş elementlerin kendi efektleri (SHA-92, PixelLab VFX; Tools/equipment_fx/import_vfx.py ile ayrılır).
        // Konilerde ve ışınlarda çapa (başlangıç) tuval ortasında, efekt sağa uzanır; ötekilerde çapa vuruş noktası.
        public const string SteamSpray = "steam_spray";
        public const string PoisonSpray = "poison_spray";
        public const string RotFlameSpray = "rotflame_spray";
        public const string StormBeam = "storm_beam";
        public const string PrismBeam = "prism_beam";
        public const string StormCloudStrike = "stormcloud_strike";
        public const string StormHit = "storm_hit";
        public const string MagmaBurst = "magma_burst";
        public const string ObsidianShatter = "obsidian_shatter";

        /// <summary>Adı verilen kare dizisi (prefix_0, prefix_1 ...; yoksa boş).</summary>
        public static Sprite[] Frames(string prefix)
        {
            if (!sequences.TryGetValue(prefix, out var frames))
                sequences[prefix] = frames = Sequence(prefix);
            return frames;
        }

        private static Sprite[] Sequence(string prefix)
        {
            var frames = new List<Sprite>();
            for (var i = 0; ; i++)
            {
                var sprite = Find(prefix + "_" + i);
                if (sprite == null)
                    break;
                frames.Add(sprite);
            }
            return frames.ToArray();
        }

        /// <summary>Karelerin ölçek 1'deki yarı genişliği (birim; çapa ortada).</summary>
        public static float HalfWidth(Sprite[] frames) =>
            frames != null && frames.Length > 0 ? Mathf.Max(0.01f, frames[0].bounds.extents.x) : 1f;

        /// <summary>
        /// Kareleri bir kez seconds içinde oynatır (oyunda; yoksa null). scale yerel ölçek, tint boya (beyaz = olduğu gibi).
        /// </summary>
        public static EffectFlipbook Play(Sprite[] frames, Vector2 at, float angle, Vector2 scale, Color tint, float seconds,
            Material material, int sortingOrder = SortingOrder)
        {
            if (!Application.isPlaying || frames == null || frames.Length == 0)
                return null;
            var flipbook = EffectFlipbook.Play(frames, at, angle, frames.Length / Mathf.Max(0.05f, seconds), material,
                sortingOrder);
            if (flipbook == null)
                return null;
            flipbook.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            flipbook.GetComponent<SpriteRenderer>().color = tint;
            return flipbook;
        }

        /// <summary>Kareleri parent'ın üstünde seconds boyunca döngüyle oynatır (ör. yanan zemin).</summary>
        public static EffectFlipbook Loop(Sprite[] frames, Transform parent, float fps, float seconds, float worldScale,
            Color tint, Material material, int sortingOrder)
        {
            if (!Application.isPlaying || frames == null || frames.Length == 0)
                return null;
            var flipbook = EffectFlipbook.PlayLoop(frames, parent, fps, seconds, material, sortingOrder);
            if (flipbook == null)
                return null;
            var parentScale = Mathf.Max(0.01f, parent.lossyScale.x);
            flipbook.transform.localScale = Vector3.one * (worldScale / parentScale);
            flipbook.GetComponent<SpriteRenderer>().color = tint;
            return flipbook;
        }
    }
}
