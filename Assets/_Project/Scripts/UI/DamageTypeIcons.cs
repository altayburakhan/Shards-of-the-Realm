using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Hasar tiplerinin simgeleri (SHA-232): elementler büyücünün simgeleri, kan zanaat malzemesinin damlası; fiziksel
    /// (çelik kılıç), ses (dalga) ve çürüme (kafatası) Resources/UI/DamageTypes'ta.
    /// </summary>
    public static class DamageTypeIcons
    {
        private static readonly Sprite[] Cache = new Sprite[System.Enum.GetValues(typeof(DamageType)).Length];

        public static string Path(DamageType type)
        {
            switch (type)
            {
                case DamageType.Physical: return "UI/DamageTypes/physical";
                case DamageType.Fire: return "Effects/Mage/icon_fire";
                case DamageType.Water: return "Effects/Mage/icon_water";
                case DamageType.Lightning: return "Effects/Mage/icon_lightning";
                case DamageType.Sound: return "UI/DamageTypes/sound";
                case DamageType.Rot: return "UI/DamageTypes/rot";
                case DamageType.Poison: return "Effects/Mage/icon_poison";
                case DamageType.Blood: return "Materials/blood_drop";
                case DamageType.Earth: return "Effects/Mage/icon_earth";
                default: return null;
            }
        }

        public static Sprite Icon(DamageType type)
        {
            var i = (int)type;
            if (i < 0 || i >= Cache.Length)
                return null;
            if (Cache[i] == null)
            {
                var path = Path(type);
                if (path != null)
                    Cache[i] = Resources.Load<Sprite>(path);
            }
            return Cache[i];
        }
    }
}
