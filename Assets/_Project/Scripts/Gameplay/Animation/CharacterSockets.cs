using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>Gövde karesinin animasyonu (koşarken saldırı/kalkan kareleri de Saldırı/Kalkan sayılır).</summary>
    public enum EquipmentPose
    {
        Idle,
        Run,
        Attack,
        Block,
        Bash,
    }

    /// <summary>Bir gövde karesinde silah ve kalkanın nereye takılacağı (piksel, karenin sol üstünden, y aşağı).</summary>
    [Serializable]
    public struct SocketFrame
    {
        public Sprite body;
        [Tooltip("Karenin yönü (Facing8).")]
        public int direction;
        public EquipmentPose pose;
        [Tooltip("Silah eli (kabzanın tutulduğu nokta).")]
        public Vector2 weapon;
        [Tooltip("Silahın baktığı yön (derece, 0 = sağ, 90 = yukarı).")]
        public float weaponAngle;
        public bool weaponFront;
        public bool weaponVisible;
        [Tooltip("Kalkanın ortası.")]
        public Vector2 shield;
        public bool shieldFront;
        [Tooltip("Kalkan görünüşü: 0 ön, 1 ön çapraz, 2 yan, 3 arka çapraz, 4 arka.")]
        public int shieldView;
        public bool shieldFlip;
        [Tooltip("Gövde karesi aynalanarak çizilir (eller yer değiştirir); soket değerleri aynalanmış görüntüye göredir.")]
        public bool bodyFlip;
    }

    /// <summary>
    /// Parçalı karakterin gövde kareleri için silah/kalkan soketleri. Gövde hangi kareyi gösteriyorsa
    /// EquipmentRig o karenin soketine göre silahı ve kalkanı yerleştirir.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Character Sockets", fileName = "CharacterSockets")]
    public class CharacterSockets : ScriptableObject
    {
        [SerializeField] private float frameCenter = 42f;
        [SerializeField] private float pixelsPerUnit = 64f;
        [SerializeField] private List<SocketFrame> frames = new List<SocketFrame>();

        private Dictionary<Sprite, SocketFrame> lookup;
        private Dictionary<string, SocketFrame> nameLookup;

        public IReadOnlyList<SocketFrame> Frames => frames;
        public float FrameCenter => frameCenter;
        public float PixelsPerUnit => pixelsPerUnit;

        public void Set(float center, float ppu, List<SocketFrame> socketFrames)
        {
            frameCenter = center;
            pixelsPerUnit = ppu;
            frames = socketFrames ?? new List<SocketFrame>();
            lookup = null;
            nameLookup = null;
        }

        /// <summary>Karenin soketi; kare bulunamazsa adıyla aranır (ör. görünüme göre boyanmış kopyası).</summary>
        public bool TryGet(Sprite body, out SocketFrame frame)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<Sprite, SocketFrame>();
                nameLookup = new Dictionary<string, SocketFrame>();
                foreach (var f in frames)
                {
                    if (f.body == null)
                        continue;
                    lookup[f.body] = f;
                    nameLookup[f.body.name] = f;
                }
            }
            frame = default;
            return body != null && (lookup.TryGetValue(body, out frame) || nameLookup.TryGetValue(Core.NameCache.Of(body), out frame));
        }

        /// <summary>Karedeki piksel konumunu (sol üstten, y aşağı) karenin ortasına göre birim konuma çevirir.</summary>
        public static Vector2 ToLocal(Vector2 pixel, float center, float ppu) =>
            new Vector2(pixel.x + 0.5f - center, center - (pixel.y + 0.5f)) / ppu;

        public Vector2 ToLocal(Vector2 pixel) => ToLocal(pixel, frameCenter, pixelsPerUnit);
    }
}
