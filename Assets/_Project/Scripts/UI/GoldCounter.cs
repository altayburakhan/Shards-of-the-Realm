using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Bölüm plakasının altında run'ın altını: güvencedeki altın sarı, riskteki turuncu "+N" (ölünce yarısı kaybolur).
    /// </summary>
    public class GoldCounter : MonoBehaviour
    {
        public const string AtRiskColor = "#FF9A3C";

        [SerializeField] private RunGoldKeeper keeper;
        [SerializeField] private Text label;

        public string Text => label != null ? label.text : string.Empty;

        /// <summary>"34" ya da riskte altın varsa "34 +12" (riskteki turuncu).</summary>
        public static string Format(int secured, int atRisk) =>
            atRisk > 0 ? $"{secured} <color={AtRiskColor}>+{atRisk}</color>" : secured.ToString();

        public void Bind(RunGoldKeeper goldKeeper, Text text)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            keeper = goldKeeper;
            label = text;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (keeper == null)
                return;
            keeper.Gold.Changed += Show;
            Show(keeper.Gold.Secured, keeper.Gold.AtRisk);
        }

        private void Unsubscribe()
        {
            if (keeper != null)
                keeper.Gold.Changed -= Show;
        }

        private void Show(int secured, int atRisk)
        {
            if (label != null)
                label.text = Format(secured, atRisk);
        }
    }
}
