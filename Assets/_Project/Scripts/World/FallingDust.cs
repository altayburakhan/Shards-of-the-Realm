using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Gizli duvardan dökülen toz zerresi: aşağı süzülür, söner, silinir.</summary>
    public class FallingDust : MonoBehaviour
    {
        private float seconds;
        private float drop;
        private float elapsed;
        private Vector3 start;
        private SpriteRenderer spriteRenderer;

        public void Begin(float lifetime, float distance)
        {
            seconds = Mathf.Max(0.05f, lifetime);
            drop = distance;
            start = transform.position;
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            var t = elapsed / seconds;
            transform.position = start + Vector3.down * (drop * t * t);
            if (spriteRenderer != null)
            {
                var color = spriteRenderer.color;
                color.a = Mathf.Clamp01(1f - t) * 0.9f;
                spriteRenderer.color = color;
            }
            if (t >= 1f)
                Destroy(gameObject);
        }
    }
}
