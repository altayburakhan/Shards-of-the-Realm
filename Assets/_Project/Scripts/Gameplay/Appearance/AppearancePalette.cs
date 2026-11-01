using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>Bir renk seçeneği: kimliği (oyunda gösterilmez) ve tonları (koyudan açığa ya da çizimdeki tonlarla aynı sırada).</summary>
    public readonly struct ColorOption
    {
        public readonly string Name;
        public readonly Color32[] Tones;

        public ColorOption(string name, params string[] hex)
        {
            Name = name;
            Tones = new Color32[hex.Length];
            for (var i = 0; i < hex.Length; i++)
                Tones[i] = AppearancePalette.Hex(hex[i]);
        }

        /// <summary>Seçim kutusunda gösterilen ton (ortadaki).</summary>
        public Color32 Swatch => Tones[Tones.Length / 2];
    }

    public readonly struct HairStyle
    {
        public readonly string Id;
        /// <summary>Adın tr.txt anahtarı.</summary>
        public readonly string NameKey;

        public string Name => Loc.Get(NameKey);

        public HairStyle(string id, string nameKey)
        {
            Id = id;
            NameKey = nameKey;
        }
    }

    /// <summary>
    /// Karakter görünümünün renkleri. Gövde kareleri sabit paletle çizildi (Tools/character_pipeline/eyefix.py): ten ve göz
    /// tonları SkinBase / EyeBase'teki renklerdir, seçilen tonla değiştirilir. Saç katmanları gri tonlarla kodlanır
    /// (HairBase, koyudan açığa; dış çizgi gövdenin koyu çizgisiyle aynı kalır) ve seçilen saç rengine boyanır.
    /// </summary>
    public static class AppearancePalette
    {
        public const string BaldStyle = "bald";
        public const string DefaultHairStyle = "messy";

        /// <summary>Gövdedeki ten tonları: en açık, açık, gölge, koyu gölge, dudak/kulak içi.</summary>
        public static readonly Color32[] SkinBase = Tones("#fbe0c8", "#f2b994", "#d98b6c", "#a85a4a", "#c9734f");
        /// <summary>Gövdedeki göz bebeği tonları: açık, koyu.</summary>
        public static readonly Color32[] EyeBase = Tones("#5b8fd1", "#2f4f86");
        /// <summary>Saç katmanındaki gri tonlar, koyudan açığa.</summary>
        public static readonly Color32[] HairBase = Tones("#404040", "#707070", "#a0a0a0", "#d0d0d0");

        public static readonly ColorOption[] SkinTones =
        {
            new ColorOption("light", "#fbe0c8", "#f2b994", "#d98b6c", "#a85a4a", "#c9734f"),
            new ColorOption("pale", "#fff1e6", "#f6d4c0", "#e0aa92", "#b0716a", "#d08a76"),
            new ColorOption("wheat", "#f3cfa6", "#dfa877", "#bd8052", "#8c5238", "#a8643e"),
            new ColorOption("tan", "#dcae84", "#bf8a5e", "#9a6541", "#6c412c", "#814c30"),
            new ColorOption("dark", "#b4825f", "#946446", "#734832", "#4d2e22", "#633a28"),
            new ColorOption("ebony", "#8c6046", "#6e4633", "#523224", "#36201a", "#46281e"),
        };

        public static readonly ColorOption[] EyeColors =
        {
            new ColorOption("blue", "#5b8fd1", "#2f4f86"),
            new ColorOption("green", "#62b86a", "#2e6e3a"),
            new ColorOption("brown", "#a8743c", "#5e3a1e"),
            new ColorOption("grey", "#a9b5c4", "#56627a"),
            new ColorOption("amber", "#e3a83a", "#94600f"),
            new ColorOption("purple", "#a27ad8", "#57388c"),
        };

        public static readonly ColorOption[] HairColors =
        {
            new ColorOption("brown", "#3e2618", "#6b4129", "#93603c", "#b8875a"),
            new ColorOption("black", "#16131c", "#2b2733", "#45404f", "#69637a"),
            new ColorOption("blonde", "#8a5a1e", "#c48e34", "#e8c062", "#f7e3a2"),
            new ColorOption("red", "#5e1e12", "#9a3a1c", "#cc5e2a", "#ec9252"),
            new ColorOption("auburn", "#5a3e26", "#87613c", "#ab875a", "#cfb184"),
            new ColorOption("silver", "#5d6170", "#8d93a3", "#bcc2cf", "#e7eaf0"),
            new ColorOption("blue", "#1c2a5c", "#2e4c96", "#4d7cd0", "#86b2ee"),
            new ColorOption("pink", "#6a2446", "#a8416e", "#d8709a", "#f2a8c6"),
        };

        public static readonly HairStyle[] HairStyles =
        {
            new HairStyle("messy", Loc.Key("hair.messy")),
            new HairStyle("topknot", Loc.Key("hair.topknot")),
            new HairStyle("long", Loc.Key("hair.long")),
            new HairStyle("ponytail", Loc.Key("hair.ponytail")),
            new HairStyle(BaldStyle, Loc.Key("hair.bald")),
        };

        public static bool HasStyle(string id)
        {
            foreach (var style in HairStyles)
            {
                if (style.Id == id)
                    return true;
            }
            return false;
        }

        public static string StyleName(string id)
        {
            foreach (var style in HairStyles)
            {
                if (style.Id == id)
                    return style.Name;
            }
            return id;
        }

        /// <summary>Gövde için değiştirilecek renk çiftleri: ten ve göz tonları seçilenlere.</summary>
        public static void BodySwaps(CharacterAppearance appearance, List<Color32> from, List<Color32> to)
        {
            from.Clear();
            to.Clear();
            Add(SkinBase, SkinTones[Clamp(appearance.skinColor, SkinTones.Length)].Tones, from, to);
            Add(EyeBase, EyeColors[Clamp(appearance.eyeColor, EyeColors.Length)].Tones, from, to);
        }

        /// <summary>Saç katmanı için değiştirilecek renk çiftleri: gri tonlar seçilen saç rengine.</summary>
        public static void HairSwaps(CharacterAppearance appearance, List<Color32> from, List<Color32> to)
        {
            from.Clear();
            to.Clear();
            Add(HairBase, HairColors[Clamp(appearance.hairColor, HairColors.Length)].Tones, from, to);
        }

        public static Color32 Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }

        private static Color32[] Tones(params string[] hex)
        {
            var tones = new Color32[hex.Length];
            for (var i = 0; i < hex.Length; i++)
                tones[i] = Hex(hex[i]);
            return tones;
        }

        private static void Add(Color32[] source, Color32[] target, List<Color32> from, List<Color32> to)
        {
            for (var i = 0; i < source.Length && i < target.Length; i++)
            {
                from.Add(source[i]);
                to.Add(target[i]);
            }
        }

        private static int Clamp(int index, int count) => Mathf.Clamp(index, 0, count - 1);
    }
}
