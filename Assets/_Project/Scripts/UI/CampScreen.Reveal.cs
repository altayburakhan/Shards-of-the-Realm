using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ağaç açıldıkça yukarı doğru görünür (SHA-185). Ön koşulu karşılanmış en yüksek sıraya kadar her şey görünür; onun
    /// bir üstündeki sıra sis içinde boş yuvalardır (ne olduğu belli değil, dokunulmaz); daha yukarısı hiç yoktur. Kaydırma
    /// görünen kısımla sınırlı: alttan açtıkça yukarı kayılır, üstte ne olduğu görülmez. Yeni sıra açılınca yuvaları
    /// sıçrar ve sis bir sıra yukarı çıkar.
    /// </summary>
    public partial class CampScreen
    {
        /// <summary>Açık sıranın üstünde sis içinde görünen sıra sayısı.</summary>
        public const int VeiledRows = 1;
        private static readonly Color VeilFrame = new Color(0.32f, 0.29f, 0.4f, 0.55f);
        private static readonly Color VeilLine = new Color(0.3f, 0.27f, 0.36f, 0.35f);
        private static readonly Color MistColor = new Color(0.1f, 0.07f, 0.16f);

        /// <summary>Sisin koyuluğu: altındaki boş yuvalar seçilir, ne oldukları seçilmez.</summary>
        private const float MistAlpha = 0.7f;
        private int revealedTier = -1;
        private Image mist;

        public int RevealedTier => revealedTier;

        /// <summary>Ön koşulu karşılanmış (alınabilir ya da alınmış) düğümlerin en yüksek sırası.</summary>
        private int OpenTier()
        {
            var tier = 0;
            foreach (var node in nodes)
                if (node.Upgrade.tier > tier && MetaShop.IsUnlocked(node.Upgrade, data))
                    tier = node.Upgrade.tier;
            return tier;
        }

        private bool IsVeiled(MetaUpgradeDefinition upgrade) => upgrade.tier > revealedTier;
        private bool IsHidden(MetaUpgradeDefinition upgrade) => upgrade.tier > revealedTier + VeiledRows;

        /// <summary>Refresh'in sonunda: sıraları gösterir / sisler / gizler, kaydırma sınırını görünen kısma çeker.</summary>
        private void ApplyReveal()
        {
            if (data == null || tree == null)
                return;
            var tier = OpenTier();
            var first = revealedTier < 0;
            var opened = !first && tier > revealedTier;
            var changed = tier != revealedTier;
            revealedTier = tier;

            foreach (var node in nodes)
            {
                var hidden = IsHidden(node.Upgrade);
                node.Rect.gameObject.SetActive(!hidden);
                if (hidden)
                    continue;
                var veiled = IsVeiled(node.Upgrade);
                node.Icon.enabled = !veiled;
                foreach (var pip in node.Pips)
                    pip.enabled = !veiled;
                if (node.Badge != null && veiled)
                    node.Badge.enabled = false;
                if (veiled)
                    node.Frame.color = VeilFrame;
                node.Frame.raycastTarget = !veiled;
                var button = node.Rect.GetComponent<Button>();
                if (button != null)
                    button.interactable = !veiled;
                // Yeni açılan sıranın yuvaları sıçrar.
                if (opened && node.Upgrade.tier == tier)
                    node.PunchedAt = Time.unscaledTime;
            }
            for (var i = 0; i < lines.Count; i++)
            {
                var (line, parent) = lines[i];
                var child = lineChildren[i];
                line.gameObject.SetActive(!IsHidden(child));
                if (IsVeiled(child))
                    line.color = VeilLine;
            }

            if (!changed)
                return;
            PlaceMist();
            var view = tree.parent != null ? tree.parent.GetComponent<SkillTreeView>() : null;
            if (view != null)
                view.SetBounds(Bounds(), first);
        }

        /// <summary>Sisli sıranın üstüne yumuşak bir sis; ağacın tepesine kadar açıldıysa kalkar.</summary>
        private void PlaceMist()
        {
            var veiledTier = revealedTier + 1;
            var any = nodes.Exists(n => n.Upgrade.tier == veiledTier);
            if (!any)
            {
                if (mist != null)
                    mist.gameObject.SetActive(false);
                return;
            }
            if (mist == null)
            {
                mist = HudFactory.Icon(tree, "Mist", MainMenuScreen.SoftGlow, Vector2.zero);
                mist.preserveAspect = false;
                mist.raycastTarget = false;
                mist.color = new Color(MistColor.r, MistColor.g, MistColor.b, MistAlpha);
            }
            mist.gameObject.SetActive(true);
            mist.transform.SetAsLastSibling();
            mist.rectTransform.anchoredPosition = new Vector2(0f, BaseRowY + veiledTier * Row + Row * 0.15f);
            mist.rectTransform.sizeDelta = new Vector2(PairOffset * 2f + NodeExtent * 3.6f, Row * 1.5f);
        }

        /// <summary>Sis yavaşça yoğunlaşıp incelir ve hafifçe yana salınır.</summary>
        private void UpdateMist()
        {
            if (mist == null || !mist.gameObject.activeSelf)
                return;
            var time = Time.unscaledTime;
            mist.color = new Color(MistColor.r, MistColor.g, MistColor.b, MistAlpha + 0.08f * Mathf.Sin(time * 0.7f));
            var position = mist.rectTransform.anchoredPosition;
            position.x = Mathf.Sin(time * 0.25f) * PairOffset * 0.15f;
            mist.rectTransform.anchoredPosition = position;
        }
    }
}
