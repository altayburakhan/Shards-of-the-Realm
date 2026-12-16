using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefondaki oyun içi menünün (envanter, harita, yetenekler, ayarlar) düzen ayarları (SHA-195). Ölçüler 800 birim
    /// genişliğindeki dik ekranda. Resources/UI/InventoryLayout'tan okunur (Zindan ve Sandbox aynı asset'i kullanır);
    /// Play modunda değiştirilince menü hemen yeniden kurulur.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Inventory Layout", fileName = "InventoryLayout")]
    public class InventoryLayout : ScriptableObject
    {
        public const string ResourcePath = "UI/InventoryLayout";

        /// <summary>Inspector'da her değişiklikte artar; menü farkı görünce kendini yeniden kurar.</summary>
        public static int Version { get; private set; }

        private static InventoryLayout loaded;

        /// <summary>Asset (yoksa varsayılan değerlerle geçici bir kopya).</summary>
        public static InventoryLayout Current
        {
            get
            {
                if (loaded == null)
                    loaded = Resources.Load<InventoryLayout>(ResourcePath);
                if (loaded == null)
                {
                    loaded = CreateInstance<InventoryLayout>();
                    loaded.hideFlags = HideFlags.DontSave;
                }
                return loaded;
            }
        }

        [Header("Üst şerit")]
        [Tooltip("Başlık levhası ve kapatma düğmesinin şeridi.")]
        public float headerHeight = 150f;
        [Tooltip("Başlık yazısı (açık sekmenin adı) boyu.")]
        public int titleSize = 40;
        [Tooltip("Sağ üstteki yuvarlak kapatma düğmesinin çapı.")]
        public float closeSize = 104f;

        [Header("Alt sekme çubuğu")]
        [Tooltip("Sekme çubuğunun yüksekliği (ekranın altından, güvenli alanın üstünde).")]
        public float navHeight = 184f;
        [Tooltip("Sekme düğmesinin genişliği ve yüksekliği.")]
        public Vector2 navButtonSize = new Vector2(168f, 128f);
        [Tooltip("Sekme simgesinin boyu.")]
        public float navIconSize = 76f;
        [Tooltip("Açık sekme düğmesi bu kadar yukarıda durur.")]
        public float activeLift = 14f;

        [Header("İçerik")]
        [Tooltip("İçerik ile ekran kenarı arası.")]
        public float sideMargin = 24f;
        [Tooltip("Kahraman paneli ile çanta arası.")]
        public float sectionGap = 24f;

        [Header("Kahraman paneli")]
        [Tooltip("Panelin yüksekliği (yer yetmezse panel ve çanta birlikte küçülür).")]
        public float heroHeight = 600f;
        [Tooltip("Ana ekipman yuvasının (kask, zırh, silah ...) boyu.")]
        public float slotSize = 136f;
        [Tooltip("Yuvalar arası dikey boşluk.")]
        public float slotGap = 24f;
        [Tooltip("Takı yuvalarının (kolye, yüzük) çapı.")]
        public float accessorySize = 88f;
        [Tooltip("Siluetin piksel başına birimi (siluet 96x128 piksel).")]
        public float silhouettePixel = 3.2f;
        [Tooltip("Can / hasar / kritik çiplerinin yüksekliği.")]
        public float statHeight = 68f;
        [Tooltip("Çiplerdeki değer yazısı boyu.")]
        public int statTextSize = 32;
        [Tooltip("Boş yuvanın adı (Kask, Zırh ...) yazı boyu.")]
        public int slotLabelSize = 24;

        [Header("Çanta")]
        [Tooltip("Çanta / Malzemeler / Parşömenler sekmelerinin yüksekliği.")]
        public float bagTabHeight = 76f;
        [Tooltip("Sekme yazısı boyu.")]
        public int bagTabTextSize = 28;
        [Tooltip("Bir sıradaki kutu sayısı (kutu boyu genişliğe göre).")]
        public int bagColumns = 6;
        [Tooltip("Kutular arası boşluk.")]
        public float cellGap = 13f;
        [Tooltip("Kutu köşesindeki sayı (adet) yazı boyu.")]
        public int countTextSize = 24;

        [Header("Eşya kartı")]
        [Tooltip("Kartın özellik yazılarının büyütmesi.")]
        public float sheetTextScale = 1.45f;
        [Tooltip("Kartın Tak / Çıkar / At düğmelerinin yüksekliği.")]
        public float sheetButtonHeight = 124f;
        [Tooltip("Kart düğmelerinin yazı boyu.")]
        public int sheetButtonTextSize = 40;
        [Tooltip("Sürüklenen eşyanın parmağın ne kadar üstünde durduğu.")]
        public float dragLift = 110f;

        private void OnValidate()
        {
            bagColumns = Mathf.Max(1, bagColumns);
            sheetTextScale = Mathf.Max(0.5f, sheetTextScale);
            Version++;
        }
    }
}
