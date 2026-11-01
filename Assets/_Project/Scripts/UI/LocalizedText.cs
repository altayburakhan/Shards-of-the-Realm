using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sahneye kurulmuş sabit bir yazı (düğme etiketi, başlık): açılınca ve dil değişince metnini Loc'tan (Languages/*.txt)
    /// anahtarıyla yeniden alır. Kurucular yazıyı Set ile verir; sahnedeki metin yalnızca editör önizlemesidir.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;

        public string Key => key;

        /// <summary>Yazıya anahtarı bağlar ve metnini hemen gösterir.</summary>
        public static Text Set(Text label, string textKey)
        {
            if (label == null)
                return null;
            var localized = label.GetComponent<LocalizedText>();
            if (localized == null)
                localized = label.gameObject.AddComponent<LocalizedText>();
            localized.key = textKey;
            label.text = Loc.Get(textKey);
            return label;
        }

        /// <summary>Düğmenin içindeki yazıya anahtar bağlar.</summary>
        public static void Set(Button button, string textKey)
        {
            if (button != null)
                Set(button.GetComponentInChildren<Text>(true), textKey);
        }

        private void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Loc.Changed -= Refresh;

        public void Refresh()
        {
            if (!string.IsNullOrEmpty(key) && TryGetComponent(out Text label))
                label.text = Loc.Get(key);
        }
    }
}
