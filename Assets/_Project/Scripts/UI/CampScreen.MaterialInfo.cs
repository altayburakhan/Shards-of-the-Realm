using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Malzeme kartı (SHA-253): Malzeme Rafında bir malzemeye dokununca nereden geldiği resimlerle açılır. Her bölüm bir
    /// başlık ve olasılık, altında düşmanların / bossların / eritilecek eşyaların resimleri. Kartın dışına dokununca kapanır.
    /// </summary>
    public partial class CampScreen
    {
        private RectTransform materialInfo;
        /// <summary>Malzeme kartının ekran yüksekliğine göre en büyük payı; içerik uzunsa kart içinde kaydırılır.</summary>
        private const float InfoMaxScreenShare = 0.85f;

        private readonly struct InfoSizes
        {
            public readonly float Width, Pad, PadY, Thumb, Gap;
            public readonly int Title, Heading;

            public InfoSizes(bool mobile, float mobileWidth)
            {
                // Telefonda kart çizimi (camp_card) kullanılır: kenarı kalın, iç boşluk ona göre.
                Width = mobile ? mobileWidth : 560f;
                Pad = mobile ? 56f : 26f;
                PadY = mobile ? 60f : 26f;
                Thumb = mobile ? 62f : 46f;
                Gap = mobile ? 8f : 6f;
                Title = mobile ? 26 : 20;
                Heading = mobile ? 19 : 15;
            }
        }

        /// <summary>Raf hücresine dokunulunca kartı açar.</summary>
        private void MakeMaterialCellTappable(RectTransform cell, Image graphic, CraftMaterial material)
        {
            graphic.raycastTarget = true;
            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Play(SfxId.UiClick);
                ShowMaterialInfo(material);
            });
        }

        public void HideMaterialInfo()
        {
            if (materialInfo != null)
                Destroy(materialInfo.gameObject);
            materialInfo = null;
        }

        private void ShowMaterialInfo(CraftMaterial material)
        {
            HideMaterialInfo();
            if (smithyRoot == null)
                return;
            var cardArt = portrait ? Art(PortraitArt + "camp_card") : null;
            var size = new InfoSizes(portrait, cardArt != null ? cardArt.rect.width * CardScale : 720f);
            materialInfo = HudFactory.Rect(smithyRoot, "MaterialInfo", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(materialInfo);
            var dim = HudFactory.Fill(materialInfo, "Dim", new Color(0f, 0f, 0f, 0.55f));
            dim.raycastTarget = true;
            var close = dim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(HideMaterialInfo);

            // Önce içerik (yükseklik ona göre), sonra panel arkasına çerçeve.
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            var y = -size.PadY;
            var inner = size.Width - size.Pad * 2f;

            // Başlık: simge, ad (mühür / nişansa altında "yalnız ... ile"), sağda eldeki miktarlar.
            // Mühür ve nişan yalnız o sınıf / alt sınıfla oynarken düşer: bölümlerde değil, burada bir kez yazılır.
            var restriction = SubclassNote(MaterialSources.SubclassOf(material)) ?? ClassNote(MaterialSources.ClassOf(material));
            var iconSize = size.Title * 2f;
            var titleHeight = size.Title * 1.4f;
            var subHeight = restriction != null ? size.Heading * 1.4f : 0f;
            var headerHeight = Mathf.Max(iconSize, titleHeight + subHeight);
            var icon = HudFactory.Icon(content, "Icon", CraftMaterials.Icon(material), Vector2.one * iconSize);
            PlaceTopLeft(icon.rectTransform, size.Pad, y - (headerHeight - iconSize) * 0.5f);
            var titleX = size.Pad + iconSize + size.Gap * 2f;
            var titleWidth = size.Pad + inner - titleX;
            var textTop = y - (headerHeight - titleHeight - subHeight) * 0.5f;
            var title = HudFactory.Label(content, "Title", font, size.Title, TextAnchor.MiddleLeft, GoldText);
            title.text = CraftMaterials.Name(material);
            PlaceTopLeft(title.rectTransform, titleX, textTop, titleWidth, titleHeight);
            if (restriction != null)
            {
                var sub = HudFactory.Label(content, "Restriction", font, size.Heading, TextAnchor.MiddleLeft, SmithyMuted);
                sub.text = restriction;
                PlaceTopLeft(sub.rectTransform, titleX, textTop - titleHeight, titleWidth, subHeight);
            }
            var owned = HudFactory.Label(content, "Owned", font, size.Heading, TextAnchor.MiddleRight, Color.white);
            owned.supportRichText = true;
            var key = CraftMaterials.Key(material);
            owned.text = data != null && data.MaterialTotal(key) > 0 ? CountsText(data, key) : "<color=#6b625a>0</color>";
            PlaceTopLeft(owned.rectTransform, size.Pad + inner * 0.5f, y, inner * 0.5f, headerHeight);
            y -= headerHeight + size.Gap * 3f;
            y = TierUpgradeRows(content, material, size, y, inner, owned);

            var family = MaterialSources.FamilyEnemies(material);
            var sections = 0;
            void Section(string heading, string note, string chance, List<Sprite> pictures)
            {
                y -= sections > 0 ? size.Gap * 2f : 0f;
                PlaceTopLeft(HudFactory.Fill(content, "Rule", new Color(1f, 0.83f, 0.35f, 0.18f)).rectTransform,
                    size.Pad, y, inner, 2f);
                y -= size.Gap * 1.5f;
                var head = HudFactory.Label(content, "Heading", font, size.Heading, TextAnchor.MiddleLeft, SmithyInk);
                head.supportRichText = true;
                head.text = string.IsNullOrEmpty(note) ? heading : heading + "  <color=#9a8f86>" + note + "</color>";
                PlaceTopLeft(head.rectTransform, size.Pad, y, inner * 0.75f, size.Heading * 1.4f);
                var odds = HudFactory.Label(content, "Chance", font, size.Heading, TextAnchor.MiddleRight, GoldText);
                odds.text = chance;
                PlaceTopLeft(odds.rectTransform, size.Pad + inner * 0.5f, y, inner * 0.5f, size.Heading * 1.4f);
                y -= size.Heading * 1.4f + size.Gap;
                if (pictures != null && pictures.Count > 0)
                    y = Thumbnails(content, pictures, size, y, inner);
                sections++;
            }

            // Sıradan düşmanlar: kendi türünün malzemesi, Ruh Özü ve sınıf mührü.
            var sealClass = MaterialSources.ClassOf(material);
            var (min, max) = MaterialSources.NormalChanceRange(material, sealClass ?? PlayerClasses.Selected);
            if (family.Count > 0)
                Section(Loc.Get("material_info.enemies"), null, ChanceText(min, max), Pictures(family));
            else if (max > 0f)
                Section(Loc.Get("material_info.any_enemy"), null, ChanceText(min, max), null);

            // Elitler.
            var eliteChance = MaterialSources.EliteChance(material);
            if (eliteChance > 0f)
            {
                var element = MaterialSources.EliteElementOf(material);
                var pictures = new List<Sprite>();
                var elementIcon = element != EliteElement.None ? DamageTypeIcons.Icon(EliteDamageType(element)) : null;
                if (elementIcon != null)
                    pictures.Add(elementIcon);
                else if (family.Count > 0)
                    pictures = Pictures(family);
                else
                    pictures = Pictures(MaterialSources.EliteOnlyEnemies(material));
                var note = element != EliteElement.None ? Loc.Get("material_info.elite." + element.ToString().ToLowerInvariant())
                    : null;
                Section(Loc.Get("material_info.elites"), note, Loc.PercentText(eliteChance), pictures);
            }

            // Bosslar.
            if (MaterialSources.FromBoss(material))
            {
                var pictures = new List<Sprite>();
                var index = BestiaryIndex.Current;
                if (index != null)
                    foreach (var boss in index.bosses)
                        if (boss != null && boss.portrait != null)
                            pictures.Add(boss.portrait);
                Section(Loc.Get("material_info.bosses"), null, Loc.Get("material_info.sure"), pictures);
            }

            // Eritme.
            var melt = MaterialSources.MeltItems(material);
            if (melt.Count > 0)
            {
                var pictures = new List<Sprite>();
                foreach (var item in melt)
                {
                    var picture = EquipmentPickup.IconOf(item);
                    if (picture != null)
                        pictures.Add(picture);
                }
                Section(Loc.Get("material_info.melt"), null, Loc.Get("material_info.sure"), pictures);
            }

            var contentHeight = -y + size.PadY;
            // Kart ekranın en çok %85'i kadar uzar; fazlası kartın içinde kaydırılır (SHA-264).
            var maxHeight = smithyRoot.rect.height > 1f ? smithyRoot.rect.height * InfoMaxScreenShare : contentHeight;
            var height = Mathf.Min(contentHeight, maxHeight);
            RectTransform panel;
            if (cardArt != null)
            {
                panel = HudFactory.Rect(materialInfo, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.Width, height));
                var tiled = Sprite.Create(cardArt.texture, cardArt.textureRect, new Vector2(0.5f, 0.5f), cardArt.pixelsPerUnit, 0,
                    SpriteMeshType.FullRect, CardBorder);
                tiled.name = cardArt.name + "_tiled";
                HudFactory.Sliced(panel, "Face", tiled, true, CardScale).raycastTarget = true;
            }
            else
            {
                panel = SmithyPanel(materialInfo, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.Width, height));
            }
            // Maskeli pencere çerçevenin kalın kenarını örtmesin diye yarım iç boşluk kadar içeride.
            var inset = size.PadY * 0.5f;
            var view = HudFactory.Rect(panel, "View", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(view);
            view.offsetMin = new Vector2(0f, inset);
            view.offsetMax = new Vector2(0f, -inset);
            view.gameObject.AddComponent<RectMask2D>();
            HudFactory.Fill(view, "Catch", Color.clear).raycastTarget = true;
            content.SetParent(view, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0f, 1f);
            content.anchoredPosition = new Vector2(0f, inset);
            content.sizeDelta = new Vector2(size.Width, contentHeight);
            if (contentHeight > height + 0.5f)
            {
                // Kaydırınca içeriğin üst/alt boşluğu da görünsün: pencere yüksekliği + iki inset kadar kayar.
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = new Vector2(size.Width, contentHeight - inset);
                var scroll = view.gameObject.AddComponent<ScrollRect>();
                scroll.content = content;
                scroll.viewport = view;
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 20f;
            }
            materialInfo.SetAsLastSibling();
        }

        /// <summary>
        /// Tier yükseltme (SHA-102): her tier için "■10 → ■1" satırı ve Yükselt levhası; 10 tane yoksa levha soğuk demir.
        /// Basılı tutunca tekrarlar (HoldRepeat). Kartın başlığındaki miktarlar ve raf hemen yenilenir.
        /// </summary>
        private float TierUpgradeRows(RectTransform parent, CraftMaterial material, InfoSizes size, float y, float inner, Text owned)
        {
            var key = CraftMaterials.Key(material);
            var cost = CraftMaterials.UpgradeCost;
            var rowHeight = Mathf.Round(size.Heading * 2.4f);
            var buttonWidth = Mathf.Round(inner * 0.36f);
            var rows = new List<(int tier, Button button, Text label)>();

            void Refresh()
            {
                foreach (var (tier, button, label) in rows)
                {
                    var enough = data != null && data.MaterialCount(key, tier) >= cost;
                    button.interactable = enough;
                    label.color = enough ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                }
                owned.text = data != null && data.MaterialTotal(key) > 0 ? CountsText(data, key) : "<color=#6b625a>0</color>";
            }

            bool Upgrade(int tier)
            {
                data ??= ProgressStore.LoadSettled();
                if (!data.UpgradeMaterial(key, tier, cost))
                {
                    SfxPlayer.Play(SfxId.UiError);
                    return false;
                }
                ProgressStore.Save(data);
                SfxPlayer.Play(SfxId.Purchase, 0.6f);
                Refresh();
                OpenMaterials();
                return data.MaterialCount(key, tier) >= cost;
            }

            PlaceTopLeft(HudFactory.Fill(parent, "UpgradeRule", new Color(1f, 0.83f, 0.35f, 0.18f)).rectTransform,
                size.Pad, y, inner, 2f);
            y -= size.Gap * 1.5f;
            for (var t = 0; t < (int)EquipmentTier.Orange; t++)
            {
                var tier = t;
                var label = HudFactory.Label(parent, "UpgradeCost" + tier, font, size.Heading + 2, TextAnchor.MiddleLeft, Color.white);
                label.supportRichText = true;
                label.text = EquipmentTiers.Colored("■" + Loc.Number(cost), (EquipmentTier)tier) + "   →   " +
                    EquipmentTiers.Colored("■" + Loc.Number(1), (EquipmentTier)(tier + 1));
                PlaceTopLeft(label.rectTransform, size.Pad, y, inner - buttonWidth, rowHeight);
                var button = ForgedButton(parent, "Upgrade" + tier, Loc.Get("material_info.upgrade"), size.Heading,
                    new Vector2(0f, 1f), Vector2.zero, new Vector2(buttonWidth, rowHeight - size.Gap), null, false);
                PlaceTopLeft((RectTransform)button.transform, size.Pad + inner - buttonWidth, y - size.Gap * 0.5f,
                    buttonWidth, rowHeight - size.Gap);
                var hold = button.gameObject.AddComponent<HoldRepeat>();
                hold.Step = () => Upgrade(tier);
                button.onClick.AddListener(() =>
                {
                    if (!hold.SwallowClick())
                        Upgrade(tier);
                });
                rows.Add((tier, button, label));
                y -= rowHeight;
            }
            Refresh();
            return y - size.Gap * 2f;
        }

        /// <summary>Resimler satır satır (en fazla iki satır; sığmayanlar "+n").</summary>
        private float Thumbnails(RectTransform parent, List<Sprite> pictures, InfoSizes size, float y, float inner)
        {
            var step = size.Thumb + size.Gap;
            var columns = Mathf.Max(1, Mathf.FloorToInt((inner + size.Gap) / step));
            var capacity = columns * 2;
            var shown = pictures.Count > capacity ? capacity - 1 : pictures.Count;
            for (var i = 0; i < shown; i++)
            {
                var cell = HudFactory.Rect(parent, "Thumb", new Vector2(0f, 1f), Vector2.zero, Vector2.one * size.Thumb);
                PlaceTopLeft(cell, size.Pad + (i % columns) * step, y - (i / columns) * step, size.Thumb, size.Thumb);
                HudFactory.Fill(cell, "Back", new Color(0f, 0f, 0f, 0.45f));
                if (frame != null)
                    HudFactory.Sliced(cell, "Frame", frame, false, PixelScale);
                HudFactory.Icon(cell, "Picture", pictures[i], Vector2.one * (size.Thumb - 6f));
            }
            if (shown < pictures.Count)
            {
                var more = HudFactory.Label(parent, "More", font, size.Heading, TextAnchor.MiddleCenter, SmithyMuted);
                more.text = "+" + Loc.Number(pictures.Count - shown);
                PlaceTopLeft(more.rectTransform, size.Pad + (shown % columns) * step, y - (shown / columns) * step,
                    size.Thumb, size.Thumb);
            }
            var rows = Mathf.CeilToInt(Mathf.Min(pictures.Count, capacity) / (float)columns);
            return y - rows * step;
        }

        private static List<Sprite> Pictures(List<EnemyDefinition> enemies)
        {
            var result = new List<Sprite>();
            foreach (var enemy in enemies)
                if (enemy.sprite != null && !result.Contains(enemy.sprite))
                    result.Add(enemy.sprite);
            return result;
        }

        private static string ChanceText(float min, float max)
        {
            if (max <= 0f || Mathf.Abs(max - min) < 0.0005f)
                return Loc.PercentText(Mathf.Max(min, max));
            return Loc.Format("material_info.range", Loc.Percent(min), Loc.Percent(max));
        }

        private static string ClassNote(string classId) =>
            classId == null ? null : Loc.Format("material_info.playing", Loc.Get("class." + classId + ".name"));

        private static string SubclassNote(string subclass) =>
            subclass == null ? null : Loc.Format("material_info.playing", Loc.Get("subclass." + subclass.ToLowerInvariant() + ".name"));

        private static DamageType EliteDamageType(EliteElement element) => element switch
        {
            EliteElement.Fire => DamageType.Fire,
            EliteElement.Water => DamageType.Water,
            EliteElement.Air => DamageType.Lightning,
            _ => DamageType.Earth,
        };

        private static void PlaceTopLeft(RectTransform rect, float x, float y, float width = -1f, float height = -1f)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            if (width > 0f)
                rect.sizeDelta = new Vector2(width, height);
        }
    }
}
