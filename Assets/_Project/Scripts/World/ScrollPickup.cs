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
    /// Görseli dikkat çeksin diye hafifçe yukarı aşağı süzülür.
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

        /// <summary>Parşömen türünün rengi (HUD sayacıyla aynı); parıltısı da o renkte.</summary>
        public void Tint(Color color)
        {
            var renderer = GetComponentInChildren<SpriteRenderer>(true);
            if (renderer != null)
                renderer.color = color;
            var glow = GetComponentInChildren<Light2D>(true);
            if (glow != null)
                glow.color = color;
        }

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

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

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
