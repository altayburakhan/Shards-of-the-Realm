using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Karakter yaratma ekranının telefon düzeni ayarları (SHA-188). Ölçüler 800 birim genişliğindeki dik ekranda.
    /// Play modunda değiştirilince ekran hemen yeniden kurulur; asset olduğu için Play'den çıkınca da kalır.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Creation Layout", fileName = "CreationLayout")]
    public class CreationLayout : ScriptableObject
    {
        /// <summary>Inspector'da her değişiklikte artar; ekran farkı görünce kendini yeniden kurar.</summary>
        public static int Version { get; private set; }

        [Header("Çerçeve")]
        [Tooltip("Çerçevenin genişliği (ekran 800).")]
        public float cardWidth = 784f;
        [Tooltip("Ekranın üstünde geri oku ve başlık için bırakılan yer; çerçeve bunun altından başlar.")]
        public float topSpace = 125f;
        [Tooltip("Başla düğmesinin ekranın altından uzaklığı.")]
        public float bottomSpace = 40f;
        [Tooltip("Çerçevenin üst kenarı ile karakter arasındaki pay.")]
        public float cardTopPad = 80f;
        [Tooltip("En alttaki renk taşlarının ortası ile çerçevenin alt kenarı arası.")]
        public float cardBottomPad = 96f;

        [Header("Karakter")]
        [Tooltip("Karakterin sprite pikseli başına birim (büyüklüğü). Yer yetmezse kendiliğinden küçülür.")]
        public float characterZoom = 8f;
        [Tooltip("Döndürme oklarının büyütmesi.")]
        public float rotateArrowScale = 2f;
        [Tooltip("Döndürme oklarının ortadan yatay uzaklığı.")]
        public float rotateArrowX = 250f;

        [Header("Seçimler")]
        [Tooltip("Satır başlıkları (Saç, Saç Rengi ...) yazı boyu.")]
        public int labelSize = 34;
        [Tooltip("Saç stilinin adı (Topuz ...) yazı boyu.")]
        public int styleNameSize = 44;
        [Tooltip("Saç stili oklarının büyütmesi.")]
        public float styleArrowScale = 2f;
        [Tooltip("Saç stili oklarının ortadan yatay uzaklığı.")]
        public float styleArrowX = 270f;
        [Tooltip("Renk taşının büyütmesi (taş 11 piksel; 8 → 88 birim).")]
        public float swatchScale = 8f;
        [Tooltip("Renk taşları arası boşluk.")]
        public float swatchGap = 18f;
        [Tooltip("Bir sırada en çok kaç taş (fazlası eşit sıralara bölünür).")]
        public int swatchesPerRow = 6;
        [Tooltip("Taş sıraları arası (8 saç rengi iki sıraysa).")]
        public float swatchRowStep = 108f;
        [Tooltip("Satır başlığından taşların ortasına.")]
        public float labelToSwatch = 82f;
        [Tooltip("Taşların ortasından bir sonraki başlığa.")]
        public float rowSpacing = 112f;

        [Header("Düğmeler")]
        [Tooltip("Başla düğmesinin genişliği.")]
        public float startWidth = 440f;
        [Tooltip("Başla ve zar düğmesinin yüksekliği (zar kare).")]
        public float startHeight = 120f;
        [Tooltip("Başla yazısının boyu.")]
        public int startLabelSize = 44;
        [Tooltip("Zar ile Başla arası.")]
        public float buttonGap = 24f;
        [Tooltip("Düğmeler ile çerçevenin alt kenarı arası.")]
        public float cardGap = 20f;

        private void OnValidate()
        {
            swatchesPerRow = Mathf.Max(1, swatchesPerRow);
            characterZoom = Mathf.Max(1f, characterZoom);
            swatchScale = Mathf.Max(1f, swatchScale);
            Version++;
        }
    }
}
