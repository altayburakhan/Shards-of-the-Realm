using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yere dikilmiş Meteorit Kalkan: kalkan, kristalleri parlayan bir göktaşı barikatına dönüşür (kendi çizimi; yoksa
    /// kalkanın simgesi). Düşmanları durdurur (katı çarpıştırıcı). Canı vardır; düşman vuruşları ve ona
    /// dayanan düşmanlar canını azaltır, biterse yıkılır ve kalkan yere düşer. Oyuncu yanına gelip E ile ya da R ile
    /// geri alır. Sahibi ShieldWallPlacer'dır (oyuncudaki).
    /// Kalkanın tieri: maviden itibaren çevresindeki düşmanlar yavaşlar; morda 2, turuncuda 4 birimlik set olur (nişan
    /// yönüne dik, yan yana barikatlar); turuncuda Meteorit Kılıç'ın tuzak patlaması duvarı da patlatır, kalkan ele döner.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(Health))]
    public class ShieldWall : MonoBehaviour, IInteractable, IBlastReactive, INoAutoInteract, Gameplay.Player.ICalmAutoInteract
    {
        /// <summary>Yavaşlatma bu aralıkla yenilenir (sn); etkisi biraz daha uzun sürer ki kesilmesin.</summary>
        public const float SlowInterval = 0.25f;
        /// <summary>Dikey sette barikatların arası (birim; taşlar üst üste biner).</summary>
        public const float VerticalSpacing = 0.55f;

        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private TextMeshPro prompt;
        [Tooltip("Dikilince görünen duvar (göktaşı barikatı). Boşsa kalkanın simgesi.")]
        [SerializeField] private Sprite wallSprite;
        [Tooltip("Duvara dayanan her düşmanın verdiği hasar.")]
        [SerializeField] private int contactDamage = 4;
        [Tooltip("Dayanan düşmanın hasar aralığı (sn).")]
        [SerializeField] private float contactInterval = 0.5f;

        private readonly Dictionary<Health, float> nextContact = new Dictionary<Health, float>();
        private readonly List<SpriteRenderer> segments = new List<SpriteRenderer>();
        private static readonly Collider2D[] SlowHits = new Collider2D[32];
        private Health health;
        private ShieldWallPlacer owner;
        private float nextSlow;

        /// <summary>Duvarın genişliği (birim) ve nişana dik dizilişi (dikey mi).</summary>
        public float Width { get; private set; } = ShieldWallPlacer.WallSize.x;
        public bool Vertical { get; private set; }
        /// <summary>Barikat sayısı (geniş sette birden fazla).</summary>
        public int SegmentCount => Mathf.Max(1, segments.Count);
        /// <summary>Çevresindeki düşmanların yavaşlaması ve alanın duvardan uzaklığı.</summary>
        public float Slow => Item != null ? Item.EffectValue(EquipmentEffect.WallSlow, ItemTier) : 0f;
        public float SlowRadius => Item != null ? Item.EffectValue(EquipmentEffect.WallSlowRadius, ItemTier) : 0f;
        /// <summary>Kılıcın tuzak patlamasıyla patlar mı (turuncu)?</summary>
        public bool Explodes => Item != null && Item.EffectValue(EquipmentEffect.WallExplodes, ItemTier) > 0f;

        public EquipmentDefinition Item { get; private set; }
        public EquipmentTier ItemTier { get; private set; }
        public int ItemLevel { get; private set; } = Gameplay.Equipment.ItemLevel.Max;
        public Health Health => health != null ? health : health = GetComponent<Health>();
        public int ContactDamage => contactDamage;
        public bool IsFocused { get; private set; }
        public bool CanInteract => Item != null && !IsEcho && isActiveAndEnabled && !Health.IsDead;

        /// <summary>
        /// Telefondaki yansıma duvar (SHA-228): kalkan elde kalır, duvar süresi dolunca kaybolur; alınmaz, yıkılınca bir şey
        /// düşmez. Oyuncu içinden geçer.
        /// </summary>
        public bool IsEcho { get; set; }
        public Vector2 Position => transform.position;
        public string PromptText => Item != null
            ? string.Format(EquipmentPickup.PromptFormat, EquipmentTiers.Colored(Item.Name, ItemTier))
            : string.Empty;

        public event Action<ShieldWall> Broken;

        public void Configure(SpriteRenderer iconRenderer, TextMeshPro promptText, Sprite wall = null)
        {
            icon = iconRenderer;
            prompt = promptText;
            wallSprite = wall;
        }

        /// <summary>
        /// Duvara dönüşen kalkanı ve sahibini ayarlar; görünüş göktaşı barikatı. width tek barikattan genişse set olur:
        /// yatayda yan yana, dikeyde üst üste barikatlar; çarpıştırıcı setin boyunca.
        /// </summary>
        public void Place(EquipmentDefinition item, EquipmentTier tier, ShieldWallPlacer placer, float width = 0f,
            bool vertical = false, int level = Gameplay.Equipment.ItemLevel.Max)
        {
            Item = item;
            ItemTier = tier;
            ItemLevel = level;
            owner = placer;
            Width = Mathf.Max(ShieldWallPlacer.WallSize.x, width);
            Vertical = vertical && Width > ShieldWallPlacer.WallSize.x;
            if (icon != null)
                icon.sprite = wallSprite != null ? wallSprite : EquipmentPickup.IconOf(item);
            if (prompt != null)
                prompt.text = PromptText;
            BuildSegments();
        }

        /// <summary>Setin çarpışma boyutu: yatayda genişlik × derinlik, dikeyde barikat genişliği × uzunluk.</summary>
        public static Vector2 FootprintOf(float width, bool vertical)
        {
            var size = ShieldWallPlacer.WallSize;
            width = Mathf.Max(size.x, width);
            return vertical && width > size.x ? new Vector2(size.x, width) : new Vector2(width, size.y);
        }

        private void BuildSegments()
        {
            foreach (var extra in segments)
            {
                if (extra != null && extra != icon)
                    DestroyObject(extra.gameObject);
            }
            segments.Clear();
            if (TryGetComponent(out BoxCollider2D box))
                box.size = FootprintOf(Width, Vertical);
            if (icon == null)
                return;

            var baseX = icon.transform.localPosition.x;
            var baseY = icon.transform.localPosition.y;
            var count = Vertical
                ? Mathf.Max(1, Mathf.CeilToInt((Width - ShieldWallPlacer.WallSize.y) / VerticalSpacing) + 1)
                : Mathf.Max(1, Mathf.CeilToInt(Width / ShieldWallPlacer.WallSize.x));
            for (var i = 0; i < count; i++)
            {
                var segment = i == 0 ? icon : Instantiate(icon, icon.transform.parent);
                var t = count == 1 ? 0.5f : i / (count - 1f);
                if (Vertical)
                {
                    // Üstten alta: alttakiler önde çizilir.
                    var span = Width - ShieldWallPlacer.WallSize.y;
                    segment.transform.localPosition = new Vector3(baseX, baseY + span / 2f - span * t, 0f);
                    segment.sortingOrder = icon.sortingOrder + i;
                }
                else
                {
                    var span = Width - ShieldWallPlacer.WallSize.x;
                    segment.transform.localPosition = new Vector3(-span / 2f + span * t, baseY, 0f);
                }
                segments.Add(segment);
            }
        }

        private static void DestroyObject(GameObject target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }

        /// <summary>Çevresindeki düşmanları yavaşlatır (yavaşlatma yoksa bir şey yapmaz); yavaşlatılan sayısını döner.</summary>
        public int SlowNearby()
        {
            var slow = Slow;
            if (slow <= 0f || Health.IsDead)
                return 0;
            var area = FootprintOf(Width, Vertical) + Vector2.one * (SlowRadius * 2f);
            var count = Physics2D.OverlapBox(transform.position, area, 0f, ContactFilter2D.noFilter, SlowHits);
            var slowed = 0;
            for (var i = 0; i < count; i++)
            {
                var target = SlowHits[i] != null ? SlowHits[i].GetComponentInParent<Health>() : null;
                if (target == null || target.IsDead || target.Faction != Faction.Enemy || target == Health)
                    continue;
                if (Chill.Apply(target, slow, SlowInterval * 2f) != null)
                    slowed++;
            }
            return slowed;
        }

        /// <summary>Tuzak patlaması değdi: turuncuda duvar da patlar, kalkan sahibine döner.</summary>
        public bool ReactToBlast()
        {
            if (!Explodes || Health.IsDead || !isActiveAndEnabled)
                return false;
            if (owner != null)
                owner.Detonate(this);
            return true;
        }

        public SpriteRenderer Icon => icon;

        public void SetFocused(bool focused)
        {
            IsFocused = focused;
            if (prompt != null)
                prompt.gameObject.SetActive(focused);
        }

        public void Interact(GameObject player)
        {
            if (CanInteract && owner != null)
                owner.Retrieve(this);
        }

        /// <summary>Dayanan düşmanın hasarı: her contactInterval'da bir (zaman testlerde verilebilir).</summary>
        public bool TryContact(Health enemy, float now)
        {
            if (enemy == null || enemy.IsDead || enemy.Faction != Faction.Enemy || Health.IsDead)
                return false;
            if (nextContact.TryGetValue(enemy, out var next) && now < next)
                return false;
            nextContact[enemy] = now + contactInterval;
            var direction = (Vector2)(transform.position - enemy.transform.position);
            Health.TakeDamage(new DamageInfo(contactDamage, direction.normalized, 0f, enemy.gameObject));
            return true;
        }

        private void Awake()
        {
            SetFocused(false);
            Health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (health != null)
                health.Died -= OnDied;
        }

        private void Update()
        {
            if (Time.time < nextSlow)
                return;
            nextSlow = Time.time + SlowInterval;
            SlowNearby();
        }

        private void OnCollisionStay2D(Collision2D collision) =>
            TryContact(collision.collider.GetComponentInParent<Health>(), Time.time);

        private void OnDied()
        {
            SfxPlayer.Play(SfxId.Breakable, transform.position);
            Broken?.Invoke(this);
            if (owner != null)
                owner.OnWallBroken(this);
        }
    }
}
