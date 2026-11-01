using System;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Kan sunağı: bazı bölümlerde odanın kenarında durur (AltarPlacement). Yanına gelince "[E] Kan sun" yazar; sunarsan
    /// azami canının CostFraction'ı kadar can kaybedersin ve yükseltme seçimi açılır (Used; DungeonRun). Canın yetmiyorsa
    /// (en az 1 can kalmalı) "Canın yetmez" yazar. Bir kez kullanılır; sonra kan kurur, ışığı söner.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BloodAltar : MonoBehaviour, IInteractable
    {
        public const float CostFraction = 0.2f;
        /// <summary>Bu bölümden itibaren her bölümde Chance olasılıkla çıkar.</summary>
        public const int FromRoom = 2;
        public const float Chance = 0.3f;
        public static readonly ulong AltarStream = Core.SeedHash.FromString("altar");

        public static bool ShouldAppear(int roomNumber, ulong mapSeed) =>
            roomNumber >= FromRoom && new Core.SeededRandom(Core.SeedHash.Combine(mapSeed, AltarStream)).Chance(Chance);
        public static string PromptText => Core.Localization.Loc.Get("world.altar.prompt");
        public static string TooWeakText => $"<color=#FF7A5C>{Core.Localization.Loc.Get("world.altar.too_weak")}</color>";
        private static readonly Color SpentTint = new Color(0.45f, 0.42f, 0.42f);

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private TextMeshPro prompt;
        [SerializeField] private Light2D glow;

        /// <summary>Kan sunuldu (yükseltme seçimi açılmalı).</summary>
        public event Action<BloodAltar> Used;

        public bool IsUsed { get; private set; }
        public bool CanInteract => !IsUsed && isActiveAndEnabled;
        public Vector2 Position => transform.position;

        public void Configure(SpriteRenderer bodyRenderer, TextMeshPro promptText, Light2D light)
        {
            body = bodyRenderer;
            prompt = promptText;
            glow = light;
        }

        // Yazı yalnızca oyuncu yanına gelince görünür.
        private void Awake() => SetFocused(false);

        /// <summary>Sunulacak can: azami canın CostFraction'ı (yukarı yuvarlanır, en az 1).</summary>
        public static int CostFor(int maxHealth) => Mathf.Max(1, Mathf.CeilToInt(maxHealth * CostFraction));

        public void SetFocused(bool focused)
        {
            if (prompt == null)
                return;
            prompt.gameObject.SetActive(focused && CanInteract);
            if (focused)
                prompt.text = PromptText;
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract || player == null || !player.TryGetComponent(out Health health))
                return;
            var cost = CostFor(health.Max);
            if (health.Current <= cost)
            {
                if (prompt != null)
                    prompt.text = TooWeakText;
                return;
            }
            // Zırhı ve kalkanı aşar, savurmaz: kanama gibi işler.
            // Dokunulmazken (az önce vurulduysa) kan alınamaz: sunak kullanılmış sayılmaz.
            if (health.TakeDamage(new DamageInfo(cost, Vector2.zero, 0f, gameObject, kind: DamageKind.Bleed, ignoresArmor: true)) <= 0)
                return;
            IsUsed = true;
            SetFocused(false);
            if (body != null)
                body.color = SpentTint;
            if (glow != null)
                glow.enabled = false;
            SfxPlayer.Play(SfxId.BloodWave, transform.position);
            Used?.Invoke(this);
        }
    }
}
