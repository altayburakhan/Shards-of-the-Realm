using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using TMPro;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Düşmanlar hasar alınca tepelerinde piksel fontlu, konturlu, zıplayan hasar yazısı çıkarır.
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

        private readonly List<Entry> active = new List<Entry>();
        private readonly Stack<TextMeshPro> pool = new Stack<TextMeshPro>();

        private struct Entry
        {
            public TextMeshPro Text;
            public Vector3 Origin;
            public float Drift;
            public float Scale;
            public float Time;
            public bool Critical;
            public Color Color;
        }

        public TMP_FontAsset Font => font;
        public int ActiveCount => active.Count;

        public void Bind(TMP_FontAsset fontAsset) => font = fontAsset;

        private void OnEnable() => Health.AnyDamaged += OnAnyDamaged;

        private void OnDisable() => Health.AnyDamaged -= OnAnyDamaged;

        private void OnAnyDamaged(Health target, DamageInfo hit, int dealt)
        {
            if (dealt > 0 && target.Faction == Faction.Enemy && target.GetComponent<SecretWall>() == null &&
                target.GetComponent<HiddenChest>() == null)
                Show(HeadOf(target), DamageNumberStyle.ShownAmount(hit.Amount, dealt), hit.IsCritical);
        }

        /// <summary>Verilen noktada bir hasar yazısı başlatır.</summary>
        public void Show(Vector3 position, int amount, bool critical)
        {
            var text = pool.Count > 0 ? pool.Pop() : CreateText();
            text.gameObject.SetActive(true);
            text.text = DamageNumberStyle.TextFor(amount, critical);

            var entry = new Entry
            {
                Text = text,
                Origin = position,
                Drift = Random.Range(-maxDrift, maxDrift),
                Scale = DamageNumberStyle.BaseScale(critical),
                Critical = critical,
                Color = DamageNumberStyle.ColorFor(amount, critical),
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
            entry.Text.transform.localScale = Vector3.one * (entry.Scale * DamageNumberStyle.PopScale(entry.Time));
            var color = entry.Color;
            color.a = DamageNumberStyle.Alpha(entry.Time);
            entry.Text.color = color;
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
