using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Çatallanma: asanın ucunda birkaç saniyede bir küçük bir ışık çatalı açılır: tek çizgi üç kola ayrılıp yukarı
    /// yelpazelenir ve söner (ileri atışın çatallanmasının küçük bir yankısı). Asa görünmüyorsa çatal da yok.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const float ForkPeriodSeconds = 1.8f;
        public const float ForkFlashSeconds = 0.35f;
        private static readonly Color ForkColor = new Color(0.75f, 0.9f, 1f);
        private SpriteRenderer staffFork;

        public SpriteRenderer StaffForkRenderer => staffFork;

        private void RefreshFork()
        {
            var on = Has(MasteryVisual.StaffFork) && staff != null;
            if (on && staffFork == null)
                staffFork = MasteryArt.CreateRenderer("MasteryStaffFork", transform, Center, MasteryArt.Fork(pixelsPerUnit), glowMaterial);
            if (staffFork != null)
                staffFork.gameObject.SetActive(on);
        }

        private void TickFork()
        {
            if (staffFork == null || !staffFork.gameObject.activeSelf)
                return;
            var phase = Mathf.Repeat(time, ForkPeriodSeconds);
            var visible = staff.enabled && staff.sprite != null && phase < ForkFlashSeconds;
            staffFork.enabled = visible;
            if (!visible)
                return;
            var k = phase / ForkFlashSeconds;
            // Asanın ucu: görünür sınırların üst ortası (dünya), karaktere göre yerel konuma çevrilir.
            var bounds = staff.bounds;
            var tip = new Vector3(bounds.center.x, bounds.max.y, 0f);
            staffFork.transform.position = tip + new Vector3(0f, 4f / pixelsPerUnit, 0f);
            // Açılır (dikeyde uzar), sonra söner.
            var open = Mathf.Min(1f, k / 0.35f);
            staffFork.transform.localScale = new Vector3(0.6f + 0.4f * open, 0.4f + 0.6f * open, 1f);
            staffFork.color = WithAlpha(ForkColor, k < 0.35f ? 1f : 1f - (k - 0.35f) / 0.65f);
            staffFork.sortingLayerID = staff.sortingLayerID;
            staffFork.sortingOrder = staff.sortingOrder + 1;
        }
    }

    public static partial class MasteryArt
    {
        private static Sprite fork;

        /// <summary>Üç kollu ışık çatalı (9×9): alttan tek sap, ortada üçe ayrılır; uçlar parlak (beyaz).</summary>
        public static Sprite Fork(float ppu)
        {
            if (fork != null)
                return fork;
            string[] rows =
            {
                "#...#...#",
                "+#..#..#+",
                ".+#.#.#+.",
                "..+###+..",
                "...+#+...",
                "....#....",
                "....#....",
                "....+....",
                ".........",
            };
            fork = Pattern(rows, ppu);
            return fork;
        }
    }
}
