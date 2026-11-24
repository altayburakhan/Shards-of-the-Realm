using System.Collections.Generic;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Giysi takımları (Ekipman_Listesi.txt): her zırhın aynı setten ayakkabısı ve eldiveni. Zırhın takım bonusu ("WearSet...")
    /// ayakkabı ve eldiven de takılıysa, eldivenin ve ayakkabının takım bonusu zırh takılıysa geçerlidir.
    /// Göğüslük'ün kendi giysisi yok: Demir Çizme ve Demir Eldiven'le takım olur.
    /// </summary>
    public static class WearSets
    {
        public readonly struct WearSet
        {
            public readonly string Armor;
            public readonly string Boots;
            public readonly string Gloves;

            public WearSet(string armor, string boots, string gloves)
            {
                Armor = armor;
                Boots = boots;
                Gloves = gloves;
            }
        }

        public static readonly WearSet[] All =
        {
            new WearSet("gambeson", "linen_shoes", "linen_gloves"),
            new WearSet("leather_cuirass", "leather_boots", "leather_gloves"),
            new WearSet("chainmail", "chain_boots", "chain_gloves"),
            new WearSet("studded_leather", "studded_boots", "studded_gloves"),
            new WearSet("ring_mail", "ring_mail_boots", "ring_mail_gloves"),
            new WearSet("scale_mail", "scale_boots", "scale_gauntlets"),
            new WearSet("brigandine", "brigandine_boots", "brigandine_gloves"),
            new WearSet("breastplate", "iron_boots", "iron_gauntlets"),
            new WearSet("plate_armor", "plate_boots", "plate_gauntlets"),
            new WearSet("knight_armor", "knight_boots", "knight_gauntlets"),
            new WearSet("shadow_armor", "shadow_boots", "shadow_gloves"),
            new WearSet("dragonscale_armor", "dragonscale_boots", "dragonscale_gauntlets"),
            new WearSet("crystal_armor", "crystal_boots", "crystal_gauntlets"),
            // Büyücü giysileri (SHA-112; WearEffects.Mage).
            new WearSet("novice_robe", "novice_sandals", "novice_gloves"),
            new WearSet("moonweave_robe", "moonweave_slippers", "moonweave_gloves"),
            new WearSet("starweave_robe", "starweave_boots", "starweave_gloves"),
            new WearSet("voidsilk_robe", "voidsilk_boots", "voidsilk_gloves"),
        };

        private static Dictionary<string, WearSet> byPiece;

        /// <summary>Parçanın (zırh, ayakkabı ya da eldiven kimliği) takımı; yoksa false.</summary>
        public static bool TryFind(string id, out WearSet set)
        {
            if (byPiece == null)
            {
                byPiece = new Dictionary<string, WearSet>();
                foreach (var entry in All)
                {
                    byPiece[entry.Armor] = entry;
                    byPiece[entry.Boots] = entry;
                    byPiece[entry.Gloves] = entry;
                }
            }
            set = default;
            return !string.IsNullOrEmpty(id) && byPiece.TryGetValue(id, out set);
        }

        /// <summary>
        /// Bu parçanın takım bonusu geçerli mi: zırhsa aynı setin ayakkabısı ve eldiveni, eldiven ya da ayakkabıysa aynı
        /// setin zırhı takılı.
        /// </summary>
        public static bool IsActive(string pieceId, string armorId, string bootsId, string glovesId)
        {
            if (!TryFind(pieceId, out var set))
                return false;
            if (pieceId == set.Armor)
                return bootsId == set.Boots && glovesId == set.Gloves;
            return armorId == set.Armor;
        }
    }
}
