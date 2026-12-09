using System.Globalization;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// HUD'un iki kanadındaki yuvarlak yetenek yuvaları: Kılıç, Kalkan, Yuvarlanma, Özel (kılıcın Z yeteneği, ör. Buz Kılıcı'nın buz
    /// dalgası; yoksa boş) ve Kalkan Özel (kalkanın R yeteneği, ör. Meteorit Kalkan'ın duvarı, Magma Kalkanı'nın alev halkası;
    /// duvar dikiliyken ya da yetenek sürerken kutu parlar, beklemesi kutuda görünür). Kılıç ve Kalkan kutularında eldeki parçaların simgesi durur; fare üstüne gelince parçanın adı tier
    /// renginde, altında özellikleri ve yeteneğin değerleri yazar. Yuvalar sıra değil üçgen dizilir: sol kanat kılıç hattı
    /// (Sol Tık, Z, Boşluk), sağ kanat kalkan hattı (Sağ Tık, R, Q). Tuşu yuvanın alt kenarındaki küçük taşta; bekleme
    /// süresinde koyu katman saat yönünde boşalır ve kalan saniye yazar. Kullanılırken yuva parlar, boş yuvada glif durur.
    /// Fare kutunun üstüne gelince yeteneğin ne yaptığı ve güncel değerleri (hasar, blok, bekleme) yazar.
    /// </summary>
    public class SkillBar : MonoBehaviour, IHudTipSource
    {
        public const int SlotCount = 6;
        public const int Sword = 0, Shield = 1, Dodge = 2, Special = 3, ShieldSpecial = 4, Potion = 5;
        /// <summary>Kutuların değişmez adları (sahnedeki nesne adı: Slot_Sword ...).</summary>
        public static readonly string[] SlotIds = { "Sword", "Shield", "Dodge", "Special", "ShieldSpecial", "Potion" };
        private static readonly string[] KeyKeys =
        {
            Loc.Key("skillbar.key.sword"), Loc.Key("skillbar.key.shield"), Loc.Key("skillbar.key.dodge"),
            Loc.Key("skillbar.key.special"), Loc.Key("skillbar.key.shield_special"), Loc.Key("skillbar.key.potion"),
        };
        private static readonly string[] NameKeys =
        {
            Loc.Key("skillbar.sword"), Loc.Key("skillbar.shield"), Loc.Key("skillbar.dodge"), Loc.Key("skillbar.special"),
            Loc.Key("skillbar.shield_special"), Loc.Key("skillbar.potion"),
        };
        /// <summary>Kutuların altındaki tuş adları (seçili dilde).</summary>
        public static string[] Keys => System.Array.ConvertAll(KeyKeys, Loc.Get);
        public static string[] Names => System.Array.ConvertAll(NameKeys, Loc.Get);

        /// <summary>Yuva çapları: Sol ve Sağ Tık büyük, diğerleri küçük. 16 px simgeler tam 2 kat (32) çizilir.</summary>
        public const float LargeSlotSize = 52f;
        public const float SlotSize = 44f;
        private const float IconSize = 32f;
        private const float GlyphSize = 22f;
        /// <summary>Tuş taşının yuva kenarına binme payı.</summary>
        private const float KeyOverlap = 6f;

        /// <summary>
        /// Yuva merkezleri: panelin alt ortasından, 1 birim = 1 çizim pikseli (Tools/ui_art/hud_shard_art.py SOCKETS ile
        /// aynı). Her kanat bir üçgen: içte büyük yuva, tepede Z / R, dışta Boşluk / Q.
        /// </summary>
        public static readonly Vector2[] SlotCenters =
        {
            new Vector2(-78f, 34f), new Vector2(78f, 34f), new Vector2(-172f, 34f),
            new Vector2(-126f, 60f), new Vector2(126f, 60f), new Vector2(172f, 34f),
        };

        public static float SizeOf(int slot) => slot == Sword || slot == Shield ? LargeSlotSize : SlotSize;

        /// <summary>Yuvaların çizimleri (HUD kurulumu verir; yoksa yuvalar çerçevesiz kurulur).</summary>
        public struct SlotArt
        {
            public Sprite Large, Small, LargeMask, SmallMask;
            /// <summary>Boş yuvanın glifi (kutu başına; null olabilir).</summary>
            public Sprite[] Glyphs;
            /// <summary>Tuş taşı (kutu başına): fare ve boşluk işaretli taşlarda yazı yok, boş taşa tuş adı yazılır.</summary>
            public Sprite[] KeyCaps;
            public bool[] KeyHasText;
        }
        /// <summary>Bundan kısa beklemelerde saniye yazılmaz (kılıcın 0.35 sn'si yanıp sönmesin).</summary>
        private const float MinCooldownForText = 1f;

        private static readonly Color ActiveBorder = new Color(1f, 0.85f, 0.4f);
        /// <summary>Kullanılamayan kutu (takılı eşyada Z / R yeteneği yok): soluk çerçeve ve tuş.</summary>
        private static readonly Color UnavailableBorder = new Color(0.45f, 0.42f, 0.4f, 0.75f);
        private static readonly Color UnavailableKey = new Color(0.85f, 0.78f, 0.62f, 0.4f);

        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerDodge dodge;
        [SerializeField] private PlayerInputReader input;
        private EquipmentEffects effects;
        private PlayerEquipment equipment;
        private ShieldWallPlacer wallPlacer;
        [SerializeField] private RectTransform[] overlays = new RectTransform[0];
        [SerializeField] private Text[] timers = new Text[0];
        [SerializeField] private Image[] borders = new Image[0];
        [SerializeField] private Image[] icons = new Image[0];
        [SerializeField] private Text[] keys = new Text[0];
        [SerializeField] private Image[] glyphs = new Image[0];
        [SerializeField] private Text potionCount;
        private PotionBelt potions;
        private PotionBelt Potions =>
            potions != null || combat == null ? potions : potions = combat.GetComponent<PotionBelt>();
        /// <summary>İksir kutusunun köşesindeki sayı.</summary>
        public string PotionCountText => potionCount != null ? potionCount.text : string.Empty;
        [Tooltip("Takla yuvasının köşesindeki kalan yük sayısı (birden çok yük varken).")]
        [SerializeField] private Text dodgeCount;
        private int shownCharges = -1;
        private float chargePop;
        /// <summary>Yük geri gelince sayının bir an büyüyüp küçülmesi (sn).</summary>
        public const float ChargePopSeconds = 0.35f;
        /// <summary>Takla yuvasındaki yük sayısı (tek yükte boş).</summary>
        public string DodgeCountText => dodgeCount != null ? dodgeCount.text : string.Empty;

        /// <summary>Yük sayısı: birden çok yük alınmışsa kalan yük, yoksa boş (tek takla hakkında sayı gösterilmez).</summary>
        public static string ChargeText(int charges, int maxCharges) => maxCharges > 1 ? Mathf.Max(0, charges).ToString() : string.Empty;

        /// <summary>Kutunun köşesindeki sayı (iksir, takla yükü; telefon tuşları kopyalar).</summary>
        public string CountOf(int slot) => slot == Potion ? PotionCountText : slot == Dodge ? DodgeCountText : string.Empty;
        private readonly bool[] available = { true, true, true, true, true, true };

        /// <summary>Kutunun yeteneği şu an kullanılabilir mi (Z / R takılı eşyaya bağlı)?</summary>
        public bool IsAvailable(int slot) => slot >= 0 && slot < available.Length && available[slot];

        public int BuiltSlots => overlays.Length;

        private readonly float[] fills = new float[SlotCount];
        private readonly bool[] active = new bool[SlotCount];

        // Telefon tuşları (MobileControls) kutuların durumunu buradan kopyalar: bekleme, süre, simge, parlama.
        public float FillOf(int slot) => slot >= 0 && slot < fills.Length ? fills[slot] : 0f;
        public string TimerOf(int slot) => slot >= 0 && slot < timers.Length && timers[slot] != null ? timers[slot].text : string.Empty;
        public Sprite IconOf(int slot) =>
            slot >= 0 && slot < icons.Length && icons[slot] != null && icons[slot].enabled ? icons[slot].sprite : null;
        public bool IsActive(int slot) => slot >= 0 && slot < active.Length && active[slot];

        /// <summary>Yuvaların kapladığı alan (kanatların genişliği, en yüksek yuvanın tepesi).</summary>
        public static Vector2 Size => new Vector2(2f * (SlotCenters[Potion].x + SlotSize / 2f), SlotCenters[Special].y + SlotSize / 2f);

        /// <summary>Koyu katmanın oranı: 1 = yeni kullanıldı, 0 = hazır.</summary>
        public static float CooldownFill(float remaining, float total) =>
            total <= 0f ? 0f : Mathf.Clamp01(remaining / total);

        /// <summary>"2.4" (10 sn üstü "12"); neredeyse hazırsa boş.</summary>
        public static string FormatCooldown(float remaining)
        {
            if (remaining < 0.05f)
                return string.Empty;
            return remaining >= 10f
                ? Mathf.CeilToInt(remaining).ToString(CultureInfo.InvariantCulture)
                : remaining.ToString("0.0", CultureInfo.InvariantCulture);
        }

        public void Bind(PlayerCombat playerCombat, PlayerDodge playerDodge, Font font, Sprite[] icons, SlotArt art,
            HudTooltip tooltip = null)
        {
            combat = playerCombat;
            dodge = playerDodge;
            input = playerCombat != null ? playerCombat.GetComponent<PlayerInputReader>() : null;
            Build(font, icons, art, tooltip);
        }

        // ---- Büyücü modu (MageHud, "Yıldız Usturlabı") ----

        private MageCasting mage;
        /// <summary>Tuş harflerinin rengi (savaşçı altın; büyücü camgöbeği).</summary>
        private Color KeyColor => MageMode ? MageKeyText : HudFactory.KeyText;
        public static readonly Color MageKeyText = new Color(0.72f, 0.95f, 1f, 1f);
        private Sprite[] mageIcons;
        /// <summary>Büyücü HUD'u kuruldu: yuvalar baklava, simgeler büyü, açıklamalar büyücünün.</summary>
        public bool MageMode => mage != null;

        /// <summary>Yuvanın kutusu (büyücü element çubuğu Z / R tariflerini bunun içine koyar).</summary>
        public RectTransform SlotRect(int slot) =>
            slot >= 0 && slot < overlays.Length && overlays[slot] != null ? (RectTransform)overlays[slot].parent : null;

        /// <summary>
        /// Büyücü düzeni: yuvalar kitap sayfalarına taşınır, çerçeve ve bekleme maskesi baklava olur, simgeler büyününkü
        /// (icons: ileri büyü, çevre büyü, ışınlanma, tarif). Glifler gizlenir, tuş taşları büyücü rengine boyanır.
        /// </summary>
        public void ApplyMageLayout(Vector2[] centers, Vector2 largeSize, Vector2 smallSize, Sprite large, Sprite small,
            Sprite largeMask, Sprite smallMask, Sprite[] icons, Color keyTint, MageCasting caster)
        {
            mage = caster;
            mageIcons = icons;
            for (var i = 0; i < SlotCount && i < overlays.Length; i++)
            {
                var slot = SlotRect(i);
                if (slot == null)
                    continue;
                var big = SizeOf(i) > SlotSize;
                if (i < centers.Length)
                    slot.anchoredPosition = centers[i];
                slot.sizeDelta = big ? largeSize : smallSize;
                if (borders[i] != null && (big ? large : small) != null)
                    borders[i].sprite = big ? large : small;
                if (overlays[i].TryGetComponent(out Image shade) && (big ? largeMask : smallMask) != null)
                    shade.sprite = big ? largeMask : smallMask;
                if (i < glyphs.Length && glyphs[i] != null)
                {
                    glyphs[i].gameObject.SetActive(false);
                    glyphs[i] = null;
                }
                var key = slot.Find("Key");
                if (key != null)
                {
                    var cap = key.Find("Cap");
                    if (cap != null && cap.TryGetComponent(out Image capImage))
                        capImage.color = keyTint;
                    if (i < keys.Length && keys[i] != null)
                        keys[i].color = MageKeyText;
                }
            }
            SetMageIcon(Sword, 0);
            SetMageIcon(Shield, 1);
            SetMageIcon(Dodge, 2);
            SetMageIcon(Special, 3);
            SetMageIcon(ShieldSpecial, 3);
        }

        private void SetMageIcon(int slot, int icon)
        {
            if (slot >= this.icons.Length || this.icons[slot] == null || mageIcons == null || icon >= mageIcons.Length)
                return;
            this.icons[slot].sprite = mageIcons[icon];
            this.icons[slot].enabled = mageIcons[icon] != null;
        }

        /// <summary>Büyücü yuvaları: tarif kayıtlıysa yuvada tarifin küreleri (ElementBar) görünür, simge söner; yoksa soluk rulo.</summary>
        private void RefreshMage()
        {
            for (var i = 0; i < MageCasting.RecipeSlots; i++)
            {
                var slot = i == 0 ? Special : ShieldSpecial;
                var recipe = mage.Recipe(i);
                var saved = recipe != null && recipe.Count > 0;
                SetAvailable(slot, saved);
                if (slot < this.icons.Length && this.icons[slot] != null)
                {
                    this.icons[slot].enabled = !saved && mageIcons != null && mageIcons[3] != null;
                    this.icons[slot].color = new Color(1f, 1f, 1f, 0.45f);
                }
            }
            RefreshPotion();
        }

        private string MageTip(int index)
        {
            switch (index)
            {
                case Sword:
                    return WithItem(EquipmentSlot.Weapon, Loc.Get("skillbar.mage.cast"), Loc.Get("skillbar.mage.cast.tip") +
                        (combat == null ? string.Empty : "\n" + Loc.Format("skillbar.sword.values", Number(combat.AttackDamage),
                            Number(combat.AttackCooldownSeconds))));
                case Shield:
                    return WithItem(EquipmentSlot.Shield, Loc.Get("skillbar.mage.around"), Loc.Get("skillbar.mage.around.tip"));
                case Dodge:
                    return HudTooltip.Format(Loc.Get("skillbar.mage.blink"), Loc.Get("skillbar.mage.blink.tip") +
                        (dodge == null ? string.Empty : "\n" + Loc.Format("skill.cooldown", Number(dodge.CooldownSeconds))));
                case Special:
                case ShieldSpecial:
                    var recipeSlot = index == Special ? 0 : 1;
                    var key = Keys[index];
                    var recipe = mage.Recipe(recipeSlot);
                    var body = Loc.Format("skillbar.mage.recipe.tip", key);
                    if (recipe != null && recipe.Count > 0)
                    {
                        var names = new System.Collections.Generic.List<string>();
                        foreach (var element in recipe)
                            names.Add("<color=#" + ColorUtility.ToHtmlStringRGB(MageCasting.ElementColor(element)) + ">" +
                                      Loc.Get("element." + element.ToString().ToLowerInvariant()) + "</color>");
                        body += "\n" + Loc.Format("skillbar.mage.recipe.saved", string.Join(" + ", names));
                    }
                    return HudTooltip.Format(Loc.Format("skillbar.mage.recipe", key), body);
                default:
                    return TipFor(index, false);
            }
        }

        /// <summary>Gerilim ve Kalkan Darbesi: şu anki ve en çok Gerilim, darbe için gereken (oyuncuda yoksa boş).</summary>
        private string GritText()
        {
            var grit = combat != null ? combat.GetComponent<PlayerGrit>() : null;
            var bash = combat != null ? combat.GetComponent<ShieldBash>() : null;
            if (grit == null || bash == null)
                return string.Empty;
            return "\n\n" + Loc.Format("skillbar.grit.tip", Number(bash.MinGrit), Loc.Percent(bash.ShieldFraction)) + "\n" +
                   Loc.Format("skillbar.grit.values", Number(Mathf.Floor(grit.Current)), Number(Mathf.Floor(grit.Max)),
                       Number(bash.DamageFor(grit.Current)));
        }

        /// <summary>Yeteneğin açıklaması: tuşu, ne yaptığı ve güncel değerleri.</summary>
        public string TipFor(int index) => MageMode ? MageTip(index) : TipFor(index, false);

        private string TipFor(int index, bool unused)
        {
            switch (index)
            {
                case Sword:
                    return WithItem(EquipmentSlot.Weapon, Names[Sword], Loc.Get("skillbar.sword.tip") + (combat == null ? string.Empty :
                        "\n" + Loc.Format("skillbar.sword.values", Number(combat.AttackDamage), Number(combat.AttackCooldownSeconds))));
                case Shield:
                    return WithItem(EquipmentSlot.Shield, Names[Shield], Loc.Get("skillbar.shield.tip") + (combat == null ? string.Empty :
                        "\n" + Loc.Format("skillbar.shield.values", Mathf.RoundToInt(combat.BlockReduction * 100f))) +
                        GritText());
                case Dodge:
                    return HudTooltip.Format(Names[Dodge], Loc.Get("skillbar.dodge.tip") + (dodge == null ? string.Empty :
                        "\n" + Loc.Format("skill.cooldown", Number(dodge.CooldownSeconds)) + (dodge.MaxCharges > 1
                            ? "\n" + Loc.Format("skillbar.dodge.charges", Number(dodge.Charges), Number(dodge.MaxCharges))
                            : string.Empty)));
                case Special:
                    var special = Effects != null ? Effects.SpecialDescription : null;
                    return HudTooltip.Format(Names[Special], special != null
                        ? "Z: " + special
                        : Loc.Get("skillbar.special.none"));
                case ShieldSpecial:
                    return HudTooltip.Format(Names[ShieldSpecial], ShieldSpecialText());
                case Potion:
                    return HudTooltip.Format(Names[Potion], Loc.Format("skillbar.potion.tip", Mathf.RoundToInt(PotionBelt.HealFraction * 100f),
                        Potions != null ? Potions.Count : 0, Potions != null ? Potions.Capacity : PotionBelt.DefaultCapacity));
                default:
                    return string.Empty;
            }
        }

        /// <summary>Eldeki parçanın açıklaması (adı tier renginde, özellikleri), altında yeteneğin değerleri; el boşsa yalnız yetenek.</summary>
        private string WithItem(EquipmentSlot slot, string name, string skill)
        {
            var item = Equipment != null ? Equipment.ItemIn(slot) : null;
            return item == null
                ? HudTooltip.Format(name, skill)
                : EquipmentPanel.Describe(item, Equipment.TierOf(slot), Equipment.LevelOf(slot)) + "\n" + skill;
        }

        private string ShieldSpecialText()
        {
            var special = Effects != null ? Effects.ShieldSpecialDescription : null;
            if (special != null)
                return "R: " + special;
            if (WallPlacer != null && WallPlacer.Wall != null)
                return Loc.Get("skillbar.wall.take_back");
            if (WallPlacer != null && WallPlacer.CanPlace)
                return Loc.Format("skillbar.wall.place", Number(WallPlacer.DesiredWidth));
            return Loc.Get("skillbar.shield_special.none");
        }

        private static string Number(float value) => Loc.Number(value);

        private void Build(Font font, Sprite[] icons, SlotArt art, HudTooltip tooltip)
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            overlays = new RectTransform[SlotCount];
            timers = new Text[SlotCount];
            borders = new Image[SlotCount];
            this.icons = new Image[SlotCount];
            keys = new Text[SlotCount];
            glyphs = new Image[SlotCount];

            for (var i = 0; i < SlotCount; i++)
            {
                var size = SizeOf(i);
                var large = size > SlotSize;
                var slot = HudFactory.Rect(transform, "Slot_" + SlotIds[i], new Vector2(0.5f, 0f), Vector2.zero, Vector2.one * size);
                slot.pivot = new Vector2(0.5f, 0.5f);
                slot.anchoredPosition = SlotCenters[i];

                borders[i] = HudFactory.Fill(slot, "Frame", Color.white);
                borders[i].sprite = large ? art.Large : art.Small;
                // Yuvanın tamamı fareyi yakalar.
                borders[i].raycastTarget = true;
                slot.gameObject.AddComponent<HudHoverTip>().Bind(tooltip, this, i);

                var glyph = art.Glyphs != null && i < art.Glyphs.Length ? art.Glyphs[i] : null;
                if (glyph != null)
                    glyphs[i] = HudFactory.Icon(slot, "Glyph", glyph, Vector2.one * GlyphSize);

                var sprite = icons != null && i < icons.Length ? icons[i] : null;
                // Simgesi olmayan yuva (Özel, yetenek yokken) boş görünür; beyaz kare çizilmez.
                this.icons[i] = HudFactory.Icon(slot, "Icon", sprite, new Vector2(IconSize, IconSize));
                this.icons[i].enabled = sprite != null;
                if (glyphs[i] != null)
                    glyphs[i].enabled = sprite == null;

                var overlay = HudFactory.RadialFill(slot, "Cooldown", large ? art.LargeMask : art.SmallMask, CooldownTint);
                overlays[i] = overlay.rectTransform;
                HudFactory.SetFill(overlays[i], 0f, true);

                timers[i] = HudFactory.Label(slot, "Timer", font, 8, TextAnchor.MiddleCenter, Color.white);
                Stretch(timers[i].rectTransform);

                BuildKey(slot, i, font, art);

                // İksir ve takla yükü: yuvanın sağ alt içinde kalan sayı.
                if (i == Potion)
                    potionCount = CountLabel(slot, font);
                else if (i == Dodge)
                    dodgeCount = CountLabel(slot, font);
            }
        }

        private static Text CountLabel(RectTransform slot, Font font)
        {
            var count = HudFactory.Label(slot, "Count", font, 8, TextAnchor.LowerRight, new Color(1f, 0.9f, 0.5f));
            PixelTextEffect.Apply(count).OutlineColor = new Color(0.04f, 0.03f, 0.07f, 1f);
            var countRect = count.rectTransform;
            countRect.anchorMin = countRect.anchorMax = countRect.pivot = new Vector2(1f, 0f);
            countRect.anchoredPosition = new Vector2(-7f, 7f);
            countRect.sizeDelta = new Vector2(20f, 10f);
            return count;
        }

        /// <summary>Takla yükü: kalan sayı; yük geri gelince sayı bir an büyür (Update'ten; testlerde elle).</summary>
        public void RefreshDodgeCharges(float deltaTime)
        {
            if (dodge == null || dodgeCount == null)
                return;
            var charges = dodge.Charges;
            if (shownCharges >= 0 && charges > shownCharges && dodge.MaxCharges > 1)
                chargePop = ChargePopSeconds;
            shownCharges = charges;
            dodgeCount.text = ChargeText(charges, dodge.MaxCharges);
            chargePop = Mathf.Max(0f, chargePop - deltaTime);
            dodgeCount.rectTransform.localScale = Vector3.one * (1f + 0.6f * chargePop / ChargePopSeconds);
        }

        /// <summary>Yuvanın alt kenarındaki tuş taşı: fare ve boşluk işaretli ya da üstünde tuş harfi.</summary>
        private void BuildKey(RectTransform slot, int index, Font font, SlotArt art)
        {
            var cap = art.KeyCaps != null && index < art.KeyCaps.Length ? art.KeyCaps[index] : null;
            var size = cap != null ? cap.rect.size : new Vector2(SlotSize, 10f);
            var key = HudFactory.Rect(slot, "Key", new Vector2(0.5f, 0f), Vector2.zero, size);
            key.pivot = new Vector2(0.5f, 0.5f);
            key.anchoredPosition = new Vector2(0f, KeyOverlap - size.y / 2f + 2f);
            if (cap != null)
                HudFactory.Fill(key, "Cap", Color.white).sprite = cap;
            if (cap != null && (art.KeyHasText == null || !art.KeyHasText[index]))
                return;
            var label = HudFactory.Label(key, "Label", font, 8, TextAnchor.MiddleCenter, HudFactory.KeyText);
            Stretch(label.rectTransform);
            LocalizedText.Set(label, KeyKeys[index]);
            keys[index] = label;
        }

        private void Update()
        {
            RefreshItems();
            if (combat != null)
            {
                Show(Sword, combat.AttackCooldownRemaining, combat.AttackCooldownSeconds);
                SetActive(Shield, combat.IsBlocking);
                SetActive(Sword, combat.IsSwinging);
            }
            if (dodge != null)
            {
                Show(Dodge, dodge.CooldownRemaining, dodge.CooldownSeconds);
                SetActive(Dodge, dodge.IsDodging);
                RefreshDodgeCharges(Time.deltaTime);
            }
            if (MageMode)
            {
                // Çevre ve tarifler de büyü bekleme sayacını kullanır.
                if (combat != null)
                {
                    Show(Shield, combat.AttackCooldownRemaining, combat.AttackCooldownSeconds);
                    Show(Special, combat.AttackCooldownRemaining, combat.AttackCooldownSeconds);
                    Show(ShieldSpecial, combat.AttackCooldownRemaining, combat.AttackCooldownSeconds);
                }
                return;
            }
            if (input != null)
                SetActive(Special, input.IsSpecialPressed);
            if (Effects != null)
                Show(Special, Effects.SpecialCooldownRemaining, Effects.SpecialCooldownSeconds);
            if (Effects != null && Effects.HasShieldSpecial)
            {
                Show(ShieldSpecial, Effects.ShieldSpecialCooldownRemaining, Effects.ShieldSpecialCooldownSeconds);
                SetActive(ShieldSpecial, Effects.IsShieldSpecialActive);
            }
            else
            {
                Show(ShieldSpecial, 0f, 0f);
                if (WallPlacer != null)
                    SetActive(ShieldSpecial, WallPlacer.Wall != null);
            }
        }

        private ShieldWallPlacer WallPlacer =>
            wallPlacer != null || combat == null ? wallPlacer : wallPlacer = combat.GetComponent<ShieldWallPlacer>();

        private EquipmentEffects Effects =>
            effects != null || combat == null ? effects : effects = combat.GetComponent<EquipmentEffects>();

        private PlayerEquipment Equipment =>
            equipment != null || combat == null ? equipment : equipment = combat.GetComponent<PlayerEquipment>();

        /// <summary>Kılıç ve Kalkan kutularına eldeki parçaların simgesi (her kare; testlerde elle).</summary>
        public void RefreshItems()
        {
            if (MageMode)
            {
                RefreshMage();
                return;
            }
            if (Equipment == null)
                return;
            ShowItem(Sword, Equipment.Weapon);
            ShowItem(Shield, Equipment.Shield);
            // Z ve R: yeteneği veren kılıç / kalkanın simgesi; yetenek yoksa kutu boş ve soluk.
            var hasSpecial = Effects != null && Effects.HasSpecial;
            var shield = Equipment.ShieldRemoved ? null : Equipment.Shield;
            var hasShieldSpecial = (Effects != null && Effects.HasShieldSpecial) ||
                                   (shield != null && shield.ability == EquipmentAbility.PlaceableWall) ||
                                   (WallPlacer != null && WallPlacer.Wall != null);
            ShowItem(Special, hasSpecial ? Equipment.Weapon : null);
            ShowItem(ShieldSpecial, hasShieldSpecial ? Equipment.Shield : null);
            SetAvailable(Special, hasSpecial);
            SetAvailable(ShieldSpecial, hasShieldSpecial);
            RefreshPotion();
        }

        private int shownPotionCount = -1;

        /// <summary>İksir kutusu: kalan sayı, bitince soluk, içtikten sonra bekleme.</summary>
        private void RefreshPotion()
        {
            var belt = Potions;
            var count = belt != null ? belt.Count : 0;
            // Yalnız değişince yazılır (her kare yeni yazı üretip metni kirletmesin).
            if (potionCount != null && (count != shownPotionCount || potionCount.text.Length == 0))
            {
                shownPotionCount = count;
                potionCount.text = count.ToString();
            }
            SetAvailable(Potion, count > 0);
            if (belt != null)
                Show(Potion, belt.CooldownRemaining, PotionBelt.CooldownSeconds);
        }

        private void SetAvailable(int slot, bool value)
        {
            if (slot >= available.Length || available[slot] == value)
                return;
            available[slot] = value;
            if (slot < keys.Length && keys[slot] != null)
                keys[slot].color = value ? KeyColor : MageMode ? new Color(KeyColor.r, KeyColor.g, KeyColor.b, 0.4f) : UnavailableKey;
            SetActive(slot, false);
        }

        /// <summary>Kutuda eldeki parçanın simgesi (kalkan duvar olarak yerdeyse boş).</summary>
        private void ShowItem(int slot, EquipmentDefinition item)
        {
            if (slot >= icons.Length || icons[slot] == null)
                return;
            var sprite = EquipmentPickup.IconOf(item);
            if (icons[slot].sprite != sprite)
                icons[slot].sprite = sprite;
            icons[slot].enabled = sprite != null;
            if (slot < glyphs.Length && glyphs[slot] != null)
                glyphs[slot].enabled = sprite == null;
        }

        /// <summary>Bekleme katmanının rengi (kristal teması: koyu çivit, siyah yerine).</summary>
        public static readonly Color CooldownTint = new Color(0.06f, 0.04f, 0.15f, 0.72f);

        private void Show(int slot, float remaining, float total)
        {
            if (slot >= overlays.Length || overlays[slot] == null)
                return;
            if (overlays[slot].TryGetComponent(out Image shade) && shade.color != CooldownTint)
                shade.color = CooldownTint;
            fills[slot] = CooldownFill(remaining, total);
            HudFactory.SetFill(overlays[slot], fills[slot], true);
            timers[slot].text = total >= MinCooldownForText ? FormatCooldown(remaining) : string.Empty;
        }

        private void SetActive(int slot, bool value)
        {
            if (slot < active.Length)
                active[slot] = value;
            if (slot < borders.Length && borders[slot] != null)
                borders[slot].color = value ? ActiveBorder : available[slot] ? Color.white : UnavailableBorder;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
