using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>
    /// Karakter yaratma ekranında seçilen görünümü oyuncuya uygular. Gövdenin her karesi seçilen ten ve göz rengine
    /// boyanmış kopyasıyla değiştirilir (ilk gösterildiğinde bir kez boyanır; ışıklı malzeme aynen çalışır). Saç ayrı bir
    /// katmandır: her karede o karenin saç yerine (HairAnchors: yön, orta nokta, açı) oturur, seçilen saç rengine boyanır,
    /// gövdeyle aynı rengi alır (isabet / sersemleme renklenmesi saça da geçer). Kel seçildiyse ya da kafa görünmüyorsa
    /// saç gizlenir. Zırh giyiliyse her karenin üstüne o karenin zırh katmanı (aynı adlı sprite) yapıştırılır; ten ve
    /// göz orijinal kareden gelir. Animasyon kareyi Update'te değiştirdiği için bu iş LateUpdate'te yapılır.
    /// </summary>
    public class CharacterLook : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer hair;
        [SerializeField] private HairAnchors anchors;
        [SerializeField] private string[] hairStyleIds = new string[0];
        [Tooltip("Saç katmanları: hairStyleIds sırasıyla stil başına 8 yön (Facing8 sırası).")]
        [SerializeField] private Sprite[] hairSprites = new Sprite[0];
        [Tooltip("Gövde karesinin ortası (piksel): saçın yeri buna göre çevrilir.")]
        [SerializeField] private float frameCenter = 42f;
        [SerializeField] private float pixelsPerUnit = 52f;
        [Tooltip("Saçın ince ayarı (asset: Play modunda yapılan değişiklik de kalır).")]
        [SerializeField] private HairTuning tuning;

        private CharacterAppearance appearance;
        private SpriteRecolor bodyColors;
        private SpriteRecolor hairColors;
        private Sprite[] styleSprites;
        private readonly List<Color32> from = new List<Color32>();
        private readonly List<Color32> to = new List<Color32>();
        private readonly Dictionary<string, Sprite> armor = new Dictionary<string, Sprite>();

        public CharacterAppearance Appearance => appearance;
        public bool HasArmor => armor.Count > 0;

        /// <summary>Zırh katmanlarını takar (adı gövde karesiyle aynı olanlar); boş liste zırhı çıkarır.</summary>
        public void SetArmor(IEnumerable<Sprite> frames)
        {
            armor.Clear();
            if (frames != null)
            {
                foreach (var frame in frames)
                {
                    if (frame != null)
                        armor[frame.name] = frame;
                }
            }
            Refresh();
        }

        /// <summary>Gövde karesinin zırh katmanı (yoksa null).</summary>
        public Sprite ArmorFor(Sprite frame)
        {
            if (frame == null || bodyColors == null)
                return null;
            return armor.TryGetValue(Core.NameCache.Of(bodyColors.SourceOf(frame)), out var layer) ? layer : null;
        }
        public SpriteRenderer Hair => hair;
        public SpriteRenderer Body => body;
        public bool HairVisible => hair != null && hair.enabled;

        /// <summary>Saçın bu yöndeki ince ayarı (piksel): önden/arkadan ya da yandan bakış alanı.</summary>
        public Vector2 HairNudge(int direction) => tuning == null ? Vector2.zero : tuning.InGame(direction);

        public HairTuning Tuning => tuning;

        public void SetTuning(HairTuning hairTuning) => tuning = hairTuning;

        public void Configure(SpriteRenderer bodyRenderer, SpriteRenderer hairRenderer, HairAnchors hairAnchors,
            string[] styleIds, Sprite[] styles, float center, float ppu)
        {
            body = bodyRenderer;
            hair = hairRenderer;
            anchors = hairAnchors;
            hairStyleIds = styleIds ?? new string[0];
            hairSprites = styles ?? new Sprite[0];
            frameCenter = center;
            pixelsPerUnit = Mathf.Max(1f, ppu);
        }

        /// <summary>Görünümü uygular (oyunda Awake'te CharacterAppearance.Current; testlerde elle).</summary>
        public void Apply(CharacterAppearance look)
        {
            appearance = (look ?? new CharacterAppearance()).Clone();
            appearance.Validate();
            AppearancePalette.BodySwaps(appearance, from, to);
            bodyColors = new SpriteRecolor(from, to);
            AppearancePalette.HairSwaps(appearance, from, to);
            hairColors = new SpriteRecolor(from, to);
            styleSprites = StyleSprites(appearance.hairStyle);
            Refresh();
        }

        private void Awake()
        {
            // Sınıfın sabit zırhı (büyücüde cübbe): takılan zırh görünüşü değiştirmez. Oyuncuda sınıf
            // PlayerClassLoadout'tan (daha önce çalışır), başka yerde (karakter yaratma) menü seçiminden.
            var loadout = GetComponentInParent<Player.PlayerClassLoadout>();
            SetArmor(ClassArmor.For(loadout != null ? loadout.ClassId : Core.PlayerClasses.Selected));
            if (appearance == null)
                Apply(CharacterAppearance.Current);
        }

        private void LateUpdate() => Refresh();

        /// <summary>Gövdenin o anki karesini boyar, saçı o kareye oturtur.</summary>
        public void Refresh()
        {
            if (body == null || bodyColors == null)
                return;
            var frame = body.sprite;
            if (frame != null)
            {
                var source = bodyColors.SourceOf(frame);
                var wanted = bodyColors.Get(source, ArmorFor(source));
                if (wanted != frame)
                    body.sprite = wanted;
                frame = source;
            }
            PlaceHair(frame);
        }

        private void PlaceHair(Sprite frame)
        {
            if (hair == null)
                return;
            if (frame == null || styleSprites == null || anchors == null || !anchors.TryGet(Core.NameCache.Of(frame), out var anchor) ||
                !anchor.visible)
            {
                hair.enabled = false;
                return;
            }
            var sprite = anchor.direction >= 0 && anchor.direction < styleSprites.Length ? styleSprites[anchor.direction] : null;
            hair.enabled = sprite != null && body.enabled;
            if (!hair.enabled)
                return;
            hair.sprite = hairColors.Get(sprite);
            hair.color = body.color;
            var bodyTransform = body.transform;
            var nudge = HairNudge(anchor.direction);
            // Soket kareyi aynalatıyorsa (kılıç ve kalkan yer değiştirsin diye) kafa da aynada: saçın yeri karenin ortasına
            // göre ters tarafa düşer (piksel x, genişlik - 1 - x olur). Aynalama bilgisi gövdeden değil soketten okunur (gövde bu
            // karede henüz çevrilmemiş olabilir).
            var mirrored = Rig != null ? Rig.MirrorsBody(frame) : body.flipX;
            var x = (mirrored ? frameCenter - 1f - anchor.center.x : anchor.center.x - frameCenter) + nudge.x;
            var offset = new Vector3(x, frameCenter - anchor.center.y + nudge.y, 0f) / pixelsPerUnit;
            hair.transform.localPosition = bodyTransform.localPosition + bodyTransform.localRotation * offset;
            hair.transform.localRotation = bodyTransform.localRotation * Quaternion.Euler(0f, 0f, mirrored ? -anchor.angle : anchor.angle);
        }

        private EquipmentRig rig;
        private bool rigLooked;

        private EquipmentRig Rig
        {
            get
            {
                if (!rigLooked)
                {
                    rig = GetComponentInParent<EquipmentRig>();
                    rigLooked = true;
                }
                return rig;
            }
        }

        private Sprite[] StyleSprites(string style)
        {
            for (var i = 0; i < hairStyleIds.Length; i++)
            {
                if (hairStyleIds[i] != style || (i + 1) * Facing8.Count > hairSprites.Length)
                    continue;
                var sprites = new Sprite[Facing8.Count];
                System.Array.Copy(hairSprites, i * Facing8.Count, sprites, 0, Facing8.Count);
                return sprites;
            }
            return null;
        }
    }
}
