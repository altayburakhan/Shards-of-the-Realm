using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Ölüm meleği: bazı bölümlerde sakin bir köşede bekler (AngelPlacement). Oyuncu yanına gelince "[E] Konuş" yazar;
    /// konuşunca run'ın riskteki altını güvenceye geçer (RunGoldKeeper.SecureAll), başının üstünde kısa bir söz ve
    /// "+N güvende" çıkar, sonra yavaşça solup kaybolur. Bir melekle bir kez konuşulur.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DeathAngel : MonoBehaviour, IInteractable
    {
        public static string PromptText => Core.Localization.Loc.Get("world.angel.prompt");
        public const float SpeechSeconds = 2.5f;
        public const float FadeSeconds = 1.5f;
        private const float IdleFps = 5f;

        /// <summary>Konuşunca söylediklerinden biri (bölüm seed'iyle seçilir).</summary>
        public static readonly string[] Lines =
        {
            Core.Localization.Loc.Key("world.angel.line1"), Core.Localization.Loc.Key("world.angel.line2"), Core.Localization.Loc.Key("world.angel.line3"), Core.Localization.Loc.Key("world.angel.line4"),
        };

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite[] idleFrames = new Sprite[0];
        [SerializeField] private TextMeshPro prompt;
        [SerializeField] private TextMeshPro speech;
        [SerializeField] private Light2D glow;

        private float talkedAt = -1f;
        private float glowIntensity;
        private string line = Lines[0];

        public bool HasTalked => talkedAt >= 0f;
        public bool CanInteract => !HasTalked && isActiveAndEnabled;
        public Vector2 Position => transform.position;
        public string Speech => speech != null ? speech.text : string.Empty;

        public void Configure(SpriteRenderer bodyRenderer, Sprite[] frames, TextMeshPro promptText, TextMeshPro speechText,
            Light2D light)
        {
            body = bodyRenderer;
            idleFrames = frames ?? new Sprite[0];
            prompt = promptText;
            speech = speechText;
            glow = light;
        }

        /// <summary>Söyleyeceği sözü seed'den seçer.</summary>
        public void SetSeed(ulong seed) => line = Lines[new SeededRandom(seed).Range(0, Lines.Length)];

        public void SetFocused(bool focused)
        {
            if (prompt != null)
                prompt.gameObject.SetActive(focused && CanInteract);
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract)
                return;
            var keeper = FindFirstObjectByType<RunGoldKeeper>();
            var secured = keeper != null ? keeper.SecureAll() : 0;
            SfxPlayer.Play(SfxId.AngelChime, transform.position);
            Talk(secured);
        }

        /// <summary>Konuşur: sözü ve güvenceye geçen altını gösterir, solmaya başlar.</summary>
        public void Talk(int secured)
        {
            talkedAt = Time.time;
            SetFocused(false);
            if (speech == null)
                return;
            var said = Core.Localization.Loc.Get(line);
            speech.text = secured > 0 ? $"{said}\n<color=#FFD45A>{Core.Localization.Loc.Format("world.angel.secured", secured)}</color>" : said;
            speech.gameObject.SetActive(true);
        }

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            // Sahneye kurulmuş yazı seçili dilde.
            if (prompt != null)
                prompt.text = PromptText;
            if (glow != null)
                glowIntensity = glow.intensity;
            SetFocused(false);
            if (speech != null)
                speech.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (body != null && idleFrames.Length > 0)
                body.sprite = idleFrames[(int)(Time.time * IdleFps) % idleFrames.Length];
            if (!HasTalked)
                return;

            var since = Time.time - talkedAt;
            if (speech != null && since > SpeechSeconds)
                speech.gameObject.SetActive(false);
            var alpha = 1f - Mathf.Clamp01((since - SpeechSeconds * 0.5f) / FadeSeconds);
            if (body != null)
                body.color = new Color(1f, 1f, 1f, alpha);
            if (glow != null)
                glow.intensity = glowIntensity * alpha;
            if (alpha <= 0f && since > SpeechSeconds)
                gameObject.SetActive(false);
        }
    }
}
