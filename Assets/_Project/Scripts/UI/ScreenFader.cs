using System.Collections;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Bölüm geçişlerinde ekranı karartıp tekrar açar; istenirse sahne açılışında siyahtan açılır. Siyah tam ekran bir Image'ın CanvasGroup'unu yönetir.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private DungeonRun run;
        [Tooltip("Sahne açılırken siyahtan açılma süresi (0 = yok).")]
        [SerializeField] private float fadeInOnStart;

        private CanvasGroup group;
        private Coroutine routine;

        public float Alpha => Group.alpha;

        /// <summary>Ekran açık mı (kararma / açılma sürmüyor, siyah yok). Oyunu donduran ders bunu bekler (SHA-207).</summary>
        public bool IsClear => routine == null && Group.alpha <= 0.01f;

        public float FadeInOnStart
        {
            get => fadeInOnStart;
            set => fadeInOnStart = Mathf.Max(0f, value);
        }

        private CanvasGroup Group => group != null ? group : group = GetComponent<CanvasGroup>();

        public void Bind(DungeonRun dungeonRun)
        {
            if (isActiveAndEnabled && run != null)
                run.TransitionStarted -= Play;

            run = dungeonRun;
            Group.alpha = 0f;
            Group.blocksRaycasts = false;

            if (isActiveAndEnabled && run != null)
                run.TransitionStarted += Play;
        }

        /// <summary>halfSeconds içinde kararır, aynı sürede açılır.</summary>
        public void Play(float halfSeconds)
        {
            if (routine != null)
                StopCoroutine(routine);
            routine = StartCoroutine(FadeOutAndIn(halfSeconds));
        }

        private void Start()
        {
            if (fadeInOnStart > 0f && routine == null)
                routine = StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            yield return Fade(1f, 0f, fadeInOnStart);
            routine = null;
        }

        private void OnEnable()
        {
            if (run != null)
                run.TransitionStarted += Play;
        }

        private void OnDisable()
        {
            if (run != null)
                run.TransitionStarted -= Play;
            Group.alpha = 0f;
        }

        private IEnumerator FadeOutAndIn(float halfSeconds)
        {
            yield return Fade(0f, 1f, halfSeconds);
            yield return Fade(1f, 0f, halfSeconds);
            routine = null;
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                Group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            Group.alpha = to;
        }
    }
}
