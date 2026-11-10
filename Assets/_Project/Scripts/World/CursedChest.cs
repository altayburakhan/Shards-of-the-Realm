using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Lanetli sandık: bazı bölümlerde odanın kenarında durur, mor ışıkla. Yanına gelince hangi laneti taşıdığı yazar
    /// ("[E] Aç" ve lanetin adı/etkisi): oyuncu bilerek seçer. Açınca lanet oyuncuya geçer (PlayerCurse, lanete göre 1-3 bölüm) ve
    /// yüksek tierli (en az mavi) bir silah düşer. Lanet havuzundan biri seed'le seçilir. Oyuncu zaten lanetliyse açılmaz.
    /// Silahı DropReward düşürür (SpawnDirector verir); yoksa (Sandbox) sandık kendi önüne koyar.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CursedChest : MonoBehaviour, IInteractable
    {
        public const int FromRoom = 3;
        public const float Chance = 0.2f;
        public const string CurseColor = "#B07CFF";
        public const string AlreadyCursedText = "<color=#FF7A5C>Zaten lanetlisin</color>";
        public static readonly ulong CursedStream = SeedHash.FromString("cursed-chest");
        private static readonly ulong CurseStream = SeedHash.FromString("curse");
        private static readonly ulong WeaponStream = SeedHash.FromString("cursed-weapon");

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private TextMeshPro prompt;
        [SerializeField] private Light2D glow;
        [SerializeField] private EquipmentDefinition[] weapons = new EquipmentDefinition[0];
        [SerializeField] private GameObject pickupPrefab;

        private bool isSetUp;

        /// <summary>Sandık açıldı: (sandık, düşen silah).</summary>
        public event Action<CursedChest, EquipmentPickup> Opened;

        public CurseId Curse { get; private set; }
        public ulong Seed { get; private set; }
        public int RoomNumber { get; private set; } = 1;
        public bool IsOpened { get; private set; }
        public bool CanInteract => !IsOpened && isActiveAndEnabled;
        public Vector2 Position => transform.position;
        public string PromptText => prompt != null ? prompt.text : string.Empty;

        /// <summary>Silahı düşürür: (silah, tier, sandığın yeri) → yerdeki parça. SpawnDirector verir.</summary>
        public Func<EquipmentDefinition, EquipmentTier, Vector3, EquipmentPickup> DropReward { get; set; }

        public static bool ShouldAppear(int roomNumber, ulong mapSeed) =>
            roomNumber >= FromRoom && new SeededRandom(SeedHash.Combine(mapSeed, CursedStream)).Chance(Chance);

        /// <summary>Sandığın laneti: havuzdan seed'le (aynı seed hep aynı).</summary>
        public static CurseId PickCurse(ulong seed) =>
            new SeededRandom(SeedHash.Combine(seed, CurseStream)).Pick(PlayerCurse.Pool);

        /// <summary>Havuzdaki silahlardan (kalkanlar atlanır; playerClass verilirse o sınıfa düşenler) seed'le biri; yoksa null.</summary>
        public static EquipmentDefinition PickWeapon(IReadOnlyList<EquipmentDefinition> pool, ulong seed, string playerClass = null)
        {
            var valid = new List<EquipmentDefinition>();
            if (pool != null)
            {
                foreach (var item in pool)
                {
                    if (item != null && item.slot == EquipmentSlot.Weapon && (playerClass == null || item.FitsClass(playerClass)))
                        valid.Add(item);
                }
            }
            return valid.Count > 0 ? new SeededRandom(SeedHash.Combine(seed, WeaponStream)).Pick(valid) : null;
        }

        public static string FormatPrompt(CurseId curse) =>
            Core.Localization.Loc.Get("world.cursed_chest.prompt") +
            $"\n<color={CurseColor}>{PlayerCurse.NameOf(curse)}: {PlayerCurse.DescriptionOf(curse)} · " +
            Core.Localization.Loc.Format("hud.curse_rooms", PlayerCurse.DurationOf(curse)) + "</color>";

        public void Configure(SpriteRenderer bodyRenderer, Sprite openedSprite, TextMeshPro promptText, Light2D light,
            EquipmentDefinition[] weaponPool, GameObject equipmentPickupPrefab)
        {
            body = bodyRenderer;
            openSprite = openedSprite;
            prompt = promptText;
            glow = light;
            weapons = weaponPool ?? new EquipmentDefinition[0];
            pickupPrefab = equipmentPickupPrefab;
        }

        /// <summary>Lanet ve silah bu seed'den seçilir; tier bölüme göre.</summary>
        public void Setup(ulong seed, int roomNumber)
        {
            isSetUp = true;
            Seed = seed;
            RoomNumber = Mathf.Max(1, roomNumber);
            Curse = PickCurse(seed);
        }

        private void Awake()
        {
            // Sandbox'ta elle konan sandık: rastgele seed.
            if (!isSetUp)
                Setup((ulong)UnityEngine.Random.Range(1, int.MaxValue), EquipmentEffects.RoomNumber);
            SetFocused(false);
        }

        public void SetFocused(bool focused)
        {
            if (prompt == null)
                return;
            prompt.gameObject.SetActive(focused && CanInteract);
            if (focused)
                prompt.text = FormatPrompt(Curse);
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract || player == null)
                return;
            var curse = player.GetComponentInParent<PlayerCurse>();
            if (curse == null || !curse.Apply(Curse))
            {
                if (prompt != null)
                    prompt.text = AlreadyCursedText;
                return;
            }

            IsOpened = true;
            SetFocused(false);
            if (body != null && openSprite != null)
                body.sprite = openSprite;
            if (glow != null)
                glow.enabled = false;
            SfxPlayer.Play(SfxId.ChestOpen, transform.position);
            SfxPlayer.Play(SfxId.BloodWave, transform.position);
            // Dinleyen olmasa da silah düşmeli: ?.Invoke argümanını değerlendirmez.
            var reward = DropWeapon();
            Opened?.Invoke(this, reward);
        }

        private EquipmentPickup DropWeapon()
        {
            var weapon = PickWeapon(weapons, Seed, SpawnDirector.PlayerClass());
            if (weapon == null)
                return null;
            var tier = EquipmentTierOdds.RollCursed(RoomNumber, Seed);
            if (DropReward != null)
                return DropReward(weapon, tier, transform.position);
            if (pickupPrefab == null)
                return null;
            var instance = Instantiate(pickupPrefab, transform.position + Vector3.down * 0.8f, Quaternion.identity, transform.parent);
            instance.SetActive(true);
            if (transform.parent != null && transform.parent.TryGetComponent(out SpawnDirector director))
                director.Adopt(instance);
            if (!instance.TryGetComponent(out EquipmentPickup pickup))
                return null;
            pickup.SetItem(weapon, tier, Mathf.Max(1, RoomNumber));
            return pickup;
        }
    }
}
