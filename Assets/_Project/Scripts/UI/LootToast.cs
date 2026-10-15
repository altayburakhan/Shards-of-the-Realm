using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sandıktan ganimet alınınca ekranda kısa süre "+ Hazine Parşömeni" yazar.
    /// </summary>
    public class LootToast : MonoBehaviour
    {
        [SerializeField] private DungeonRun run;
        [SerializeField] private Text label;
        [SerializeField] private float visibleSeconds = 2f;

        private float hideAt = float.NegativeInfinity;

        public bool IsShowing => label != null && label.enabled;
        public string Text => label != null ? label.text : string.Empty;
        public float VisibleSeconds => visibleSeconds;

        public static string Format(ScrollDefinition scroll) => "+ " + scroll.displayName;

        public void Bind(DungeonRun dungeonRun, Text text)
        {
            if (isActiveAndEnabled && run != null)
                run.LootGained -= Show;

            run = dungeonRun;
            label = text;
            if (label != null)
                label.enabled = false;

            if (isActiveAndEnabled && run != null)
                run.LootGained += Show;
        }

        public void Show(ScrollDefinition scroll)
        {
            if (label == null || scroll == null)
                return;

            label.text = Format(scroll);
            label.enabled = true;
            hideAt = Time.time + visibleSeconds;
        }

        private void OnEnable()
        {
            if (run != null)
                run.LootGained += Show;
        }

        private void OnDisable()
        {
            if (run != null)
                run.LootGained -= Show;
        }

        private void Update()
        {
            if (IsShowing && Time.time >= hideAt)
                label.enabled = false;
        }
    }
}
