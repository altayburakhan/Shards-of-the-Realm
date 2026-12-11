using System;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yere düşen para: dönerek parlar; savrulması bitince (DropToss) oyuncu MagnetRadius içine girerse ona doğru
    /// hızlanarak uçar, değince toplanır ("tın" sesi, AnyCollected). 5'lik para biraz büyük. Bölüm biterken yerde kalan
    /// paralar CollectAll ile kendiliğinden toplanır.
    /// </summary>
    public class GoldPickup : MonoBehaviour
    {
        public const float MagnetRadius = 2f;

        /// <summary>Altın Mıknatısı (Kamp): çekim alanına eklenen birim (MetaProgression yazar; 0 = yok).</summary>
        public static float MagnetBonus { get; set; }

        /// <summary>Mıknatısla çekilip oyuncuya değen para (bölüm sonu toplaması sayılmaz): değeri.</summary>
        public static event Action<int> AnyPulled;
        public const float CollectRadius = 0.3f;
        public const float StartSpeed = 3f;
        public const float Acceleration = 18f;
        public const float BigCoinScale = 1.4f;
        private const float SpinFps = 10f;
        private const float SoundVolume = 0.5f;
        private static readonly Vector2 SoundPitch = new Vector2(0.95f, 1.15f);

        [SerializeField] private int value = 1;
        [SerializeField] private GoldSource source;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField] private AudioClip collectSound;

        private Transform player;
        private DropToss toss;
        private bool attracted;
        private float speed;
        private float spinOffset;

        /// <summary>Bir para (ya da yerdeki paraların hepsi) toplandı: (altın, kaynağı).</summary>
        public static event Action<int, GoldSource> AnyCollected;

        public int Value => value;
        public GoldSource Source => source;
        public bool IsAttracted => attracted;

        public void Configure(SpriteRenderer renderer, Sprite[] spinFrames, AudioClip sound)
        {
            spriteRenderer = renderer;
            frames = spinFrames ?? new Sprite[0];
            collectSound = sound;
        }

        public void SetValue(int coinValue, GoldSource goldSource = GoldSource.Enemy)
        {
            value = Mathf.Max(1, coinValue);
            source = goldSource;
            transform.localScale = Vector3.one * (value >= GoldDrops.BigCoin ? BigCoinScale : 1f) * Core.MobileTuning.LootScale;
        }

        /// <summary>Yerdeki bütün paraları toplar (bölüm biterken); sesi bir kez çalar. Toplanan altını döner.</summary>
        public static int CollectAll()
        {
            var total = 0;
            var bySource = new int[GoldReport.SourceCount];
            AudioClip sound = null;
            Vector3 position = default;
            foreach (var coin in FindObjectsByType<GoldPickup>(FindObjectsInactive.Exclude))
            {
                total += coin.value;
                bySource[(int)coin.source] += coin.value;
                sound = coin.collectSound;
                position = coin.transform.position;
                coin.Remove();
            }
            for (var i = 0; i < bySource.Length; i++)
            {
                if (bySource[i] > 0)
                    AnyCollected?.Invoke(bySource[i], (GoldSource)i);
            }
            if (total > 0)
                PlaySound(sound, position);
            return total;
        }

        /// <summary>center'a radius içindeki paraları toplar (Anka Kalkanı'nın ölüm patlaması). Toplanan sayısını döner.</summary>
        public static int CollectAround(Vector2 center, float radius)
        {
            var collected = 0;
            foreach (var coin in FindObjectsByType<GoldPickup>(FindObjectsInactive.Exclude))
            {
                if (Vector2.Distance(coin.transform.position, center) > radius)
                    continue;
                coin.Collect();
                collected++;
            }
            return collected;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void HookEquipment() =>
            Gameplay.Equipment.EquipmentEffects.CollectLootAround = CollectAround;

        /// <summary>Toplar: değeri bildirir, ses çalar, yok olur.</summary>
        public void Collect()
        {
            AnyCollected?.Invoke(value, source);
            PlaySound(collectSound, transform.position);
            Remove();
        }

        /// <summary>Bir adım: oyuncu yakınsa ona uçar, değince toplanır (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Step(float deltaTime, Vector2 playerPosition)
        {
            if (toss != null && !toss.Landed)
                return;
            var toPlayer = playerPosition - (Vector2)transform.position;
            var distance = toPlayer.magnitude;
            if (!attracted && distance <= MagnetRadius + MagnetBonus)
            {
                attracted = true;
                speed = StartSpeed;
            }
            if (!attracted)
                return;

            speed += Acceleration * deltaTime;
            var move = speed * deltaTime;
            if (distance <= CollectRadius || move >= distance)
            {
                AnyPulled?.Invoke(value);
                Collect();
                return;
            }
            transform.position += (Vector3)(toPlayer / distance * move);
        }

        private static void PlaySound(AudioClip clip, Vector3 position)
        {
            if (clip == null || !Application.isPlaying)
                return;
            var go = new GameObject("CoinSound");
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = SoundVolume * AudioPrefs.Effects;
            source.pitch = UnityEngine.Random.Range(SoundPitch.x, SoundPitch.y);
            source.spatialBlend = 0f;
            source.Play();
            Destroy(go, clip.length / source.pitch + 0.1f);
        }

        private void Remove()
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void Awake()
        {
            toss = GetComponent<DropToss>();
            spinOffset = UnityEngine.Random.value;
            transform.localScale = Vector3.one * (value >= GoldDrops.BigCoin ? BigCoinScale : 1f) * Core.MobileTuning.LootScale;
        }

        private void Update()
        {
            if (frames.Length > 0 && spriteRenderer != null)
                spriteRenderer.sprite = frames[(int)((Time.time + spinOffset) * SpinFps) % frames.Length];

            if (player == null)
            {
                var found = GameObject.FindWithTag(ExitPortal.PlayerTag);
                if (found == null)
                    return;
                player = found.transform;
            }
            if (toss == null)
                toss = GetComponent<DropToss>();
            Step(Time.deltaTime, player.position);
        }
    }
}
