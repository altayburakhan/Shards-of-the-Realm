using System;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>Büyünün düşmana değmesinin sonucu.</summary>
    public enum MarkOutcome
    {
        /// <summary>İz bırakılmadı (izsiz element).</summary>
        None,
        /// <summary>Yeni iz bırakıldı (ya da eskisinin yerine geçti).</summary>
        Marked,
        /// <summary>Aynı element ikinci kez: iz güçlendi (Yanık iki kat yanar, Islak donar...).</summary>
        Strengthened,
        /// <summary>İz başka elementle buluştu: tepkime (iz harcandı).</summary>
        Reacted,
    }

    /// <summary>
    /// Düşmandaki element izi (büyücü): elementli büyü MarkSeconds'lık iz bırakır (Yanık, Islak, Yüklü, Toprakta, Zehirli).
    /// İz taşıyan düşmana başka element değince türetme tablosundaki tepkime olur ve iz harcanır (ıslak düşmana ateş =
    /// Buhar); aynı element gelirse iz güçlenir ve tazelenir. Elementli elitler kendi izini kalıcı taşır (ateş eliti Yanık,
    /// su eliti Islak, hava eliti Yüklü, toprak eliti Toprakta): tepkimeden sonra iz EliteRechargeSeconds sonra geri gelir.
    /// Başının üstünde izin küçük küresi görünür.
    /// </summary>
    public class ElementMarks : MonoBehaviour
    {
        public const float MarkSeconds = 5f;
        public const float EliteRechargeSeconds = 5f;

        /// <summary>Saat (testler elle verebilir).</summary>
        public static Func<float> Clock = () => Time.time;

        /// <summary>Herhangi bir düşmanda tepkime oldu: (düşman, tepkime). Hasar yazısı "BUHAR!" çıkarır.</summary>
        public static event Action<Health, MagicElement> AnyReacted;

        private MagicElement? mark;
        private float until = float.NegativeInfinity;
        private float eliteReadyAt = float.NegativeInfinity;
        private SpriteRenderer icon;
        private SpriteRenderer body;
        private MagicElement? shown;

        /// <summary>Şu anki iz (yoksa null): kendi izi ya da elitin kalıcı izi.</summary>
        public MagicElement? Mark
        {
            get
            {
                if (mark.HasValue && Clock() < until)
                    return mark;
                return Clock() >= eliteReadyAt ? EliteMark : null;
            }
        }

        public bool Has(MagicElement element) => Mark == element;

        /// <summary>İzin kalan süresi (sn); elitin kalıcı izinde sonsuz, iz yoksa 0 (Sandbox "İzleri göster").</summary>
        public float Remaining
        {
            get
            {
                if (mark.HasValue && Clock() < until)
                    return until - Clock();
                return Mark.HasValue ? float.PositiveInfinity : 0f;
            }
        }

        private MagicElement? EliteMark
        {
            get
            {
                if (!TryGetComponent(out EnemyElite elite))
                    return null;
                return elite.Element switch
                {
                    Core.EliteElement.Fire => MagicElement.Fire,
                    Core.EliteElement.Water => MagicElement.Water,
                    Core.EliteElement.Air => MagicElement.Lightning,
                    Core.EliteElement.Earth => MagicElement.Earth,
                    _ => (MagicElement?)null,
                };
            }
        }

        public static ElementMarks On(Health target) =>
            target.TryGetComponent(out ElementMarks marks) ? marks : target.gameObject.AddComponent<ElementMarks>();

        public static bool HasMark(Component target, MagicElement element) =>
            target != null && target.TryGetComponent(out ElementMarks marks) && marks.Has(element);

        /// <summary>Büyünün bıraktığı iz: temel element ya da Zehir; türetilmiş diğerleri kökündeki temel elementin izini bırakır.</summary>
        public static MagicElement? MarkOf(MagicElement element) => element switch
        {
            MagicElement.Steam => MagicElement.Water,
            MagicElement.Magma => MagicElement.Fire,
            MagicElement.Storm => MagicElement.Lightning,
            MagicElement.Thunder => MagicElement.Lightning,
            MagicElement.Crystal => MagicElement.Earth,
            MagicElement.RotFlame => MagicElement.Poison,
            MagicElement.StormCloud => MagicElement.Lightning,
            MagicElement.Obsidian => MagicElement.Earth,
            MagicElement.Prism => MagicElement.Fire,
            _ => element,
        };

        /// <summary>
        /// Düşmana element değdi. Tepkime olursa reaction türetilen elementtir ve iz harcanır; aynı elementse iz güçlenir;
        /// değilse iz bırakılır (eski iz yeni elementle değişir).
        /// </summary>
        public MarkOutcome Receive(MagicElement element, out MagicElement reaction, float seconds = MarkSeconds)
        {
            reaction = default;
            var incoming = MarkOf(element);
            if (!incoming.HasValue)
                return MarkOutcome.None;
            var current = Mark;
            if (current == incoming)
            {
                Set(incoming.Value, seconds);
                return MarkOutcome.Strengthened;
            }
            var result = current.HasValue ? ElementRecipes.Combine(current.Value, incoming.Value) : null;
            if (result.HasValue)
            {
                reaction = result.Value;
                Consume();
                AnyReacted?.Invoke(GetComponent<Health>(), reaction);
                return MarkOutcome.Reacted;
            }
            Set(incoming.Value, seconds);
            return MarkOutcome.Marked;
        }

        /// <summary>
        /// İzsiz düşmana tepkime başlatmadan iz bırakır (Fırtına Kalbi: zincir Yüklü yapar). İz varsa dokunmaz; bırakıldıysa true.
        /// </summary>
        public bool Paint(MagicElement element, float seconds = MarkSeconds)
        {
            if (Mark.HasValue)
                return false;
            Set(element, seconds);
            return true;
        }

        /// <summary>İzi harcar (elitin kalıcı izi bir süre gelmez).</summary>
        public void Consume()
        {
            mark = null;
            until = float.NegativeInfinity;
            if (EliteMark.HasValue)
                eliteReadyAt = Clock() + EliteRechargeSeconds;
        }

        private void Set(MagicElement element, float seconds = MarkSeconds)
        {
            mark = element;
            until = Clock() + Mathf.Max(0.1f, seconds);
        }

        private void LateUpdate()
        {
            var now = Mark;
            if (now != shown)
            {
                shown = now;
                if (now.HasValue && icon == null)
                    icon = CreateIcon();
                if (icon != null)
                {
                    icon.enabled = now.HasValue;
                    if (now.HasValue)
                        icon.sprite = MageCasting.ElementIcon(now.Value);
                }
            }
            if (icon != null && icon.enabled)
                icon.transform.position = HeadPosition();
        }

        private SpriteRenderer CreateIcon()
        {
            body = GetComponentInChildren<SpriteRenderer>();
            var go = new GameObject("ElementMark");
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 40;
            go.transform.localScale = Vector3.one * (MageVfx.Icon(MagicElement.Fire) != null ? 0.55f : 1.3f);
            return renderer;
        }

        /// <summary>Başın biraz üstü (görselin sınırından).</summary>
        private Vector3 HeadPosition()
        {
            if (body != null)
                return new Vector3(body.bounds.center.x, body.bounds.max.y + 0.15f, 0f);
            return transform.position + Vector3.up * 0.9f;
        }
    }
}
