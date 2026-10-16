using System;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Oyuncu değince bir kez açılan sandık. Görseli açık sandığa döner ve Opened olayını yayar;
    /// run buna yükseltme seçimiyle karşılık verir (sandıktan parşömen çıkmaz).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Chest : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite openSprite;

        public event Action<Chest> Opened;

        public bool IsOpened { get; private set; }
        public Sprite OpenSprite => openSprite;

        public void Configure(SpriteRenderer renderer, Sprite openedSprite)
        {
            spriteRenderer = renderer;
            openSprite = openedSprite;
        }

        /// <summary>Kapalıysa açar ve true döner; zaten açıksa hiçbir şey yapmaz.</summary>
        public bool Open()
        {
            if (IsOpened)
                return false;

            IsOpened = true;
            if (spriteRenderer != null && openSprite != null)
                spriteRenderer.sprite = openSprite;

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
            if (ExitPortal.IsPlayer(other))
                Open();
        }
    }
}
