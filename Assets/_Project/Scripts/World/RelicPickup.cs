using System;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Kayıp Yadigâr (Keşif Parşömeni): çıkmaz uçta duran, altın ışıkla parlayıp süzülen kadim eşya. Oyuncu üstünden
    /// geçince alınır (Collected) ve kaybolur; gücünü (RelicBonus) RoomRuleDirector run boyunca oyuncuya ekler.
    /// Görseli gücüne göre: sandalet (hız), kabza (hasar), muska (can). Saklı Zenginlik'te harita parçasıdır (güç vermez,
    /// altın verir; üçü saklı sandığın yerini gösterir).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RelicPickup : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Güçlerin görselleri, RelicBonus sırasıyla.")]
        [SerializeField] private Sprite[] sprites = new Sprite[0];
        [SerializeField] private Sprite fragmentSprite;
        [SerializeField] private float bobHeight = 0.1f;
        [SerializeField] private float bobSpeed = 2.5f;

        public event Action<RelicPickup> Collected;

        public RelicBonus Bonus { get; private set; }
        public bool IsCollected { get; private set; }
        /// <summary>Harita parçası mı (Saklı Zenginlik)?</summary>
        public bool IsFragment { get; private set; }

        public void Configure(SpriteRenderer renderer, Sprite[] bonusSprites, Sprite mapFragment = null)
        {
            body = renderer;
            sprites = bonusSprites ?? new Sprite[0];
            fragmentSprite = mapFragment;
        }

        /// <summary>Harita parçası yapar: görseli değişir, güç yerine altın verir.</summary>
        public void MakeFragment()
        {
            IsFragment = true;
            if (body != null && fragmentSprite != null)
                body.sprite = fragmentSprite;
        }

        public void Setup(RelicBonus bonus)
        {
            Bonus = bonus;
            var index = (int)bonus;
            if (body != null && index < sprites.Length && sprites[index] != null)
                body.sprite = sprites[index];
        }

        /// <summary>Alınmadıysa alır ve true döner.</summary>
        public bool Collect()
        {
            if (IsCollected)
                return false;
            IsCollected = true;
            SfxPlayer.Play(SfxId.SecretReveal, transform.position);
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
            if (body != null)
                body.transform.localPosition = new Vector3(0f, 0.15f + Mathf.Sin(Time.time * bobSpeed) * bobHeight, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ExitPortal.IsPlayer(other))
                Collect();
        }
    }
}
