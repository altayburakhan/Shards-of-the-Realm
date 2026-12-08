using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Telefonda büyücü (SHA-145/151; PC'de kapalı): rün tuşları yoktur. Temel okun her atışı seçili Element Yolu'nun
    /// sıradaki elementini çubuğa ekler, çubuk kendiliğinden birleşir (Ateş + Yıldırım = Gök Gürültüsü...). Dolunca büyü
    /// kendiliğinden atılır (PlayerInputReader). Yol sandık kartlarıyla seçilir (ElementPaths); koşu Gök Gürültüsü ile başlar.
    /// </summary>
    public partial class MageCasting
    {
        /// <summary>Telefonda açık: temel ok yolun elementini çubuğa ekler.</summary>
        public bool AutoCharge { get; set; }

        private MagicElement[] combo = ElementPaths.DefaultCombo;
        private int comboStep;
        private PlayerUpgrades pathUpgrades;

        /// <summary>Yol değişti (HUD, ipuçları).</summary>
        public event System.Action ComboChanged;

        /// <summary>Seçili yolun dizdiği elementler.</summary>
        public IReadOnlyList<MagicElement> CurrentCombo => combo;

        /// <summary>Seçili yolun sonucu (çubukta oluşan element; ör. Gök Gürültüsü).</summary>
        public MagicElement ComboResult => ComboResultOf(combo, queue.AllowTriples);

        public static MagicElement ComboResultOf(IReadOnlyList<MagicElement> elements, bool allowTriples)
        {
            var result = elements[0];
            for (var i = 1; i < elements.Count; i++)
                result = ElementRecipes.Combine(result, elements[i], allowTriples) ?? elements[i];
            return result;
        }

        /// <summary>Yolu değiştirir; sıradaki element baştan başlar (çubuktakiler kalır).</summary>
        public void SetCombo(IReadOnlyList<MagicElement> elements)
        {
            if (elements == null || elements.Count == 0)
                return;
            combo = new List<MagicElement>(elements).ToArray();
            comboStep = 0;
            ComboChanged?.Invoke();
        }

        private void Start()
        {
            pathUpgrades = GetComponent<PlayerUpgrades>();
            if (pathUpgrades == null)
                return;
            pathUpgrades.UpgradeApplied += OnPathTaken;
            pathUpgrades.UpgradesCleared += OnPathsCleared;
            // Kayıttan devam: alınmış son yol geçerli.
            foreach (var upgrade in pathUpgrades.Owned)
                OnPathTaken(upgrade);
        }

        private void OnDestroy()
        {
            if (pathUpgrades == null)
                return;
            pathUpgrades.UpgradeApplied -= OnPathTaken;
            pathUpgrades.UpgradesCleared -= OnPathsCleared;
        }

        private void OnPathTaken(UpgradeDefinition upgrade)
        {
            var elements = ElementPaths.ComboOf(upgrade);
            if (elements != null)
                SetCombo(elements);
        }

        private void OnPathsCleared() => SetCombo(ElementPaths.DefaultCombo);

        /// <summary>Yalnızca temel ok (çubuğa dokunmaz): telefondaki kendiliğinden atış.</summary>
        public bool TryCastBasic() => Cast(null, false, false, 1f);

        /// <summary>Çubuktaki büyüyü atar (boşsa atmaz).</summary>
        public bool TryCastCharged(bool around) => !queue.IsEmpty && TryCast(around);

        /// <summary>Temel ok atıldı: telefonda yolun sıradaki elementi çubuğa (çubuk doluysa eklenmez).</summary>
        private void FeedCombo()
        {
            if (!AutoCharge || queue.IsFull)
                return;
            AddElement(combo[comboStep % combo.Length]);
            comboStep++;
        }
    }
}
