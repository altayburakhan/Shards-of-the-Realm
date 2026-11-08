using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Büyücünün element çubuğu (HUD): can küresinin üstünde, Kırık Hilal yuvalarıyla aynı çerçevede üç büyük yuva. Dolu
    /// yuvada elementin renkli küresi parlar, boş yuva sönük; iki element birleşince türeyen yuvanın küresi bir an büyür. Doluyken bir sonraki element en eskisini (soldakini)
    /// düşürür: o yuva hafifçe solar. Sahne yüklenince oyuncu büyücüyse kendini HUD panelinin içine kurar (sahne
    /// kurulumuna dokunmaz; Dungeon da Sandbox da aynı).
    /// </summary>
    public class ElementBar : MonoBehaviour
    {
        public const float SlotSize = 46f;
        public const float Gap = 6f;
        public const float OrbSize = 30f;
        /// <summary>Panelin altından yüksekliği (panel birimi): Gerilim/statü simgelerinin üstü.</summary>
        public const float Height = 150f;

        private static readonly Color EmptyTint = new Color(1f, 1f, 1f, 0.45f);
        private const float OldestAlpha = 0.6f;

        private MageCasting caster;
        private Image[] frames;
        private Image[] orbs;
        private bool dirty = true;
        private float[] pops;
        /// <summary>Türeyen yuvanın büyüyüp sönmesi (sn) ve en fazla büyümesi.</summary>
        public const float PopSeconds = 0.3f;
        public const float PopScale = 0.35f;

        public int ShownCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryAttach();

        /// <summary>Sahnede büyücü ve HUD varsa çubuğu kurar (zaten varsa dokunmaz).</summary>
        public static ElementBar TryAttach()
        {
            var caster = Object.FindAnyObjectByType<MageCasting>();
            var hud = Object.FindAnyObjectByType<PlayerHud>(FindObjectsInactive.Include);
            if (caster == null || !caster.enabled || hud == null)
                return null;
            var panel = hud.transform.parent as RectTransform;
            if (panel == null)
                return null;
            var existing = panel.GetComponentInChildren<ElementBar>(true);
            if (existing != null)
                return existing;
            var root = HudFactory.Rect(panel, "ElementBar", new Vector2(0.5f, 0f), new Vector2(0f, Height),
                new Vector2(3f * SlotSize + 2f * Gap, SlotSize));
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var bar = root.gameObject.AddComponent<ElementBar>();
            bar.Bind(caster, SocketSprite(panel));
            return bar;
        }

        /// <summary>Kırık Hilal'in küçük yuva çerçevesi (yetenek çubuğundan alınır; yoksa düz kutu).</summary>
        private static Sprite SocketSprite(Transform panel)
        {
            var skills = panel.GetComponentInChildren<SkillBar>(true);
            var slot = skills != null ? skills.transform.Find("Slot_" + SkillBar.SlotIds[SkillBar.Dodge]) : null;
            var frame = slot != null ? slot.Find("Frame") : null;
            return frame != null && frame.TryGetComponent(out Image image) ? image.sprite : null;
        }

        public void Bind(MageCasting mage, Sprite socket)
        {
            if (caster != null)
            {
                caster.Queue.Changed -= MarkDirty;
                caster.Queue.Combined -= OnCombined;
            }
            caster = mage;
            pops = new float[ElementQueue.Capacity];
            if (frames == null)
            {
                frames = new Image[ElementQueue.Capacity];
                orbs = new Image[ElementQueue.Capacity];
                for (var i = 0; i < ElementQueue.Capacity; i++)
                {
                    var slot = HudFactory.Rect(transform, "Slot_" + i, new Vector2(0f, 0.5f),
                        new Vector2(i * (SlotSize + Gap) + SlotSize / 2f, 0f), Vector2.one * SlotSize);
                    slot.pivot = new Vector2(0.5f, 0.5f);
                    frames[i] = HudFactory.Fill(slot, "Frame", socket != null ? Color.white : HudFactory.Panel);
                    frames[i].sprite = socket;
                    orbs[i] = HudFactory.Icon(slot, "Orb", null, Vector2.one * OrbSize);
                }
            }
            if (caster != null)
            {
                caster.Queue.Changed += MarkDirty;
                caster.Queue.Combined += OnCombined;
            }
            dirty = true;
        }

        private void MarkDirty() => dirty = true;

        private void OnCombined(int slot, MagicElement result)
        {
            if (pops != null && slot >= 0 && slot < pops.Length)
                pops[slot] = PopSeconds;
        }

        private void OnDestroy()
        {
            if (caster != null)
            {
                caster.Queue.Changed -= MarkDirty;
                caster.Queue.Combined -= OnCombined;
            }
        }

        private void LateUpdate()
        {
            var active = caster != null && caster.isActiveAndEnabled;
            for (var i = 0; frames != null && i < frames.Length; i++)
                frames[i].enabled = active;
            if (!active)
            {
                foreach (var orb in orbs)
                    orb.enabled = false;
                return;
            }
            if (dirty)
                Refresh();
            for (var i = 0; pops != null && i < pops.Length; i++)
            {
                pops[i] = Mathf.Max(0f, pops[i] - Time.unscaledDeltaTime);
                orbs[i].rectTransform.localScale = Vector3.one * (1f + PopScale * (pops[i] / PopSeconds));
            }
        }

        /// <summary>Yuvaları çubuğa göre boyar (testler elle çağırabilir).</summary>
        public void Refresh()
        {
            dirty = false;
            var queue = caster.Queue;
            ShownCount = queue.Count;
            var full = queue.Count >= ElementQueue.Capacity;
            for (var i = 0; i < orbs.Length; i++)
            {
                var filled = i < queue.Count;
                frames[i].color = filled ? Color.white : EmptyTint;
                orbs[i].enabled = filled;
                if (!filled)
                    continue;
                orbs[i].sprite = MageCasting.ElementSprite(queue[i]);
                // Doluyken soldaki (en eski) sıradaki elementle düşecek.
                orbs[i].color = full && i == 0 ? new Color(1f, 1f, 1f, OldestAlpha) : Color.white;
            }
        }
    }
}
