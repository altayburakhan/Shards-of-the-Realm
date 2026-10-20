using System.Collections.Generic;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// HUD panelinin solunda envanterdeki parşömenler (zeminsiz, panelin ahşabı üstünde): her tür kendi renginde bir
    /// parşömen ikonu ve "×2".
    /// Parşömen alınınca o ikon kısa bir "pop" yapar; hiç yoksa soluk görünür. Fare üstüne gelince parşömenin adı ve
    /// etkisi yazar.
    /// </summary>
    public class ScrollCounter : MonoBehaviour, IHudTipSource
    {
        // İkon (16) + "×2" (8 px font, 16) + boşluk.
        private const float CellWidth = 36f;
        private const float CellHeight = 16f;
        private const float IconSize = 16f;
        private const float PopSeconds = 0.25f;
        private const float PopScale = 1.5f;
        private const float EmptyAlpha = 0.35f;

        [SerializeField] private DungeonRun run;
        [SerializeField] private List<ScrollDefinition> types = new List<ScrollDefinition>();
        [SerializeField] private Image[] icons = new Image[0];
        [SerializeField] private Text[] counts = new Text[0];

        private int[] lastCounts = new int[0];
        private float[] popUntil = new float[0];

        public int TypeCount => types.Count;

        public string CountText(int index) => counts[index].text;

        public static string FormatCount(int count) => "×" + count;

        public void Bind(DungeonRun dungeonRun, IEnumerable<ScrollDefinition> scrollTypes, Font font, Sprite scrollSprite,
            HudTooltip tooltip = null)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            run = dungeonRun;
            types = new List<ScrollDefinition>(scrollTypes);
            Build(font, scrollSprite, tooltip);
            if (isActiveAndEnabled)
                Subscribe();
            Refresh();
        }

        /// <summary>Sayıları envanterden yeniden okur (artan türler pop yapar).</summary>
        public void Refresh()
        {
            EnsureState();
            for (var i = 0; i < types.Count && i < counts.Length; i++)
            {
                var count = run != null && types[i] != null ? run.Inventory.CountOf(types[i]) : 0;
                counts[i].text = FormatCount(count);
                var color = icons[i].color;
                color.a = count > 0 ? 1f : EmptyAlpha;
                icons[i].color = color;
                counts[i].color = count > 0 ? Color.white : new Color(1f, 1f, 1f, EmptyAlpha);

                if (Application.isPlaying && count > lastCounts[i])
                    popUntil[i] = Time.unscaledTime + PopSeconds;
                lastCounts[i] = count;
            }
        }

        /// <summary>Parşömenin adı ve etkisi.</summary>
        public string TipFor(int index) =>
            index >= 0 && index < types.Count && types[index] != null
                ? HudTooltip.Format(types[index].displayName, types[index].description)
                : string.Empty;

        private void Build(Font font, Sprite scrollSprite, HudTooltip tooltip)
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            icons = new Image[types.Count];
            counts = new Text[types.Count];
            for (var i = 0; i < types.Count; i++)
            {
                // 2 sütunlu ızgara, sol üstten başlar.
                var column = i % 2;
                var row = i / 2;
                var cell = HudFactory.Rect(transform, "Scroll_" + (types[i] != null ? types[i].id : i.ToString()),
                    new Vector2(0f, 1f), new Vector2(column * CellWidth, -row * CellHeight), new Vector2(CellWidth, CellHeight));

                icons[i] = HudFactory.Icon(cell, "Icon", scrollSprite, new Vector2(IconSize, IconSize));
                var iconRect = icons[i].rectTransform;
                iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                icons[i].color = types[i] != null ? ScrollPalette.For(types[i].id) : Color.white;
                icons[i].raycastTarget = true;
                cell.gameObject.AddComponent<HudHoverTip>().Bind(tooltip, this, i);

                counts[i] = HudFactory.Label(cell, "Count", font, 8, TextAnchor.MiddleLeft, Color.white);
                var countRect = counts[i].rectTransform;
                countRect.anchorMin = countRect.anchorMax = countRect.pivot = new Vector2(0f, 0.5f);
                countRect.anchoredPosition = new Vector2(IconSize + 1f, 0f);
                countRect.sizeDelta = new Vector2(CellWidth - IconSize - 1f, CellHeight);
            }

            var rows = (types.Count + 1) / 2;
            ((RectTransform)transform).sizeDelta = new Vector2(2 * CellWidth, rows * CellHeight);
            lastCounts = new int[0];
        }

        private void EnsureState()
        {
            if (lastCounts.Length == types.Count)
                return;
            lastCounts = new int[types.Count];
            popUntil = new float[types.Count];
        }

        private void Update()
        {
            EnsureState();
            for (var i = 0; i < icons.Length && i < popUntil.Length; i++)
            {
                var left = popUntil[i] - Time.unscaledTime;
                var scale = left > 0f ? Mathf.Lerp(1f, PopScale, left / PopSeconds) : 1f;
                icons[i].rectTransform.localScale = Vector3.one * scale;
            }
        }

        private void OnEnable()
        {
            Subscribe();
            // Sahne açılınca pop yapmasın: mevcut sayıları "görülmüş" say.
            EnsureState();
            for (var i = 0; i < types.Count && run != null; i++)
                lastCounts[i] = types[i] != null ? run.Inventory.CountOf(types[i]) : 0;
            Refresh();
        }

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (run != null)
                run.Inventory.Changed += Refresh;
        }

        private void Unsubscribe()
        {
            if (run != null)
                run.Inventory.Changed -= Refresh;
        }
    }
}
