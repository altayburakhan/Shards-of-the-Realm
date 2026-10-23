using System;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>
    /// Oyuncunun karakter yaratma ekranında seçtiği görünüm: saç stili ve saç / göz / ten rengi
    /// (renkler AppearancePalette listelerindeki sıra). Seçim sahne değişse de korunur (Current) ve PlayerPrefs'e yazılır.
    /// </summary>
    [Serializable]
    public class CharacterAppearance
    {
        public const string PrefsKey = "shards.appearance";

        public string hairStyle = AppearancePalette.DefaultHairStyle;
        public int hairColor;
        public int eyeColor;
        public int skinColor;

        private static CharacterAppearance current;

        /// <summary>Şu anki görünüm: ilk istendiğinde kayıttan okunur (yoksa varsayılan).</summary>
        public static CharacterAppearance Current
        {
            get => current ??= Load();
            set => current = value ?? new CharacterAppearance();
        }

        public CharacterAppearance Clone() => (CharacterAppearance)MemberwiseClone();

        /// <summary>Sıraları listelere sığdırır, bilinmeyen saç stilini varsayılana çevirir.</summary>
        public void Validate()
        {
            hairColor = Mathf.Clamp(hairColor, 0, AppearancePalette.HairColors.Length - 1);
            eyeColor = Mathf.Clamp(eyeColor, 0, AppearancePalette.EyeColors.Length - 1);
            skinColor = Mathf.Clamp(skinColor, 0, AppearancePalette.SkinTones.Length - 1);
            if (!AppearancePalette.HasStyle(hairStyle))
                hairStyle = AppearancePalette.DefaultHairStyle;
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static CharacterAppearance Load()
        {
            var appearance = new CharacterAppearance();
            var json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
                JsonUtility.FromJsonOverwrite(json, appearance);
            appearance.Validate();
            return appearance;
        }

        /// <summary>Rastgele bir görünüm.</summary>
        public static CharacterAppearance Random(System.Random random)
        {
            var appearance = new CharacterAppearance();
            var styles = AppearancePalette.HairStyles;
            appearance.hairStyle = styles[random.Next(styles.Length)].Id;
            appearance.hairColor = random.Next(AppearancePalette.HairColors.Length);
            appearance.eyeColor = random.Next(AppearancePalette.EyeColors.Length);
            appearance.skinColor = random.Next(AppearancePalette.SkinTones.Length);
            return appearance;
        }
    }
}
