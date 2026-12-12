using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yerde duran can iksiri: oyuncu üstünden geçince kemerine girer (PotionBelt) ve kaybolur; kemer doluysa yerde kalır.
    /// Düşerken (DropToss) yere inene kadar alınamaz. Hafifçe yukarı aşağı süzülür.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PotionPickup : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float bobHeight = 0.06f;
        [SerializeField] private float bobSpeed = 3f;

        public bool IsCollected { get; private set; }
        public bool CanCollect => !IsCollected && (!TryGetComponent(out DropToss toss) || toss.Landed);

        public void Configure(Transform visualChild) => visual = visualChild;

        /// <summary>
        /// Kemer dolu değilse alır ve true döner. Telefonda (SHA-233) kemere girmez, hemen içilir; can doluysa yerde kalır.
        /// </summary>
        public bool Collect(GameObject player)
        {
            var belt = player != null ? player.GetComponentInParent<PotionBelt>() : null;
            if (!CanCollect || belt == null)
                return false;
            if (PotionBelt.DrinksOnPickup ? belt.DrinkNow() <= 0 : !belt.TryAdd())
                return false;
            IsCollected = true;
            SfxPlayer.Play(SfxId.ItemPickup, transform.position);
            gameObject.SetActive(false);
            return true;
        }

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
                Collect(other.gameObject);
        }

        private void OnTriggerStay2D(Collider2D other) => OnTriggerEnter2D(other);
    }
}
