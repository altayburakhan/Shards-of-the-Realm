using System;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Gizli odanın kapısındaki kırılabilir duvar. Görünüşü haritadaki duvar karosudur (kapı hücresi kaya gibi çizilir);
    /// bu nesne vuruş alanı ve bir çatlak ipucu taşır: oyuncu yaklaşınca çatlak hafifçe nabız gibi atar ve ara ara
    /// içinden ince toz dökülür (dikkatli bakan fark eder; haritada oda kırılana kadar görünmez).
    /// Oyuncunun kılıcı "düşman" sandığı için vurulabilir (Health, Faction.Enemy, 1 can).
    /// Kırılınca Revealed olayını yayar (oda açılır) ve kendini yok eder.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Collider2D))]
    public class SecretWall : MonoBehaviour
    {
        public event Action<SecretWall> Revealed;
        /// <summary>Herhangi bir gizli duvar kırıldı (keşif ipucu).</summary>
        public static event Action<SecretWall> AnyRevealed;

        public bool IsRevealed { get; private set; }

        /// <summary>Oyuncu bu kadar birim yakınken ipucu canlanır; nabız periyodu (sn), toz aralığı (sn).</summary>
        public const float HintRadius = 4.5f;
        public const float PulseSeconds = 1.6f;
        public const float DustEvery = 1.4f;
        private const float MinAlpha = 0.55f;
        private const float DustFallSeconds = 0.9f;
        private const float DustDrop = 0.55f;

        private SpriteRenderer crack;
        private Transform player;
        private float nextDust;
        private float nextLook;
        private bool near;
        private static Sprite dustSprite;

        /// <summary>Oyuncu ipucunu canlandıracak kadar yakın mı (son bakışta)?</summary>
        public bool IsHinting => near;

        /// <summary>Çatlağın o anki saydamlığı: uzaktayken soluk, yakındayken nabız gibi atar.</summary>
        public static float CrackAlpha(bool playerNear, float time) =>
            playerNear ? Mathf.Lerp(MinAlpha + 0.2f, 1f, 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2f / PulseSeconds)) : MinAlpha;

        /// <summary>Duvarı kırar (kılıç vuruşu dışında, ör. testler veya ileride bomba).</summary>
        public void Reveal()
        {
            if (IsRevealed)
                return;

            IsRevealed = true;
            SfxPlayer.Play(SfxId.SecretReveal, transform.position);
            Revealed?.Invoke(this);
            AnyRevealed?.Invoke(this);
            Destroy(gameObject);
        }

        private void Awake()
        {
            var health = GetComponent<Health>();
            // Tek vuruşta kırılır; kılıç bunu düşman sayar ama düşmanlar oyuncuya vurduğu için ona dokunmaz.
            health.Configure(1, Faction.Enemy, 0f);
            health.CountsAsKill = false;
        }

        /// <summary>İpucunu bir adım günceller (Update'ten; testlerde elle): oyuncunun yakınlığı, nabız ve toz.</summary>
        public void TickHint(Vector2 playerPosition, float time)
        {
            // Gizli Bilgi (Kamp): çatlak her yerden belli.
            near = MetaPerks.SecretSenseActive || Vector2.Distance(playerPosition, transform.position) <= HintRadius;
            if (crack == null)
                crack = GetComponentInChildren<SpriteRenderer>();
            if (crack != null)
            {
                var color = crack.color;
                color.a = CrackAlpha(near, time);
                crack.color = color;
            }
            if (near && time >= nextDust && Application.isPlaying)
            {
                nextDust = time + DustEvery * UnityEngine.Random.Range(0.7f, 1.3f);
                DropDust();
            }
        }

        /// <summary>Çatlağın içinden birkaç toz zerresi dökülür ve söner.</summary>
        private void DropDust()
        {
            for (var i = 0; i < 3; i++)
            {
                var go = new GameObject("SecretDust");
                go.transform.position = transform.position + new Vector3(UnityEngine.Random.Range(-0.15f, 0.15f), UnityEngine.Random.Range(-0.05f, 0.25f), 0f);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = DustSprite();
                renderer.color = new Color(0.7f, 0.64f, 0.74f, 0.9f);
                renderer.sortingOrder = crack != null ? crack.sortingOrder + 1 : 4;
                go.AddComponent<FallingDust>().Begin(DustFallSeconds * UnityEngine.Random.Range(0.8f, 1.2f), DustDrop);
            }
        }

        private static Sprite DustSprite()
        {
            if (dustSprite != null)
                return dustSprite;
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            // 1 piksel, 32 piksel = 1 birim: duvar karosunun bir pikseli kadar.
            dustSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 32f);
            dustSprite.hideFlags = HideFlags.DontSave;
            return dustSprite;
        }

        private void Update()
        {
            if (Time.time < nextLook)
                return;
            nextLook = Time.time + 0.05f;
            if (player == null)
            {
                var found = GameObject.FindWithTag(ExitPortal.PlayerTag);
                if (found == null)
                    return;
                player = found.transform;
            }
            TickHint(player.position, Time.time);
        }

        private void OnEnable() => GetComponent<Health>().Died += Reveal;

        private void OnDisable() => GetComponent<Health>().Died -= Reveal;
    }
}
