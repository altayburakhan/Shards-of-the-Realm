using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yerde duran silah ya da kalkan. Üstüne basınca alınmaz: oyuncu yaklaşınca altında "[E] Al: ..." yazar,
    /// tuşa basınca oyuncunun çantasına girer (EquipmentBag; doluysa "Çanta dolu" yazar). Çantası olmayan oyuncu
    /// doğrudan takar; o yuvadaki eski parçası yere bırakılır (bu nesne o parçaya dönüşür).
    /// Düşmandan düşerken (DropToss) yere inene kadar alınamaz.
    /// Telefonda (dokunmatik kontrol) tuş yok: oyuncu üstüne gelince kendiliğinden alınır. Çanta doluysa ya da takas
    /// olduysa oyuncu üstünden çekilene kadar yeniden denenmez (takasta eski parça geri alınıp durmasın).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class EquipmentPickup : MonoBehaviour, IInteractable
    {
        public static string PromptFormat => Core.Localization.Loc.Get("world.pickup.prompt");
        /// <summary>Çanta doluyken E basılınca yazan uyarı.</summary>
        public static string BagFullText => $"<color=#FF7A5C>{Core.Localization.Loc.Get("world.pickup.bag_full")}</color>";
        /// <summary>Takas edilen eski parçanın bırakılırken yaptığı küçük zıplama.</summary>
        public const float SwapHopHeight = 0.35f;
        public const float SwapHopSeconds = 0.3f;

        [SerializeField] private EquipmentDefinition item;
        [SerializeField] private EquipmentTier tier;
        [Tooltip("Eşya seviyesi (ItemLevel): bulunduğu bölüm.")]
        [SerializeField] private int level = ItemLevel.Max;
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private TextMeshPro prompt;
        [Tooltip("Tier aurasının malzemesi (silüet).")]
        [SerializeField] private Material tierGlowMaterial;
        [SerializeField] private float bobHeight = 0.06f;
        [SerializeField] private float bobSpeed = 3f;

        private DropToss toss;
        private bool touchRefused;

        public EquipmentDefinition Item => item;
        public EquipmentTier Tier => tier;
        public int Level => level;
        public bool IsFocused { get; private set; }
        public bool CanInteract => item != null && isActiveAndEnabled && IsLanded;
        private bool IsLanded => toss != null || TryGetComponent(out toss) ? toss.Landed : true;
        public Vector2 Position => transform.position;
        /// <summary>"[E] Al: Demir Kılıç", eşyanın adı tier renginde.</summary>
        public string PromptText => item != null
            ? string.Format(PromptFormat, EquipmentTiers.Colored(item.Name, tier))
            : string.Empty;

        public void Configure(SpriteRenderer iconRenderer, TextMeshPro promptText, Material glowMaterial = null)
        {
            icon = iconRenderer;
            prompt = promptText;
            tierGlowMaterial = glowMaterial;
        }

        /// <summary>Yerdeki parçayı, tierini ve seviyesini ayarlar (görsel ve yazı).</summary>
        public void SetItem(EquipmentDefinition equipment, EquipmentTier equipmentTier = EquipmentTier.White,
            int itemLevel = ItemLevel.Max)
        {
            item = equipment;
            tier = equipmentTier;
            level = itemLevel;
            if (icon != null)
            {
                icon.sprite = IconOf(equipment);
                var glow = TierGlow.On(icon, tierGlowMaterial);
                glow.Show(equipment, equipmentTier);
            }
            if (prompt != null)
                prompt.text = PromptText;
        }

        /// <summary>Yerde görünen görsel: kılıcın kendisi ya da kalkanın ön yüzü.</summary>
        public static Sprite IconOf(EquipmentDefinition equipment)
        {
            if (equipment == null)
                return null;
            if (equipment.slot == EquipmentSlot.Weapon)
                return equipment.weaponSprite;
            if (equipment.slot != EquipmentSlot.Shield)
                return equipment.armorIcon;
            return equipment.shieldViews != null && equipment.shieldViews.Length > 0 ? equipment.shieldViews[0] : null;
        }

        public void SetFocused(bool focused)
        {
            IsFocused = focused;
            if (prompt != null)
            {
                prompt.gameObject.SetActive(focused);
                // "Çanta dolu" uyarısı yeniden yaklaşınca silinir.
                if (focused)
                    prompt.text = PromptText;
            }
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract || player == null || !player.TryGetComponent(out PlayerEquipment equipment))
                return;

            // Çantası olan oyuncu parçayı çantaya alır (menüden sürükleyip takar); çanta doluysa alamaz.
            if (player.TryGetComponent(out EquipmentBag bag))
            {
                if (!bag.TryAdd(item, tier, level))
                {
                    if (prompt != null)
                        prompt.text = BagFullText;
                    return;
                }
                SfxPlayer.Play(SfxId.ItemPickup, transform.position);
                item = null;
                gameObject.SetActive(false);
                return;
            }

            var old = equipment.ItemIn(item.slot);
            var oldTier = equipment.TierOf(item.slot);
            var oldLevel = equipment.LevelOf(item.slot);
            equipment.Equip(item, tier, level);
            SfxPlayer.Play(SfxId.ItemPickup, transform.position);
            // Eldeki parça (aynısı olsa bile) yere bırakılır; aynı parçayı alınca biri kaybolmasın.
            if (old != null)
            {
                SetItem(old, oldTier, oldLevel);
                SetFocused(false);
                var position = transform.position;
                Toss().Begin(position, position, SwapHopSeconds, SwapHopHeight);
            }
            else
            {
                item = null;
                gameObject.SetActive(false);
            }
        }

        /// <summary>Düşmandan savrulma için (yoksa ekler).</summary>
        public DropToss Toss()
        {
            if (toss == null && !TryGetComponent(out toss))
                toss = gameObject.AddComponent<DropToss>();
            return toss;
        }

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            TryGetComponent(out toss);
            // Telefonda yerdeki parça daha iri (SHA-201); yalnız görsel, yazı aynı boyda.
            if (icon != null)
                icon.transform.localScale *= Core.MobileTuning.LootScale;
            SetItem(item, tier);
            SetFocused(false);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (touchRefused || !CanInteract || !ExitPortal.IsPlayer(other))
                return;
            var player = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            var reader = player.GetComponentInParent<PlayerInputReader>();
            if (reader == null || !reader.TouchControls)
                return;
            Interact(player);
            // Hâlâ yerdeyse (çanta dolu ya da takasla eski parça bırakıldı) oyuncu çekilene kadar bekler.
            if (isActiveAndEnabled && item != null)
                touchRefused = true;
        }

        private void OnTriggerEnter2D(Collider2D other) => OnTriggerStay2D(other);

        private void OnTriggerExit2D(Collider2D other)
        {
            if (ExitPortal.IsPlayer(other))
                touchRefused = false;
        }

        private void OnEnable() => touchRefused = false;

        /// <summary>
        /// Oyuncu bu parçanın üstünden çekilene kadar telefonda kendiliğinden alınmaz (SHA-202): envanterden ayağının
        /// dibine atılan parça menü kapanınca hemen geri toplanıyordu.
        /// </summary>
        public void RefuseUntilPlayerLeaves() => touchRefused = true;

        private void Update()
        {
            if (icon != null)
                icon.transform.localPosition = new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobHeight, 0f);
        }
    }
}
