using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yere dikilmiş Meteorit Kalkan: düşmanları durdurur (katı çarpıştırıcı). Canı vardır; düşman vuruşları ve ona
    /// dayanan düşmanlar canını azaltır, biterse yıkılır ve kalkan yere düşer. Oyuncu yanına gelip E ile geri alır.
    /// Sahibi ShieldWallPlacer'dır (oyuncudaki).
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(Health))]
    public class ShieldWall : MonoBehaviour, IInteractable
    {
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private TextMeshPro prompt;
        [Tooltip("Duvara dayanan her düşmanın verdiği hasar.")]
        [SerializeField] private int contactDamage = 4;
        [Tooltip("Dayanan düşmanın hasar aralığı (sn).")]
        [SerializeField] private float contactInterval = 0.5f;

        private readonly Dictionary<Health, float> nextContact = new Dictionary<Health, float>();
        private Health health;
        private ShieldWallPlacer owner;

        public EquipmentDefinition Item { get; private set; }
        public Health Health => health != null ? health : health = GetComponent<Health>();
        public int ContactDamage => contactDamage;
        public bool IsFocused { get; private set; }
        public bool CanInteract => Item != null && isActiveAndEnabled && !Health.IsDead;
        public Vector2 Position => transform.position;
        public string PromptText => Item != null ? string.Format(EquipmentPickup.PromptFormat, Item.displayName) : string.Empty;

        public event Action<ShieldWall> Broken;

        public void Configure(SpriteRenderer iconRenderer, TextMeshPro promptText)
        {
            icon = iconRenderer;
            prompt = promptText;
        }

        /// <summary>Duvara dönüşen kalkanı ve sahibini ayarlar (görsel: kalkanın ön yüzü; ShowHeld elde göründüğü gibi yapar).</summary>
        public void Place(EquipmentDefinition item, ShieldWallPlacer placer)
        {
            Item = item;
            owner = placer;
            if (icon != null)
                icon.sprite = EquipmentPickup.IconOf(item);
            if (prompt != null)
                prompt.text = PromptText;
        }

        /// <summary>Elde tutulduğu gibi görünür: kalkanın o yöndeki görünüşü, aynalaması ve açısı.</summary>
        public void ShowHeld(Sprite sprite, bool flip, float angle)
        {
            if (icon == null || sprite == null)
                return;
            icon.sprite = sprite;
            icon.flipX = flip;
            icon.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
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

        private void OnCollisionStay2D(Collision2D collision) =>
            TryContact(collision.collider.GetComponentInParent<Health>(), Time.time);

        private void OnDied()
        {
            Broken?.Invoke(this);
            if (owner != null)
                owner.OnWallBroken(this);
        }
    }
}
