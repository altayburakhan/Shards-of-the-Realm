using System;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Kehanet Taşı (Gizem Parşömeni, "Bilinmeyen" kuralı): bölümde düşman varken "[E] Kehanete dokun" ile bir kez
    /// kullanılır; bölüme anında rastgele bir kural gelir (RoomRuleDirector.CastOracle), temizlenince ödülü iki kat.
    /// Kullanılınca mor ışığı söner, altında gelen kuralın adı kalır.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class OracleStone : MonoBehaviour, IInteractable
    {
        public static string PromptText => Core.Localization.Loc.Get("world.oracle.prompt");
        public static string SilentText => Core.Localization.Loc.Get("world.oracle.silent_clean");
        public static readonly ulong OracleStream = SeedHash.FromString("oracle");
        private static readonly Color SpentTint = new Color(0.55f, 0.55f, 0.6f);

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private TextMeshPro prompt;
        [SerializeField] private Light2D glow;

        /// <summary>Dokunuldu: kural seçilmeli (RoomRuleDirector); dönen yazı taşın altında kalır.</summary>
        public Func<string> Cast { get; set; }
        /// <summary>Bölümde hâlâ düşman var mı (yoksa kehanet susar).</summary>
        public Func<bool> HasEnemies { get; set; }

        public bool IsUsed { get; private set; }
        public bool CanInteract => !IsUsed && isActiveAndEnabled;
        public Vector2 Position => transform.position;
        public string StatusText => prompt != null ? prompt.text : string.Empty;

        public void Configure(SpriteRenderer bodyRenderer, TextMeshPro promptText, Light2D light)
        {
            body = bodyRenderer;
            prompt = promptText;
            glow = light;
        }

        private void Awake() => SetFocused(false);

        public void SetFocused(bool focused)
        {
            if (prompt == null || IsUsed)
                return;
            prompt.gameObject.SetActive(focused);
            if (focused)
                prompt.text = HasEnemies == null || HasEnemies() ? PromptText : SilentText;
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract || Cast == null || (HasEnemies != null && !HasEnemies()))
                return;
            IsUsed = true;
            var result = Cast();
            if (body != null)
                body.color = SpentTint;
            if (glow != null)
                glow.enabled = false;
            if (prompt != null)
            {
                prompt.text = result;
                prompt.gameObject.SetActive(true);
            }
            SfxPlayer.Play(SfxId.SecretReveal, transform.position);
        }
    }
}
