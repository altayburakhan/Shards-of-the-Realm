using System.Collections;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Bölüm geçişlerinde ekranı karartıp tekrar açar. Siyah tam ekran bir Image'ın CanvasGroup'unu yönetir.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private DungeonRun run;

        private CanvasGroup group;
        private Coroutine routine;

        public float Alpha => Group.alpha;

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
