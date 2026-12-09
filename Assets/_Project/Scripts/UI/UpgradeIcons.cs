using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Can çubuğunun altında alınan yükseltmeler: kenarı kategori renginde küçük kutularda simgeleri (yoksa baş harf), tekrar
    /// alındıysa "×2".
    /// Fare üstüne gelince altta adı ve açıklaması yazar. Renk kategoriden gelir (genel / silah / sınıf).
    /// </summary>
    public class UpgradeIcons : MonoBehaviour
    {
        /// <summary>Kutu (kenar dahil) ve içindeki simge: 32 px simge tam yarı ölçekte (720p'de 1:1 piksel) çizilir.</summary>
        private const float IconSize = 20f;
        private const float IconArt = 16f;
        private const float Gap = 3f;
        private const float TipWidth = 220f;
        private const float TipPadX = 5f;
        private const float TipPadY = 4f;

        public static readonly Color GeneralColor = new Color(0.35f, 0.6f, 0.9f);
        public static readonly Color WeaponColor = new Color(0.9f, 0.45f, 0.3f);
        public static readonly Color ClassColor = new Color(0.65f, 0.45f, 0.9f);

        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private Font font;
        [SerializeField] private RectTransform row;
        [SerializeField] private GameObject tooltip;
        [SerializeField] private Text tooltipText;

        public int IconCount => row != null ? row.childCount : 0;
        public bool IsTooltipShown => tooltip != null && tooltip.activeSelf;

        public static Color ColorFor(UpgradeCategory category)
        {
            switch (category)
            {
                case UpgradeCategory.Weapon: return WeaponColor;
                case UpgradeCategory.Class: return ClassColor;
                default: return GeneralColor;
            }
        }

        /// <summary>Kutunun üstündeki harf: adın ilk harfi (büyük).</summary>
        public static string Initial(string displayName) =>
            string.IsNullOrEmpty(displayName) ? "?" : char.ToUpper(displayName[0], Core.Localization.Loc.Culture).ToString();

        /// <summary>Aynı yükseltmeler tek kutuda: alınış sırasıyla (yükseltme, kaç kez).</summary>
        public static List<(UpgradeDefinition upgrade, int count)> Group(IReadOnlyList<UpgradeDefinition> owned)
        {
            var result = new List<(UpgradeDefinition, int)>();
            foreach (var upgrade in owned)
            {
                if (upgrade == null)
                    continue;
                var index = result.FindIndex(e => e.Item1.id == upgrade.id);
                if (index < 0)
                    result.Add((upgrade, 1));
                else
                    result[index] = (result[index].Item1, result[index].Item2 + 1);
            }
            return result;
        }

        public void Bind(PlayerUpgrades playerUpgrades, Font labelFont)
        {
            if (isActiveAndEnabled && upgrades != null)
                upgrades.UpgradeApplied -= OnApplied;
            upgrades = playerUpgrades;
            font = labelFont;
            Build();
            if (isActiveAndEnabled && upgrades != null)
                upgrades.UpgradeApplied += OnApplied;
            Refresh();
        }

        public void ShowTooltip(UpgradeDefinition upgrade)
        {
            if (tooltip == null || upgrade == null)
                return;
            tooltipText.text = string.IsNullOrEmpty(upgrade.DescriptionAt(1))
                ? TipTitle(upgrade.Name)
                : TipTitle(upgrade.Name) + "\n" + upgrade.DescriptionAt(1);
            tooltipText.supportRichText = true;
            tooltip.SetActive(true);
            FitTooltip();
        }

        private static string TipTitle(string name) => "<color=#ffd966>" + name + "</color>";

        /// <summary>Kutu yazıya göre boylanır (eskiden sabit 30 birimdi; uzun açıklama kutunun altından taşıyordu).</summary>
        private void FitTooltip()
        {
            var tip = (RectTransform)tooltip.transform;
            var textRect = tooltipText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(TipPadX, TipPadY);
            textRect.offsetMax = new Vector2(-TipPadX, -TipPadY);
            tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltipText.verticalOverflow = VerticalWrapMode.Overflow;
            tooltipText.alignment = TextAnchor.UpperLeft;
            // Tek satırlık kısa adlarda kutu daralır; uzun açıklamada TipWidth'te kırılır.
            var oneLine = tooltipText.cachedTextGeneratorForLayout.GetPreferredWidth(tooltipText.text,
                tooltipText.GetGenerationSettings(Vector2.zero)) / tooltipText.pixelsPerUnit;
            var width = Mathf.Min(TipWidth, Mathf.Ceil(oneLine) + TipPadX * 2f + 2f);
            tip.sizeDelta = new Vector2(width, tip.sizeDelta.y);
            var height = tooltipText.cachedTextGeneratorForLayout.GetPreferredHeight(tooltipText.text,
                tooltipText.GetGenerationSettings(new Vector2(width - TipPadX * 2f, 0f))) / tooltipText.pixelsPerUnit;
            tip.sizeDelta = new Vector2(width, Mathf.Ceil(height) + TipPadY * 2f + 2f);
        }

        public void HideTooltip()
        {
            if (tooltip != null)
                tooltip.SetActive(false);
        }

        public void Refresh()
        {
            if (row == null)
                return;
            for (var i = row.childCount - 1; i >= 0; i--)
                DestroyImmediate(row.GetChild(i).gameObject);
            if (upgrades == null)
                return;

            var groups = Group(upgrades.Owned);
            for (var i = 0; i < groups.Count; i++)
                CreateIcon(groups[i].upgrade, groups[i].count, i);
        }

        /// <summary>Bir satırda en çok bu kadar simge, fazlası alt satıra (0: sınırsız; telefonda duraklatma tuşunun yanı dar).</summary>
        public int MaxPerRow
        {
            get => maxPerRow;
            set
            {
                if (maxPerRow == value)
                    return;
                maxPerRow = value;
                Refresh();
            }
        }

        private int maxPerRow;

        private void CreateIcon(UpgradeDefinition upgrade, int count, int index)
        {
            var column = maxPerRow > 0 ? index % maxPerRow : index;
            var line = maxPerRow > 0 ? index / maxPerRow : 0;
            var icon = HudFactory.Rect(row, "Upgrade_" + upgrade.id, new Vector2(0f, 1f),
                new Vector2(column * (IconSize + Gap), -line * (IconSize + Gap)), new Vector2(IconSize, IconSize));
            // Kategori rengi kenarda, içi koyu: simge okunur kalır.
            HudFactory.Fill(icon, "Border", ColorFor(upgrade.category));
            var face = HudFactory.Fill(icon, "Face", HudFactory.Panel, 1f);
            // Fare üstüne gelmeyi yalnızca bu yakalar.
            face.raycastTarget = true;

            // Kartlardaki simge (32 px) tam yarı ölçekte; simgesi yoksa baş harf.
            if (upgrade.icon != null)
                HudFactory.Icon(icon, "Icon", upgrade.icon, Vector2.one * IconArt);
            else
            {
                var letter = HudFactory.Label(icon, "Letter", font, 8, TextAnchor.MiddleCenter, Color.white);
                Stretch(letter.rectTransform);
                letter.text = Initial(upgrade.Name);
            }

            if (count > 1)
            {
                var badge = HudFactory.Label(icon, "Count", font, 8, TextAnchor.LowerRight, new Color(1f, 0.9f, 0.5f));
                var rect = badge.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
                rect.anchoredPosition = new Vector2(3f, -3f);
                rect.sizeDelta = new Vector2(16f, 10f);
                badge.text = count.ToString();
            }

            var hover = face.gameObject.AddComponent<UpgradeIconHover>();
            hover.Bind(this, upgrade);
        }

        private void Build()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            row = HudFactory.Rect(transform, "Icons", new Vector2(0f, 1f), Vector2.zero, new Vector2(240f, IconSize));

            var tip = HudFactory.Rect(transform, "Tooltip", new Vector2(0f, 1f), new Vector2(0f, -(IconSize + 4f)), new Vector2(200f, 30f));
            tooltip = tip.gameObject;
            HudFactory.Frame(tip);
            tooltipText = HudFactory.Label(tip, "Text", font, 8, TextAnchor.MiddleLeft, Color.white);
            tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltipText.lineSpacing = 1.3f;
            var textRect = tooltipText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(5f, 3f);
            textRect.offsetMax = new Vector2(-5f, -3f);
            tooltip.SetActive(false);
        }

        private void OnEnable()
        {
            if (upgrades != null)
                upgrades.UpgradeApplied += OnApplied;
            Refresh();
        }

        private void OnDisable()
        {
            if (upgrades != null)
                upgrades.UpgradeApplied -= OnApplied;
        }

        private void OnApplied(UpgradeDefinition upgrade) => Refresh();

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
