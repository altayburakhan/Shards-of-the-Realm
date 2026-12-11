using System;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yerde duran özellik küresi (Dusman_Listesi.txt "Özellik": elitten %1, boss'tan her zaman): oyuncu üstünden geçince
    /// bir kez alınır (Collected), oyun durur ve yükseltme seçimi açılır (DungeonRun). Düşmandan düşerken (DropToss) yere
    /// inene kadar alınamaz. Dikkat çeksin diye hafifçe yukarı aşağı süzülür.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class UpgradeOrbPickup : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float bobHeight = 0.1f;
        [SerializeField] private float bobSpeed = 2.5f;

        public event Action<UpgradeOrbPickup> Collected;

        public bool IsCollected { get; private set; }
        /// <summary>Savrulma sürüyorsa false.</summary>
        public bool CanCollect => !IsCollected && (!TryGetComponent(out DropToss toss) || toss.Landed);

        public void Configure(Transform visualChild) => visual = visualChild;

        /// <summary>Alınmadıysa alır ve true döner.</summary>
        public bool Collect()
        {
            if (!CanCollect)
                return false;
            IsCollected = true;
            SfxPlayer.Play(SfxId.PowerOrb, transform.position);
            Collected?.Invoke(this);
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
                Collect();
        }

        private void OnTriggerStay2D(Collider2D other) => OnTriggerEnter2D(other);
    }
}
