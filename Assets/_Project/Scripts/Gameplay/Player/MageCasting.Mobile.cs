using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Telefonda büyücü (SHA-145; PC'de kapalı): rün tuşları yoktur. Oyuncu bir kombo seçer (Kombo tuşu sırayla
    /// değiştirir); temel okun her atışı kombonun sıradaki elementini çubuğa ekler, çubuk kendiliğinden birleşir
    /// (Ateş + Yıldırım = Gök Gürültüsü...). Büyü tuşu çubuğu atar: kuşatılmışsa çevreye, değilse en yakın düşmana.
    /// Simya açıksa üçlü kombolar da listeye girer.
    /// </summary>
    public partial class MageCasting
    {
        /// <summary>İkili kombolar: çubuğa sırayla eklenen temel elementler.</summary>
        public static readonly MagicElement[][] PairCombos =
        {
            new[] { MagicElement.Fire, MagicElement.Lightning },
            new[] { MagicElement.Fire, MagicElement.Water },
            new[] { MagicElement.Earth, MagicElement.Lightning },
            new[] { MagicElement.Fire, MagicElement.Earth },
            new[] { MagicElement.Water, MagicElement.Lightning },
            new[] { MagicElement.Water, MagicElement.Earth },
        };

        /// <summary>Üçlü kombolar (Simya açıkken): önce ikisi birleşir, üçüncüsü türetilmişle birleşir.</summary>
        public static readonly MagicElement[][] TripleCombos =
        {
            new[] { MagicElement.Water, MagicElement.Earth, MagicElement.Fire },
            new[] { MagicElement.Fire, MagicElement.Water, MagicElement.Lightning },
            new[] { MagicElement.Fire, MagicElement.Earth, MagicElement.Water },
            new[] { MagicElement.Earth, MagicElement.Lightning, MagicElement.Fire },
        };

        /// <summary>Telefonda açık: temel ok kombonun elementini çubuğa ekler.</summary>
        public bool AutoCharge { get; set; }

        private int comboIndex;
        private int comboStep;

        /// <summary>Seçili kombo değişti (HUD).</summary>
        public event System.Action ComboChanged;

        private readonly List<MagicElement[]> combos = new List<MagicElement[]>();

        /// <summary>Kullanılabilir kombolar: ikililer, Simya açıksa üçlüler de.</summary>
        public IReadOnlyList<MagicElement[]> Combos
        {
            get
            {
                combos.Clear();
                combos.AddRange(PairCombos);
                if (queue.AllowTriples)
                    combos.AddRange(TripleCombos);
                return combos;
            }
        }

        /// <summary>Seçili kombo.</summary>
        public IReadOnlyList<MagicElement> CurrentCombo
        {
            get
            {
                var list = Combos;
                return list[Mathf.Abs(comboIndex) % list.Count];
            }
        }

        /// <summary>Seçili kombonun sonucu (çubukta oluşan element; ör. Gök Gürültüsü).</summary>
        public MagicElement ComboResult => ComboResultOf(CurrentCombo, queue.AllowTriples);

        public static MagicElement ComboResultOf(IReadOnlyList<MagicElement> combo, bool allowTriples)
        {
            var result = combo[0];
            for (var i = 1; i < combo.Count; i++)
                result = ElementRecipes.Combine(result, combo[i], allowTriples) ?? combo[i];
            return result;
        }

        /// <summary>Sonraki komboya geçer; sıradaki element baştan başlar (çubuktakiler kalır).</summary>
        public void NextCombo()
        {
            comboIndex = (comboIndex + 1) % Combos.Count;
            comboStep = 0;
            ComboChanged?.Invoke();
        }

        /// <summary>Yalnızca temel ok (çubuğa dokunmaz): telefondaki kendiliğinden atış.</summary>
        public bool TryCastBasic() => Cast(null, false, false, 1f);

        /// <summary>Çubuktaki büyüyü atar (boşsa atmaz): telefondaki Büyü tuşu.</summary>
        public bool TryCastCharged(bool around) => !queue.IsEmpty && TryCast(around);

        /// <summary>Temel ok atıldı: telefonda kombonun sıradaki elementi çubuğa (çubuk doluysa eklenmez).</summary>
        private void FeedCombo()
        {
            if (!AutoCharge || queue.IsFull)
                return;
            var combo = CurrentCombo;
            AddElement(combo[comboStep % combo.Count]);
            comboStep++;
        }
    }
}
