using System;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Oyuncu değince (OpenOnTouch kapalıysa yalnızca Open ile, ör. görünmez sandık) bir kez açılan sandık. Görseli açık sandığa döner ve Opened olayını yayar;
    /// run buna yükseltme seçimiyle karşılık verir (sandıktan parşömen çıkmaz).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Chest : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite openSprite;

        public event Action<Chest> Opened;

        public bool IsOpened { get; private set; }
        /// <summary>Kilitliyse açılmaz (Korunan Hazine: muhafızı ölene kadar).</summary>
        public bool Locked { get; set; }
        /// <summary>Oyuncu değince açılır mı? Görünmez sandıkta kapalı: kılıç vuruşuyla açılır (HiddenChest).</summary>
        public bool OpenOnTouch { get; set; } = true;
        public Sprite OpenSprite => openSprite;

        public void Configure(SpriteRenderer renderer, Sprite openedSprite)
        {
            spriteRenderer = renderer;
            openSprite = openedSprite;
        }

        /// <summary>Kapalıysa açar ve true döner; zaten açıksa hiçbir şey yapmaz.</summary>
        public bool Open()
        {
            if (IsOpened || Locked)
                return false;
            // Mimik sandık ilk açılma isteğinde canlanır, açılmaz.
            if (TryGetComponent(out MimicChest mimic) && mimic.TryReveal())
                return false;

            IsOpened = true;
            if (spriteRenderer != null && openSprite != null)
                spriteRenderer.sprite = openSprite;

            SfxPlayer.Play(SfxId.ChestOpen, transform.position);
            Opened?.Invoke(this);
            return true;
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (OpenOnTouch && ExitPortal.IsPlayer(other))
                Open();
        }
    }
}
