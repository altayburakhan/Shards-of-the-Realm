using System;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yerde duran parşömen. Oyuncu üstünden geçince bir kez alınır (Collected) ve kaybolur.
    /// Düşmandan düşerken (DropToss) yere inene kadar alınamaz.
    /// Görseli türün simgesidir (birleştirme ekranındakiyle aynı) ve dikkat çeksin diye hafifçe yukarı aşağı süzülür.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ScrollPickup : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float bobHeight = 0.08f;
        [SerializeField] private float bobSpeed = 3f;

        public event Action<ScrollPickup> Collected;

        public ScrollDefinition Scroll { get; set; }
        public bool IsCollected { get; private set; }
        /// <summary>Savrulma sürüyorsa false.</summary>
        public bool CanCollect => !IsCollected && (!TryGetComponent(out DropToss toss) || toss.Landed);

        public void Configure(Transform visualChild) => visual = visualChild;

        /// <summary>
        /// Parşömeni türüyle gösterir: görsel türün simgesi (ScrollDefinition.icon, birleştirme ekranındakiyle aynı),
        /// parıltı türün renginde (HUD sayacıyla aynı). Simgesi yoksa genel parşömen o renge boyanır.
        /// </summary>
        public void Show(ScrollDefinition scroll)
        {
            Scroll = scroll;
            var color = ScrollPalette.PickupTint(scroll != null ? scroll.id : null);
            var renderer = GetComponentInChildren<SpriteRenderer>(true);
            if (renderer != null)
            {
                var icon = scroll != null ? scroll.icon : null;
                if (icon != null)
                {
                    renderer.sprite = icon;
                    renderer.color = Color.white;
                    // Simge arayüz için çizildi (32 piksel = 2 karo); yerde 1 karo boyunda.
                    // Telefonda (SHA-218) kök ganimet boyuyla büyür ama simge küçük: görünen ~0,7 karo, alma alanı yine geniş.
                    var size = Core.MobileTuning.Active ? Core.MobileTuning.ScrollIconWorldSize : IconWorldSize;
                    renderer.transform.localScale = Vector3.one * (size / Mathf.Max(icon.bounds.size.x, icon.bounds.size.y));
                }
                else
                    renderer.color = color;
            }
            var glow = GetComponentInChildren<Light2D>(true);
            if (glow != null)
                glow.color = color;
        }

        /// <summary>Yerdeki simgenin boyu (birim = karo).</summary>
        public const float IconWorldSize = 1f;

        /// <summary>Alınmadıysa alır ve true döner.</summary>
        public bool Collect()
        {
            if (!CanCollect)
                return false;

            IsCollected = true;
            SfxPlayer.Play(SfxId.ScrollPickup, transform.position);
            Collected?.Invoke(this);
            gameObject.SetActive(false);
            return true;
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            // Telefonda yerdeki ganimet daha iri (SHA-201).
            transform.localScale *= Core.MobileTuning.LootScale;
        }

        private void Update()
        {
            if (visual != null)
                visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobHeight, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ExitPortal.IsPlayer(other))
                Collect();
        }

        // Düşmandan düşen parşömen tam oyuncunun altında doğarsa.
        private void OnTriggerStay2D(Collider2D other) => OnTriggerEnter2D(other);
    }
}
