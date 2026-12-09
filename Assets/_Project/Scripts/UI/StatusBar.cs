using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Can barının üstündeki durum şeridi: kılıç, kalkan ve yeteneklerin biriken yükleri (Savaş Yükü, Su Yükü, Alev...)
    /// ve geçici etkileri (Ateş Halesi, karşı saldırı hazır...). Yalnız etkin olanlar görünür, ortalanmış dizilir. Simge,
    /// etkinin geldiği eşyanın ya da yeteneğin kendi resmidir; sağ altında yük sayısı (sınırı varsa "3/5"). Üstüne
    /// gelince panelin açıklama kutusunda adı, sayısı ve kaynağı yazar.
    /// </summary>
    public class StatusBar : MonoBehaviour, IHudTipSource
    {
        public const float IconSize = 24f;
        public const float Gap = 2f;
        private const float IconInset = 3f;
        private const float SwordScale = 1.35f;
        private static readonly Color CountColor = new Color(1f, 0.92f, 0.6f);
        private static readonly Color SourceColor = new Color(0.62f, 0.58f, 0.55f);

        /// <summary>Bir durumun tanımı: hangi takımın hangi eşyasından (ya da hangi yetenekten) geldiği ve değeri.</summary>
        public sealed class Status
        {
            public string Id;
            /// <summary>Kaynak eşyanın takımı (EquipmentDefinition.SetKey); yetenekse boş.</summary>
            public string Set;
            /// <summary>Takımın iki eşyası da takılıysa simge hangisinden alınsın.</summary>
            public EquipmentSlot Slot = EquipmentSlot.Weapon;
            /// <summary>Kaynak yetenek (UpgradeDefinition.id); eşyaysa boş.</summary>
            public string Upgrade;
            /// <summary>Yük sayısı; 0 ise görünmez. Açık/kapalı etkilerde 1 ya da 0 (sayı yazılmaz).</summary>
            public Func<StatusBar, int> Count;
            /// <summary>Yük sınırı (yoksa 0: yalnız sayı yazılır).</summary>
            public Func<StatusBar, int> Max;
            public bool IsToggle;
            /// <summary>Düşmandan gelen etki (eşya ya da yetenek değil): simgesi şeridin kendi resmidir.</summary>
            public bool IsAffliction;
        }

        [SerializeField] private PlayerEquipment equipment;
        [SerializeField] private EquipmentEffects effects;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private CounterAttack counterAttack;
        [SerializeField] private KillShield killShield;
        [SerializeField] private Font font;
        [SerializeField] private Sprite frame;
        [Tooltip("Lanetli Kılıç Yağmuru'nun süreli lanetinin simgesi.")]
        [SerializeField] private Sprite hexIcon;
        [SerializeField] private GameObject player;
        [SerializeField] private HudTooltip tooltip;

        private readonly List<Status> shown = new List<Status>();
        private readonly List<(Image icon, Text count, GameObject root)> slots = new List<(Image, Text, GameObject)>();
        /// <summary>Her yuvada en son yazılan durum ve sayı: değişmeyen yuvaya her kare yazılmaz (yazı ve çöp üretmesin).</summary>
        private readonly List<(Status status, int count, int max, int index, int total)> drawn = new List<(Status, int, int, int, int)>();

        public PlayerEquipment Equipment => equipment;
        public EquipmentEffects Effects => effects;

        /// <summary>Şu an görünen durumların kimlikleri, soldan sağa.</summary>
        public IReadOnlyList<string> ShownIds => shown.ConvertAll(s => s.Id);

        /// <summary>Gösterilebilen bütün durumlar, şeritteki sırasıyla.</summary>
        public static readonly Status[] All =
        {
            Counted("war", "bronze", EquipmentSlot.Weapon, b => b.effects.WarStacks,
                b => Mathf.RoundToInt(b.equipment.Effect(EquipmentEffect.WarStackMax))),
            Counted("water", "sea", EquipmentSlot.Weapon, b => b.effects.WaterStacks,
                b => Mathf.RoundToInt(b.equipment.Effect(EquipmentEffect.WaterStackMax))),
            Counted("flame", "phoenix", EquipmentSlot.Weapon, b => b.effects.PhoenixFlames, b => b.effects.PhoenixFlameMax),
            Counted("ash", "phoenix", EquipmentSlot.Shield, b => b.effects.AshEnergy, b => 0),
            Counted("star", "star", EquipmentSlot.Weapon, b => b.effects.StarEnergy, b => b.effects.StarEnergyMax),
            Counted("lightning", "storm", EquipmentSlot.Shield, b => b.effects.BlockLightningStacks, b => 0),
            Counted("curse", "cursed", EquipmentSlot.Weapon, b => b.effects.CurseStacks, b => 0),
            Toggle("star_charged", "star", EquipmentSlot.Weapon, b => b.effects.IsStarCharged),
            Toggle("ancient_sword", "ancient", EquipmentSlot.Weapon, b => b.effects.IsAncientSwordCharged),
            Toggle("ancient_shield", "ancient", EquipmentSlot.Shield, b => b.effects.IsAncientShieldCharged),
            Toggle("revive", "phoenix", EquipmentSlot.Weapon,
                b => b.effects.PhoenixReviveReady && b.equipment.Effect(EquipmentEffect.PhoenixRevive) > 0f),
            Toggle("surge", "storm", EquipmentSlot.Weapon, b => b.effects.IsSurging),
            Toggle("fire_aura", "magma", EquipmentSlot.Shield, b => b.effects.IsFireAuraActive),
            Toggle("brass_counter", "brass", EquipmentSlot.Shield, b => b.effects.HasCounterReady),
            Toggle("block_crit", "shadow", EquipmentSlot.Shield, b => b.effects.HasBlockCrit),
            Toggle("hurt_guard", "bronze", EquipmentSlot.Shield, b => b.effects.HasHurtReduction),
            Toggle("dash_speed", "elven", EquipmentSlot.Weapon, b => b.effects.HasDashSpeed),
            Toggle("rot_guard", "rusted", EquipmentSlot.Weapon, b => b.effects.HasRotKillReduction),
            Toggle("ghost_phase", "ghost", EquipmentSlot.Weapon, b => b.effects.IsGhostPhasing),
            Skill("counter_ready", CounterAttack.BuffKey, b => b.counterAttack != null && b.counterAttack.IsReady),
            Skill("counter_buff", CounterAttack.BuffKey, b => b.counterAttack != null && b.counterAttack.IsBuffActive),
            Skill("kill_shield", "face_to_face", b => b.killShield != null && b.killShield.IsActive),
            Affliction("hex", b => b.player != null && b.player.TryGetComponent(out Gameplay.Combat.Hex hex) && hex.IsActive),
        };

        private static Status Affliction(string id, Func<StatusBar, bool> on) =>
            new Status { Id = id, Count = b => on(b) ? 1 : 0, Max = b => 0, IsToggle = true, IsAffliction = true };

        /// <summary>Süreli lanetin simgesi (sahne kurulurken).</summary>
        public void SetHexIcon(Sprite icon) => hexIcon = icon;

        private static Status Counted(string id, string set, EquipmentSlot slot, Func<StatusBar, int> count, Func<StatusBar, int> max) =>
            new Status { Id = id, Set = set, Slot = slot, Count = count, Max = max };

        private static Status Toggle(string id, string set, EquipmentSlot slot, Func<StatusBar, bool> on) =>
            new Status { Id = id, Set = set, Slot = slot, Count = b => on(b) ? 1 : 0, Max = b => 0, IsToggle = true };

        private static Status Skill(string id, string upgrade, Func<StatusBar, bool> on) =>
            new Status { Id = id, Upgrade = upgrade, Count = b => on(b) ? 1 : 0, Max = b => 0, IsToggle = true };

        public void Bind(GameObject player, Font labelFont, Sprite slotFrame, HudTooltip hudTooltip)
        {
            this.player = player;
            equipment = player.GetComponent<PlayerEquipment>();
            effects = player.GetComponent<EquipmentEffects>();
            upgrades = player.GetComponent<PlayerUpgrades>();
            counterAttack = player.GetComponent<CounterAttack>();
            killShield = player.GetComponent<KillShield>();
            font = labelFont;
            frame = slotFrame;
            tooltip = hudTooltip;
        }

        /// <summary>Durumun adı (tr.txt: status.&lt;id&gt;).</summary>
        public static string NameOf(Status status) => Loc.Get($"status.{status.Id}");

        /// <summary>Simgenin altındaki sayı: açık/kapalı etkide boş, sınırlıysa "3/5", değilse "3".</summary>
        public static string CountText(Status status, int count, int max) =>
            status.IsToggle ? string.Empty : max > 0 ? $"{count}/{max}" : count.ToString();

        /// <summary>Etkinin kaynağı: takımdan istenen eşya, yoksa takımın öbür eşyası.</summary>
        public EquipmentDefinition SourceItem(Status status)
        {
            if (equipment == null || string.IsNullOrEmpty(status.Set))
                return null;
            var first = equipment.ItemIn(status.Slot);
            if (first != null && first.SetKey == status.Set)
                return first;
            var other = equipment.ItemIn(status.Slot == EquipmentSlot.Weapon ? EquipmentSlot.Shield : EquipmentSlot.Weapon);
            return other != null && other.SetKey == status.Set ? other : null;
        }

        private UpgradeDefinition SourceUpgrade(Status status)
        {
            if (upgrades == null || string.IsNullOrEmpty(status.Upgrade))
                return null;
            // Arayüz listesinde foreach sayacı kutulayıp her kare çöp üretiyordu.
            var owned = upgrades.Owned;
            for (var i = 0; i < owned.Count; i++)
            {
                var upgrade = owned[i];
                if (upgrade != null && upgrade.id == status.Upgrade)
                    return upgrade;
            }
            return null;
        }

        private bool IsActive(Status status)
        {
            if (status.IsAffliction)
                return status.Count(this) > 0;
            if (!string.IsNullOrEmpty(status.Set))
            {
                if (effects == null || SourceItem(status) == null)
                    return false;
            }
            else if (SourceUpgrade(status) == null)
                return false;
            return status.Count(this) > 0;
        }

        private void LateUpdate() => Refresh();

        /// <summary>Etkin durumları yeniden toplar ve simgeleri günceller (testler de çağırır).</summary>
        public void Refresh()
        {
            shown.Clear();
            if (equipment != null || upgrades != null)
            {
                foreach (var status in All)
                {
                    if (IsActive(status))
                        shown.Add(status);
                }
            }

            while (slots.Count < shown.Count)
            {
                slots.Add(CreateSlot(slots.Count));
                drawn.Add((null, -1, -1, -1, -1));
            }
            var start = -(shown.Count * IconSize + Mathf.Max(0, shown.Count - 1) * Gap) / 2f + IconSize / 2f;
            for (var i = 0; i < slots.Count; i++)
            {
                var (icon, count, root) = slots[i];
                var visible = i < shown.Count;
                if (root.activeSelf != visible)
                    root.SetActive(visible);
                if (!visible)
                    continue;
                var status = shown[i];
                var countNow = status.Count(this);
                var maxNow = status.Max(this);
                var last = drawn[i];
                if (last.status == status && last.count == countNow && last.max == maxNow && last.index == i &&
                    last.total == shown.Count)
                    continue;
                drawn[i] = (status, countNow, maxNow, i, shown.Count);
                ((RectTransform)root.transform).anchoredPosition = new Vector2(start + i * (IconSize + Gap), 0f);
                var sprite = IconOf(status);
                icon.sprite = sprite;
                icon.enabled = sprite != null;
                // Kılıç dik ve ince: çapraz yatırılıp büyütülür, kutuyu doldursun.
                var isSword = SourceItem(status)?.slot == EquipmentSlot.Weapon;
                icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, isSword ? -45f : 0f);
                icon.rectTransform.sizeDelta = Vector2.one * (IconSize - 2f * IconInset) * (isSword ? SwordScale : 1f);
                count.text = CountText(status, countNow, maxNow);
            }
        }

        private Sprite IconOf(Status status)
        {
            if (status.IsAffliction)
                return hexIcon;
            if (!string.IsNullOrEmpty(status.Set))
                return EquipmentPickup.IconOf(SourceItem(status));
            var upgrade = SourceUpgrade(status);
            return upgrade != null ? upgrade.icon : null;
        }

        public string TipFor(int index)
        {
            if (index < 0 || index >= shown.Count)
                return string.Empty;
            var status = shown[index];
            var title = NameOf(status);
            var count = CountText(status, status.Count(this), status.Max(this));
            if (!string.IsNullOrEmpty(count))
                title += "  " + count;
            if (status.IsAffliction && player != null && player.TryGetComponent(out Gameplay.Combat.Hex hex))
                return HudTooltip.Format(title, Loc.Format("status.hex_effect", Loc.Percent(hex.Bonus), Loc.Number(Mathf.Ceil(hex.Remaining))));
            var item = SourceItem(status);
            var source = item != null ? item.Name : SourceUpgrade(status)?.Name;
            var body = string.IsNullOrEmpty(source)
                ? string.Empty
                : $"<color=#{ColorUtility.ToHtmlStringRGB(SourceColor)}>{source}</color>";
            return HudTooltip.Format(title, body);
        }

        private (Image, Text, GameObject) CreateSlot(int index)
        {
            var root = HudFactory.Rect(transform, "Status" + index, new Vector2(0.5f, 0f), Vector2.zero, Vector2.one * IconSize);
            root.pivot = new Vector2(0.5f, 0f);
            var background = frame != null ? HudFactory.Sliced(root, "Frame", frame) : HudFactory.Fill(root, "Frame", HudFactory.Panel);
            // Fare simgenin üstüne gelince açıklama: çerçeve ışını yakalar.
            background.raycastTarget = true;
            var icon = HudFactory.Icon(root, "Icon", null, Vector2.one * (IconSize - 2f * IconInset));
            icon.preserveAspect = true;
            var count = HudFactory.Label(root, "Count", font, 10, TextAnchor.LowerRight, CountColor);
            count.horizontalOverflow = HorizontalWrapMode.Overflow;
            count.raycastTarget = false;
            var countRect = count.rectTransform;
            countRect.anchorMin = Vector2.zero;
            countRect.anchorMax = Vector2.one;
            countRect.offsetMin = new Vector2(0f, -2f);
            countRect.offsetMax = new Vector2(3f, 0f);
            PixelTextEffect.Apply(count).OutlineColor = new Color(0.05f, 0.02f, 0.04f, 1f);
            root.gameObject.AddComponent<HudHoverTip>().Bind(tooltip, this, index);
            return (icon, count, root.gameObject);
        }
    }
}
