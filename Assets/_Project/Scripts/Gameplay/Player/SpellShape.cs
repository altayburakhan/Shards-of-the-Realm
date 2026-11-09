namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>Büyünün atılış biçimi.</summary>
    public enum SpellForm
    {
        /// <summary>Boş çubuk: temel büyü oku.</summary>
        Bolt,
        /// <summary>İleri, Toprak/Kristal/Magma varsa: ağır mermi (kaya, kristal mızrak, lav topu).</summary>
        Boulder,
        /// <summary>İleri, Yıldırım/Fırtına varsa (ağır element yoksa): anlık, delip geçen ışın.</summary>
        Beam,
        /// <summary>İleri, kalanlar (Ateş, Su, Buhar, Zehir, Gök Gürültüsü): kısa koni püskürtme.</summary>
        Spray,
        /// <summary>Çevrene (sağ tık): oyuncunun etrafında dışa iten halka.</summary>
        Ring,
    }

    /// <summary>
    /// Biçim seçimi ve boyutları (saf hesap). Sol tık ileri atar: Toprak/Kristal/Magma varsa ağır mermi, yoksa
    /// Yıldırım/Fırtına varsa ışın, yoksa koni püskürtme. Sağ tık aynı elementleri oyuncunun çevresinde halka yapar. Element sayısı biçimin boyunu, genişliğini
    /// büyütür.
    /// </summary>
    public static class SpellShape
    {
        public const float SprayRange = 2.2f;
        public const float SprayRangePerElement = 0.6f;
        public const float SprayArc = 60f;
        public const float SprayArcPerElement = 15f;
        public const float BeamLength = 6f;
        public const float BeamLengthPerElement = 1.5f;
        public const float BeamWidth = 0.3f;
        public const float BeamWidthPerElement = 0.12f;
        public const float RingRadius = 1.6f;
        public const float RingRadiusPerElement = 0.5f;

        /// <summary>Çubuğa ve tuşa göre biçim (çubuk boşsa ileri temel ok, çevrene hiçbir şey: null).</summary>
        public static SpellForm? For(ElementSpell? spell, bool around)
        {
            if (!spell.HasValue)
                return around ? (SpellForm?)null : SpellForm.Bolt;
            if (around)
                return SpellForm.Ring;
            var s = spell.Value;
            // Prizma: kristal mızrak ışına döner.
            if (s.Has(MagicElement.Prism))
                return SpellForm.Beam;
            if (s.Has(MagicElement.Earth) || s.Has(MagicElement.Crystal) || s.Has(MagicElement.Magma) || s.Has(MagicElement.Obsidian))
                return SpellForm.Boulder;
            if (s.Has(MagicElement.Lightning) || s.Has(MagicElement.Storm) || s.Has(MagicElement.StormCloud))
                return SpellForm.Beam;
            return SpellForm.Spray;
        }

        private static int Extra(ElementSpell spell) => spell.Count > 0 ? spell.Count - 1 : 0;

        public static float SprayLength(ElementSpell spell) => SprayRange + SprayRangePerElement * Extra(spell);
        public static float SprayArcDegrees(ElementSpell spell) => SprayArc + SprayArcPerElement * Extra(spell);
        public static float BeamReach(ElementSpell spell) => (BeamLength + BeamLengthPerElement * Extra(spell)) *
            (spell.Has(MagicElement.Prism) ? 1f + ElementSpell.PrismReachBonus : 1f);
        public static float BeamThickness(ElementSpell spell) => BeamWidth + BeamWidthPerElement * Extra(spell);
        public static float RingReach(ElementSpell spell) => RingRadius + RingRadiusPerElement * Extra(spell);
    }
}
