using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ana menü: "Başla" / "Çıkış". Başla sınıf seçimini açar; açık bir sınıfa tıklayınca oyun sahnesi yüklenir.
    /// Arayüzünü kendisi kurar; buton tıklamaları Awake'te bağlanır. Ekran geçişleri kısa bir kararmayla yapılır.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        public const string GameTitle = "Shards of the Realm";
        public const float PanelFadeSeconds = 0.2f;
        public const float SceneFadeSeconds = 0.4f;

        [SerializeField] private string gameScenePath;
        [SerializeField] private Font font;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject classPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button campButton;
        [SerializeField] private string campScenePath;
        [SerializeField] private Button backButton;
        [SerializeField] private Button[] classCards = new Button[0];
        [SerializeField] private CanvasGroup fade;

        public string GameScenePath => gameScenePath;
        public bool IsMainShown => mainPanel != null && mainPanel.activeSelf;
        public bool IsClassSelectShown => classPanel != null && classPanel.activeSelf;
        public int ClassCardCount => classCards.Length;
        public bool HasFade => fade != null;
        public bool IsFading { get; private set; }

        public bool IsCardClickable(int index) => classCards[index].interactable;

        public string CardLabel(int index) => classCards[index].GetComponentInChildren<Text>(true).text;

        public void Bind(string scenePath, Font labelFont = null)
        {
            gameScenePath = scenePath;
            if (labelFont != null)
                font = labelFont;
            EnsureBuilt();
            ShowMain();
        }

        /// <summary>Kamp sahnesi (kalıcı gelişimler); build ayarlarında varsa "Kamp" düğmesi görünür.</summary>
        public void SetCampScene(string scenePath)
        {
            campScenePath = scenePath;
            if (campButton != null)
                campButton.gameObject.SetActive(HasCamp);
        }

        public bool HasCamp =>
            !string.IsNullOrEmpty(campScenePath) && SceneUtility.GetBuildIndexByScenePath(campScenePath) >= 0;

        private IEnumerator FadeOutAndLoadCamp()
        {
            IsFading = true;
            yield return UiFactory.Fade(fade, fade.alpha, 1f, SceneFadeSeconds);
            Time.timeScale = 1f;
            SceneManager.LoadScene(campScenePath);
        }

        public void ShowMain()
        {
            mainPanel.SetActive(true);
            classPanel.SetActive(false);
        }

        public void ShowClassSelect()
        {
            mainPanel.SetActive(false);
            classPanel.SetActive(true);
        }

        /// <summary>Sınıfı seçer ve oyunu başlatır. Kilitli sınıfta hiçbir şey olmaz.</summary>
        public bool ChooseClass(int index)
        {
            if (index < 0 || index >= ClassCatalog.All.Length || !ClassCatalog.Select(ClassCatalog.All[index].Id))
                return false;

            if (Application.isPlaying)
                StartCoroutine(FadeOutAndLoad());
            return true;
        }

        private IEnumerator FadeOutAndLoad()
        {
            IsFading = true;
            yield return UiFactory.Fade(fade, fade.alpha, 1f, SceneFadeSeconds);
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameScenePath);
        }

        /// <summary>Kararır, paneli değiştirir, açılır. Kararma sürerken başka geçiş başlamaz.</summary>
        private void FadeTo(Action swap)
        {
            if (!IsFading)
                StartCoroutine(FadeSwap(swap));
        }

        private IEnumerator FadeSwap(Action swap)
        {
            IsFading = true;
            yield return UiFactory.Fade(fade, fade.alpha, 1f, PanelFadeSeconds);
            swap();
            yield return UiFactory.Fade(fade, 1f, 0f, PanelFadeSeconds);
            IsFading = false;
        }

        private void ChooseClassFaded(int index)
        {
            if (!IsFading)
                ChooseClass(index);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Awake()
        {
            EnsureBuilt();
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(() => FadeTo(ShowClassSelect));
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(Quit);
            if (campButton != null)
            {
                campButton.onClick.RemoveAllListeners();
                campButton.onClick.AddListener(() =>
                {
                    if (!IsFading && HasCamp)
                        StartCoroutine(FadeOutAndLoadCamp());
                });
                campButton.gameObject.SetActive(HasCamp);
            }
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => FadeTo(ShowMain));
            for (var i = 0; i < classCards.Length; i++)
            {
                var index = i;
                classCards[i].onClick.RemoveAllListeners();
                classCards[i].onClick.AddListener(() => ChooseClassFaded(index));
            }
            ShowMain();
        }

        // Menüye (ör. run sonundan) dönüldüğünde siyahtan açılır.
        private void Start() => StartCoroutine(FadeIn());

        private IEnumerator FadeIn()
        {
            IsFading = true;
            yield return UiFactory.Fade(fade, 1f, 0f, SceneFadeSeconds);
            IsFading = false;
        }

        private void EnsureBuilt()
        {
            if (mainPanel != null)
            {
                // Kararmadan önce kurulmuş sahneler için.
                if (fade == null)
                    fade = UiFactory.CreateFadeOverlay(transform);
                return;
            }

            if (font == null)
                font = UiFactory.DefaultFont();

            var background = new Color(0.05f, 0.04f, 0.06f, 1f);

            mainPanel = UiFactory.CreatePanel(transform, background, 14f, new RectOffset(16, 16, 16, 16));
            mainPanel.name = "MainPanel";
            UiFactory.CreateText(mainPanel.transform, "Title", GameTitle, font, 36, 560f, 48f).color = new Color(1f, 0.85f, 0.4f);
            UiFactory.CreateText(mainPanel.transform, "Subtitle", "Parşömenleri birleştir, zindanı aş.", font, 14, 560f, 22f);
            startButton = UiFactory.CreateButton(mainPanel.transform, "Start", font, 18, 200f, 40f);
            UiFactory.SetLabel(startButton, "Başla");
            campButton = UiFactory.CreateButton(mainPanel.transform, "Camp", font, 18, 200f, 40f);
            UiFactory.SetLabel(campButton, "Kamp");
            quitButton = UiFactory.CreateButton(mainPanel.transform, "Quit", font, 18, 200f, 40f);
            UiFactory.SetLabel(quitButton, "Çıkış");

            classPanel = UiFactory.CreatePanel(transform, background, 14f, new RectOffset(16, 16, 16, 16));
            classPanel.name = "ClassPanel";
            UiFactory.CreateText(classPanel.transform, "Title", "Sınıf seç", font, 24, 560f, 32f);
            var row = UiFactory.CreateRow(classPanel.transform, "Classes", 600f, 150f, 14f);
            classCards = new Button[ClassCatalog.All.Length];
            for (var i = 0; i < classCards.Length; i++)
            {
                var option = ClassCatalog.All[i];
                classCards[i] = UiFactory.CreateButton(row, "Class_" + option.Id, font, 15, 170f, 150f);
                UiFactory.SetLabel(classCards[i], $"{option.Name}\n\n{option.Description}");
                classCards[i].interactable = option.Unlocked;
            }
            backButton = UiFactory.CreateButton(classPanel.transform, "Back", font, 15, 140f, 34f);
            UiFactory.SetLabel(backButton, "Geri");

            // En son eklenir ki panellerin üstünde çizilsin.
            fade = UiFactory.CreateFadeOverlay(transform);
        }
    }
}
