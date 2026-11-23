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
    /// kurulumuna dokunmaz; Dungeon da Sandbox da aynı). İki yanında Z ve R tarif yuvaları kayıtlı dizilimi küçük
    /// kürelerle gösterir; kaydedilince ve atılınca yuva bir an büyür. Geniş Çubuk'la yuva sayısı 4-5'e çıkar: MaxCapacity
    /// yuva baştan kurulur, fazlası gizlidir; yuva sayısı değişince çubuk ortalanarak yeniden dizilir.
    /// </summary>
    public class ElementBar : MonoBehaviour
    {
        public const float SlotSize = 46f;
        public const float Gap = 6f;
        public const float OrbSize = 30f;
        /// <summary>Panelin altından yüksekliği (panel birimi): Gerilim/statü simgelerinin üstü.</summary>
        public const float Height = 150f;

        private static readonly Color EmptyTint = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color MasteryGlow = new Color(0.78f, 0.62f, 1f, 1f);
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
            // PlayerHud HUD panelinin kendisinde durur (HudBuilder: HudPanel).
            var panel = MageHud.HudPanelOf(hud);
            if (panel == null)
                return null;
            var existing = panel.GetComponentInChildren<ElementBar>(true);
            if (existing != null)
                return existing;
            var root = HudFactory.Rect(panel, "ElementBar", new Vector2(0.5f, 0f), new Vector2(0f, Height),
                new Vector2(WidthFor(ElementQueue.DefaultCapacity), SlotSize));
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var bar = root.gameObject.AddComponent<ElementBar>();
            var label = panel.GetComponentInChildren<Text>(true);
            bar.Bind(caster, SocketSprite(panel), label != null ? label.font : null);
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

        /// <summary>Tarif yuvası (Z, R): çubuğun iki yanında, kayıtlı dizilimin küçük küreleri ve tuş harfi.</summary>
        public const float RecipeSize = 38f;
        public const float RecipeOrbSize = 12f;
        public static readonly string[] RecipeKeys = { "Z", "R" };
        /// <summary>Tarif yuvalarının altındaki tuş adı (atanan tuşla).</summary>
        public static readonly string[] RecipeKeyTexts = { "skillbar.key.special", "skillbar.key.shield_special" };

        private RectTransform[] recipeSlots;
        private Image[] recipeFrames;
        private Image[][] recipeOrbs;
        private float[] recipePops;

        /// <summary>Yuvada gösterilen tarifin element sayısı (testler).</summary>
        public int RecipeShown(int slot) => recipeOrbs == null ? 0 : System.Array.FindAll(recipeOrbs[slot], o => o.enabled).Length;

        private void Unsubscribe()
        {
            if (caster == null)
                return;
            caster.Queue.Changed -= MarkDirty;
            caster.Queue.CapacityChanged -= Layout;
            caster.Queue.Combined -= OnCombined;
            caster.RecipeChanged -= OnRecipe;
            caster.RecipeCast -= OnRecipe;
        }

        private void OnRecipe(int slot)
        {
            dirty = true;
            if (recipePops != null && slot >= 0 && slot < recipePops.Length)
                recipePops[slot] = PopSeconds;
        }

        private void BuildRecipes(Sprite socket, Font font)
        {
            var count = MageCasting.RecipeSlots;
            recipeSlots = new RectTransform[count];
            recipeFrames = new Image[count];
            recipeOrbs = new Image[count][];
            recipePops = new float[count];
            var width = WidthFor(ElementQueue.DefaultCapacity);
            for (var i = 0; i < count; i++)
            {
                var x = i == 0 ? -(RecipeSize / 2f + 2f * Gap) : width + RecipeSize / 2f + 2f * Gap;
                var slot = HudFactory.Rect(transform, "Recipe_" + RecipeKeys[i], new Vector2(0f, 0.5f), new Vector2(x, 0f),
                    Vector2.one * RecipeSize);
                slot.pivot = new Vector2(0.5f, 0.5f);
                recipeSlots[i] = slot;
                recipeFrames[i] = HudFactory.Fill(slot, "Frame", socket != null ? Color.white : HudFactory.Panel);
                recipeFrames[i].sprite = socket;
                recipeOrbs[i] = new Image[ElementQueue.MaxCapacity];
                for (var j = 0; j < ElementQueue.MaxCapacity; j++)
                {
                    recipeOrbs[i][j] = HudFactory.Icon(slot, "Orb_" + j, null, Vector2.one * RecipeOrbSize);
                    recipeOrbs[i][j].enabled = false;
                }
                if (font != null)
                {
                    var key = HudFactory.Label(slot, "Key", font, 9, TextAnchor.MiddleCenter, HudFactory.KeyText);
                    var rect = key.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                    rect.sizeDelta = new Vector2(RecipeSize, 12f);
                    rect.anchoredPosition = new Vector2(0f, -4f);
                    // Tuş ayarlardan değişebilir: dil dosyasındaki [[special]] / [[shield_special]].
                    LocalizedText.Set(key, RecipeKeyTexts[i]);
                }
            }
        }

        /// <summary>Baklava yuvanın içinde tarif küreleri: 3'e kadar tek sıra, fazlası iki sıra.</summary>
        private static Vector2 RecipeOrbPosition(int j, int n, float size)
        {
            if (n <= 3)
                return new Vector2((j - (n - 1) / 2f) * (size - 1f), 0f);
            var top = (n + 1) / 2;
            var row = j < top ? 0 : 1;
            var count = row == 0 ? top : n - top;
            var k = row == 0 ? j : j - top;
            return new Vector2((k - (count - 1) / 2f) * (size - 1f), row == 0 ? size / 2f : -size / 2f);
        }

        private void RefreshRecipes()
        {
            if (recipeOrbs == null)
                return;
            for (var i = 0; i < recipeOrbs.Length; i++)
            {
                var recipe = caster.Recipe(i);
                var n = recipe != null ? recipe.Count : 0;
                recipeFrames[i].color = n > 0 ? Color.white : EmptyTint;
                for (var j = 0; j < recipeOrbs[i].Length; j++)
                {
                    var orb = recipeOrbs[i][j];
                    orb.enabled = j < n;
                    if (!orb.enabled)
                        continue;
                    orb.sprite = MageCasting.ElementIcon(recipe[j]);
                    var size = arc ? ArcRecipeOrbSize : RecipeOrbSize;
                    orb.rectTransform.anchoredPosition = arc
                        ? RecipeOrbPosition(j, n, size)
                        : new Vector2((j - (n - 1) / 2f) * (RecipeOrbSize - 1f), 2f);
                }
            }
        }

        public void Bind(MageCasting mage, Sprite socket, Font font = null)
        {
            Unsubscribe();
            caster = mage;
            pops = new float[ElementQueue.MaxCapacity];
            if (frames == null)
            {
                frames = new Image[ElementQueue.MaxCapacity];
                orbs = new Image[ElementQueue.MaxCapacity];
                for (var i = 0; i < ElementQueue.MaxCapacity; i++)
                {
                    var slot = HudFactory.Rect(transform, "Slot_" + i, new Vector2(0f, 0.5f),
                        new Vector2(i * (SlotSize + Gap) + SlotSize / 2f, 0f), Vector2.one * SlotSize);
                    slot.pivot = new Vector2(0.5f, 0.5f);
                    frames[i] = HudFactory.Fill(slot, "Frame", socket != null ? Color.white : HudFactory.Panel);
                    frames[i].sprite = socket;
                    orbs[i] = HudFactory.Icon(slot, "Orb", null, Vector2.one * OrbSize);
                }
                BuildRecipes(socket, font);
            }
            if (caster != null)
            {
                caster.Queue.Changed += MarkDirty;
                caster.Queue.CapacityChanged += Layout;
                caster.Queue.Combined += OnCombined;
                caster.RecipeChanged += OnRecipe;
                caster.RecipeCast += OnRecipe;
            }
            Layout();
            dirty = true;
        }

        // ---- Büyücü HUD'u (MageHud): yay üstünde altıgen taşlar, tarifler Z / R yuvalarının içinde ----

        private bool arc;
        private float arcRadius;
        private float arcStep;
        private float arcBase;
        public const float ArcOrbSize = 28f;
        public const float ArcRecipeOrbSize = 15f;

        /// <summary>Yay düzeninde mi (büyücü HUD'u)?</summary>
        public bool IsArc => arc;

        /// <summary>
        /// Çubuğu usturlabın tepesine alır: yuvalar center'dan radius uzaklıkta, step derece arayla, tepe ortada yay
        /// üstünde altıgen taşlar. Tarif yuvaları Z / R yetenek yuvalarının içine geçer (çerçevesiz, yalnız küreler).
        /// </summary>
        public void UseArc(Vector2 center, float radius, float step, Sprite gem, Vector2 gemSize, RectTransform recipeZ,
            RectTransform recipeR, float baseAngle = 0f)
        {
            arc = true;
            arcRadius = radius;
            arcStep = step;
            arcBase = baseAngle;
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = Vector2.zero;
            for (var i = 0; frames != null && i < frames.Length; i++)
            {
                var slot = (RectTransform)frames[i].transform.parent;
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = gemSize;
                if (gem != null)
                    frames[i].sprite = gem;
                orbs[i].rectTransform.sizeDelta = Vector2.one * ArcOrbSize;
            }
            var targets = new[] { recipeZ, recipeR };
            for (var i = 0; recipeSlots != null && i < recipeSlots.Length; i++)
            {
                var slot = recipeSlots[i];
                if (i < targets.Length && targets[i] != null)
                {
                    slot.SetParent(targets[i], false);
                    slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
                    slot.anchoredPosition = Vector2.zero;
                }
                recipeFrames[i].enabled = false;
                var key = slot.Find("Key");
                if (key != null)
                    key.gameObject.SetActive(false);
                foreach (var orb in recipeOrbs[i])
                    orb.rectTransform.sizeDelta = Vector2.one * ArcRecipeOrbSize;
            }
            Layout();
        }

        /// <summary>
        /// Yay düzeninde i. taşın yeri (n taş, yayın ortası baseAngle'da: 0 tepe, 90 sağ; saat yönünde sıralanır).
        /// </summary>
        public static Vector2 ArcPosition(int i, int n, float radius, float step, float baseAngle = 0f)
        {
            var angle = (baseAngle + (i - (n - 1) / 2f) * step) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius);
        }

        /// <summary>Gösterilen yuva sayısı (çubuğun yuva sayısı).</summary>
        public int SlotCount { get; private set; } = ElementQueue.DefaultCapacity;

        public static float WidthFor(int slots) => slots * SlotSize + (slots - 1) * Gap;

        /// <summary>Yuva sayısına göre çubuğu genişletir (ortada kalır), fazla yuvaları gizler, R yuvasını sağa alır.</summary>
        private void Layout()
        {
            SlotCount = caster != null ? caster.Queue.Capacity : ElementQueue.DefaultCapacity;
            if (arc)
            {
                for (var i = 0; frames != null && i < frames.Length; i++)
                {
                    var slot = (RectTransform)frames[i].transform.parent;
                    slot.gameObject.SetActive(i < SlotCount);
                    slot.anchoredPosition = ArcPosition(i, SlotCount, arcRadius, arcStep, arcBase);
                }
                dirty = true;
                return;
            }
            var width = WidthFor(SlotCount);
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            for (var i = 0; frames != null && i < frames.Length; i++)
                frames[i].transform.parent.gameObject.SetActive(i < SlotCount);
            if (recipeSlots != null && recipeSlots.Length > 1)
                recipeSlots[1].anchoredPosition = new Vector2(width + RecipeSize / 2f + 2f * Gap, 0f);
            dirty = true;
        }

        private void MarkDirty() => dirty = true;

        private void OnCombined(int slot, MagicElement result)
        {
            if (pops != null && slot >= 0 && slot < pops.Length)
                pops[slot] = PopSeconds;
        }

        private void OnDestroy() => Unsubscribe();

        private void LateUpdate()
        {
            var active = caster != null && caster.isActiveAndEnabled;
            for (var i = 0; frames != null && i < frames.Length; i++)
                frames[i].enabled = active;
            for (var i = 0; recipeSlots != null && i < recipeSlots.Length; i++)
                if (recipeSlots[i].gameObject.activeSelf != active)
                    recipeSlots[i].gameObject.SetActive(active);
            if (!active)
            {
                foreach (var orb in orbs)
                    orb.enabled = false;
                return;
            }
            for (var i = 0; recipePops != null && i < recipePops.Length; i++)
            {
                recipePops[i] = Mathf.Max(0f, recipePops[i] - Time.unscaledDeltaTime);
                recipeSlots[i].localScale = Vector3.one * (1f + 0.25f * (recipePops[i] / PopSeconds));
            }
            if (dirty)
                Refresh();
            // Geniş Çubuk / Simya ustalığı: dolu yuvaların çerçevesi menekşe renkte nabız atar.
            if (caster.BarMastery)
            {
                var glow = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
                for (var i = 0; i < frames.Length && i < caster.Queue.Count; i++)
                    frames[i].color = Color.Lerp(Color.white, MasteryGlow, glow);
            }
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
            RefreshRecipes();
            var queue = caster.Queue;
            ShownCount = queue.Count;
            var full = queue.IsFull;
            for (var i = 0; i < orbs.Length; i++)
            {
                var filled = i < queue.Count;
                frames[i].color = filled ? Color.white : EmptyTint;
                orbs[i].enabled = filled;
                if (!filled)
                    continue;
                orbs[i].sprite = MageCasting.ElementIcon(queue[i]);
                // Doluyken soldaki (en eski) sıradaki elementle düşecek.
                orbs[i].color = full && i == 0 ? new Color(1f, 1f, 1f, OldestAlpha) : Color.white;
            }
        }
    }
}
