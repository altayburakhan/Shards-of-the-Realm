using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Güç küresi (Ametist Kalkanı): uçan yaratıktan düşer, yerde döner; oyuncu değince toplanır ve ona süreli rastgele bir
    /// güçlenme verir (EquipmentEffects.GrantPowerOrb). Bir süre alınmazsa söner.
    /// </summary>
    public class PowerOrb : MonoBehaviour
    {
        public const float PickupRadius = 0.6f;
        public const float Lifetime = 20f;
        public const float Fps = 10f;

        private EquipmentEffects owner;
        private SpriteRenderer spriteRenderer;
        private Sprite[] frames;
        private float spawnedAt;

        public static PowerOrb Spawn(EquipmentEffects owner, Vector2 at, Sprite[] frames, Material material)
        {
            var go = new GameObject("PowerOrb", typeof(SpriteRenderer));
            go.transform.position = at;
            var orb = go.AddComponent<PowerOrb>();
            orb.owner = owner;
            orb.frames = frames ?? new Sprite[0];
            orb.spriteRenderer = go.GetComponent<SpriteRenderer>();
            orb.spriteRenderer.sortingOrder = EquipmentVfx.SortingOrder;
            if (material != null)
                orb.spriteRenderer.sharedMaterial = material;
            if (orb.frames.Length > 0)
                orb.spriteRenderer.sprite = orb.frames[0];
            orb.spawnedAt = Time.time;
            return orb;
        }

        /// <summary>Oyuncu yakınsa toplanır (Update'ten; testlerde elle). Toplandıysa true.</summary>
        public bool TryCollect()
        {
            if (owner == null || Vector2.Distance(owner.transform.position, transform.position) > PickupRadius)
                return false;
            owner.GrantPowerOrb();
            SfxPlayer.Play(SfxId.PowerOrb, transform.position);
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
            return true;
        }

        private void Update()
        {
            if (frames.Length > 0)
                spriteRenderer.sprite = frames[Mathf.FloorToInt((Time.time - spawnedAt) * Fps) % frames.Length];
            if (TryCollect())
                return;
            if (Time.time - spawnedAt >= Lifetime)
                Destroy(gameObject);
        }
    }
}
