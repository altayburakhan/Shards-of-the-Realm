using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.World;
using TMPro;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Düşmanlar hasar alınca tepelerinde piksel fontlu, konturlu, zıplayan hasar yazısı çıkarır. Yanma ve zehir hasarı
    /// kimde olursa (oyuncu dahil) kendi renginde ve yanında simgesiyle çıkar. Su eliti can yeniledikçe yeşil "+N" ve su
    /// damlası çıkar. Büyücünün tepkimesinde (ElementMarks) tepkimenin adı büyük çıkar ("BUHAR!").
    /// Yazılar havuzdan kullanılır (her vuruşta yeni nesne yaratılmaz).
    /// </summary>
    public class DamageNumbers : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private float fontSize = 3.5f;
        [SerializeField] private float headOffset = 0.3f;
        [SerializeField] private int sortingOrder = 50;
        [Tooltip("Yazıların yana kayma hızı aralığı (birim/sn).")]
        [SerializeField] private float maxDrift = 0.8f;
        [SerializeField] private Sprite burnIcon;
        [SerializeField] private Sprite poisonIcon;
        [SerializeField] private Sprite regenIcon;
        [SerializeField] private Sprite rotIcon;
        [Tooltip("Simgenin yüksekliği (birim) ve yazıyla arası.")]
        [SerializeField] private float iconHeight = 0.3f;
        [SerializeField] private float iconGap = 0.05f;

        private readonly List<Entry> active = new List<Entry>();
        private readonly Stack<TextMeshPro> pool = new Stack<TextMeshPro>();
        private readonly Dictionary<TextMeshPro, SpriteRenderer> icons = new Dictionary<TextMeshPro, SpriteRenderer>();

        private struct Entry
        {
            public TextMeshPro Text;
            public Vector3 Origin;
            public float Drift;
            public float Scale;
            public float Time;
            public bool Critical;
            public Color Color;
            public SpriteRenderer Icon;
        }

        public TMP_FontAsset Font => font;
        public int ActiveCount => active.Count;

        public void Bind(TMP_FontAsset fontAsset) => font = fontAsset;

        public void SetIcons(Sprite burn, Sprite poison, Sprite regen, Sprite rot = null)
        {
            burnIcon = burn;
            poisonIcon = poison;
            regenIcon = regen;
            rotIcon = rot;
        }

        public Sprite RotIcon => rotIcon;

        private Sprite IconFor(DamageKind kind) =>
            kind == DamageKind.Burn ? burnIcon : kind == DamageKind.Poison ? poisonIcon : kind == DamageKind.Rot ? rotIcon : null;

        private void OnEnable()
        {
            Health.AnyDamaged += OnAnyDamaged;
            EnemyElite.AnyRegenerated += OnAnyRegenerated;
            Gameplay.Player.ElementMarks.AnyReacted += OnAnyReacted;
        }

        private void OnDisable()
        {
            Health.AnyDamaged -= OnAnyDamaged;
            EnemyElite.AnyRegenerated -= OnAnyRegenerated;
            Gameplay.Player.ElementMarks.AnyReacted -= OnAnyReacted;
        }

        /// <summary>Büyücünün tepkimesi: düşmanın tepesinde büyük, elementin renginde "BUHAR!".</summary>
        private void OnAnyReacted(Health target, Gameplay.Player.MagicElement reaction)
        {
            if (target == null)
                return;
            Show(HeadOf(target) + Vector3.up * 0.35f, ReactionText(reaction),
                Gameplay.Player.MageCasting.ElementColor(reaction), true, null);
        }

        public static string ReactionText(Gameplay.Player.MagicElement reaction) =>
            Core.Localization.Loc.Get("reaction." + reaction.ToString().ToLowerInvariant());

        private void OnAnyRegenerated(Health target, int healed) => ShowHeal(HeadOf(target), healed);

        private void OnAnyDamaged(Health target, DamageInfo hit, int dealt)
        {
            if (dealt <= 0)
                return;
            if (DamageNumberStyle.HasIcon(hit.Kind))
                Show(HeadOf(target), dealt, false, hit.Kind);
            else if (target.Faction == Faction.Player)
                // Oyuncunun aldığı hasar: kırmızı "-N".
                Show(HeadOf(target), DamageNumberStyle.PlayerHurtText(dealt), DamageNumberStyle.PlayerHurtColor, false, null);
            else if (target.Faction == Faction.Enemy && target.GetComponent<SecretWall>() == null &&
                     target.GetComponent<HiddenChest>() == null && target.GetComponent<BreakableProp>() == null)
            {
                var amount = DamageNumberStyle.ShownAmount(hit.Amount, dealt);
                Show(HeadOf(target), DamageNumberStyle.TextFor(amount, hit.IsCritical),
                    DamageNumberStyle.ColorFor(amount, hit.IsCritical, hit.Type), hit.IsCritical, null);
            }
        }

        /// <summary>Verilen noktada bir hasar yazısı başlatır (yanma ve zehirde yanında simgesi).</summary>
        public void Show(Vector3 position, int amount, bool critical, DamageKind kind = DamageKind.Hit) =>
            Show(position, DamageNumberStyle.TextFor(amount, critical), DamageNumberStyle.ColorFor(amount, critical, kind),
                critical, IconFor(kind));

        /// <summary>Yeşil "+N" can yazısı, yanında su damlası.</summary>
        public void ShowHeal(Vector3 position, int amount) =>
            Show(position, DamageNumberStyle.HealText(amount), DamageNumberStyle.HealColor, false, regenIcon);

        private void Show(Vector3 position, string label, Color color, bool critical, Sprite iconSprite)
        {
            var text = pool.Count > 0 ? pool.Pop() : CreateText();
            text.gameObject.SetActive(true);
            text.text = label;
            var icon = PlaceIcon(text, iconSprite);

            var entry = new Entry
            {
                Text = text,
                Origin = position,
                Drift = Random.Range(-maxDrift, maxDrift),
                Scale = DamageNumberStyle.BaseScale(critical),
                Critical = critical,
                Color = color,
                Icon = icon,
            };
            Apply(entry);
            active.Add(entry);
        }

        private void Update()
        {
            for (var i = active.Count - 1; i >= 0; i--)
            {
                var entry = active[i];
                entry.Time += Time.deltaTime;
                if (entry.Time >= DamageNumberStyle.Lifetime)
                {
                    entry.Text.gameObject.SetActive(false);
                    pool.Push(entry.Text);
                    active.RemoveAt(i);
                    continue;
                }
                Apply(entry);
                active[i] = entry;
            }
        }

        private static void Apply(Entry entry)
        {
            var position = entry.Origin + (Vector3)DamageNumberStyle.Offset(entry.Time, entry.Drift);
            // Kritik vuruş ilk anlarda titrer.
            if (entry.Critical && entry.Time < DamageNumberStyle.CritShakeSeconds)
                position += (Vector3)(Random.insideUnitCircle * 0.06f);

            entry.Text.transform.position = position;
            entry.Text.transform.localScale = Vector3.one * (entry.Scale * DamageNumberStyle.PopScale(entry.Time) * Core.MobileTuning.WorldTextScale);
            var color = entry.Color;
            color.a = DamageNumberStyle.Alpha(entry.Time);
            entry.Text.color = color;
            if (entry.Icon != null)
                entry.Icon.color = new Color(1f, 1f, 1f, color.a);
        }

        /// <summary>Simgeyi yazının sağına koyar; simge yoksa gizler. Gösterilen simgeyi döner.</summary>
        private SpriteRenderer PlaceIcon(TextMeshPro text, Sprite sprite)
        {
            var icon = icons[text];
            icon.enabled = sprite != null;
            if (sprite == null)
                return null;

            icon.sprite = sprite;
            var size = sprite.bounds.size;
            var scale = size.y > 0f ? iconHeight / size.y : 1f;
            icon.transform.localScale = Vector3.one * scale;
            var width = text.GetPreferredValues(text.text).x;
            icon.transform.localPosition = new Vector3(width * 0.5f + iconGap + size.x * scale * 0.5f, 0f, 0f);
            return icon;
        }

        private TextMeshPro CreateText()
        {
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMeshPro>();
            if (font != null)
                text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.sortingOrder = sortingOrder;
            text.rectTransform.sizeDelta = new Vector2(4f, 1f);

            var icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(go.transform, false);
            icon.sortingOrder = sortingOrder;
            icon.enabled = false;
            icons[text] = icon;
            return text;
        }

        private Vector3 HeadOf(Health target)
        {
            // Çarpıştırıcının tepesi; yoksa nesnenin biraz üstü.
            var collider = target.GetComponent<Collider2D>();
            var top = collider != null ? collider.bounds.max.y : target.transform.position.y + 0.5f;
            return new Vector3(target.transform.position.x, top + headOffset, 0f);
        }
    }
}
