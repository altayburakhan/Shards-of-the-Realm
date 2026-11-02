using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Yankılı Kılıç'ın hayalet yankısı (Lanetli Şövalye): kılıç indikten sonra aynı koniye mor bir yankı iner. Koni
    /// delay boyunca dolar, dolunca içindeki oyuncuya bir kez vurur ve söner. Kaçıp hemen geri dalan yakalanır.
    /// </summary>
    public class SlashEcho : MonoBehaviour
    {
        public static readonly Color EchoColor = new Color(0.62f, 0.25f, 0.95f, 1f);
        private const float FadeSeconds = 0.2f;
        private const float MinAlpha = 0.08f;
        private const float MaxAlpha = 0.5f;

        private readonly List<Health> hits = new List<Health>();
        private SpriteRenderer sprite;
        private Vector2 origin;
        private Vector2 direction;
        private float reach;
        private float arc;
        private int damage;
        private float knockback;
        private GameObject source;
        private float delay;
        private float elapsed;
        private bool struck;
        private KnightVfx vfx;

        public bool HasStruck => struck;

        public static SlashEcho Create(Vector2 origin, Vector2 direction, float reach, float arc, float delay, int damage,
            float knockback, GameObject source, KnightVfx vfx = null)
        {
            var go = new GameObject("SlashEcho");
            go.transform.position = origin;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            go.transform.localScale = Vector3.one * reach;
            var echo = go.AddComponent<SlashEcho>();
            echo.origin = origin;
            echo.direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
            echo.reach = reach;
            echo.arc = arc;
            echo.delay = Mathf.Max(0.05f, delay);
            echo.damage = damage;
            echo.knockback = knockback;
            echo.source = source;
            echo.vfx = vfx;
            echo.sprite = go.AddComponent<SpriteRenderer>();
            echo.sprite.sprite = TelegraphShapes.Cone(arc);
            echo.sprite.sortingOrder = 2;
            echo.sprite.color = WithAlpha(MinAlpha);
            return echo;
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            if (!struck)
            {
                sprite.color = WithAlpha(Mathf.Lerp(MinAlpha, MaxAlpha, Mathf.Clamp01(elapsed / delay)));
                if (elapsed < delay)
                    return;
                struck = true;
                MeleeHitScanner.FindTargets(origin, direction, reach, arc, Faction.Player, hits);
                foreach (var target in hits)
                    target.TakeDamage(new DamageInfo(damage, direction, knockback, source));
                SfxPlayer.Play(SfxId.KnightEcho, origin);
                PlaySlash();
                return;
            }
            var fade = 1f - (elapsed - delay) / FadeSeconds;
            // PixelLab savurması oynuyorsa koni yalnızca hafifçe söner.
            var flash = vfx != null && KnightVfx.Has(vfx.echoSlash) ? MaxAlpha * 0.25f : MaxAlpha * 1.4f;
            sprite.color = WithAlpha(flash * Mathf.Clamp01(fade));
            if (fade <= 0f)
                Remove();
        }

        /// <summary>Yankı inerken hayalet kılıç savurması (PixelLab), koninin boyuna ölçekli.</summary>
        private void PlaySlash()
        {
            if (vfx == null || !KnightVfx.Has(vfx.echoSlash))
                return;
            var ppu = vfx.echoSlash[0].pixelsPerUnit;
            var scale = reach / (KnightVfx.EchoReachPixels / ppu);
            vfx.Play(vfx.echoSlash, origin, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, KnightVfx.EchoFps,
                Vector2.one * scale);
        }

        private static Color WithAlpha(float alpha) => new Color(EchoColor.r, EchoColor.g, EchoColor.b, alpha);

        private void Remove()
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void Update() => Tick(Time.deltaTime);
    }
}
