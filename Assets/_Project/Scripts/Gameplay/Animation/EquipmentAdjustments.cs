using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Kılıç ve kalkanın soketlerine elle yapılan ince ayarlar: her kural bir yöne ve animasyona (ya da hepsine) uyar.
    /// Uyan kuralların kaymaları ve açıları toplanır; önde/arkada ve kalkan görünüşü için sondaki kural geçerlidir.
    /// Kaymalar karakter karesi pikselindedir (84x84) ve ekrana göredir: +x sağa, +y yukarı.
    /// Asset olduğu için Play modunda yapılan değişiklikler kalır ve oyuncu yeniden kurulunca silinmez.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Equipment Adjustments", fileName = "EquipmentAdjustments")]
    public class EquipmentAdjustments : ScriptableObject
    {
        public enum Direction
        {
            [InspectorName("Hepsi")] All = -1,
            [InspectorName("Sağ")] East = 0,
            [InspectorName("Sağ-yukarı")] NorthEast = 1,
            [InspectorName("Yukarı")] North = 2,
            [InspectorName("Sol-yukarı")] NorthWest = 3,
            [InspectorName("Sol")] West = 4,
            [InspectorName("Sol-aşağı")] SouthWest = 5,
            [InspectorName("Aşağı")] South = 6,
            [InspectorName("Sağ-aşağı")] SouthEast = 7,
        }

        public enum Pose
        {
            [InspectorName("Hepsi")] All = -1,
            [InspectorName("Bekleme")] Idle = EquipmentPose.Idle,
            [InspectorName("Koşu")] Run = EquipmentPose.Run,
            [InspectorName("Saldırı")] Attack = EquipmentPose.Attack,
            [InspectorName("Kalkan")] Block = EquipmentPose.Block,
            [InspectorName("Kalkan vuruşu")] Bash = EquipmentPose.Bash,
        }

        public enum Layer
        {
            [InspectorName("Değiştirme")] Unchanged,
            [InspectorName("Gövdenin önünde")] Front,
            [InspectorName("Gövdenin arkasında")] Behind,
        }

        /// <summary>Kılıç öndeyken el ile kabzanın üst üste gelişi.</summary>
        public enum Hand
        {
            [InspectorName("Değiştirme")] Unchanged,
            [InspectorName("El kabzanın üstünde")] Over,
            [InspectorName("Kabza elin üstünde")] Under,
        }

        public enum ShieldView
        {
            [InspectorName("Değiştirme")] Unchanged = -1,
            [InspectorName("Ön")] Front = 0,
            [InspectorName("Ön çapraz")] FrontDiagonal = 1,
            [InspectorName("Yan")] Side = 2,
            [InspectorName("Arka çapraz")] BackDiagonal = 3,
            [InspectorName("Arka")] Back = 4,
        }

        [Serializable]
        public class Rule
        {
            [Tooltip("Kendin için not (ör. \"sağa bakarken kalkan arkada\").")]
            public string note;
            public Direction direction = Direction.All;
            public Pose pose = Pose.All;
            [Header("Kalkan")]
            [Tooltip("Kayma (piksel): +x sağa, +y yukarı.")]
            public Vector2 shieldOffset;
            [Tooltip("Kalkanın dönüşü (derece, saat yönünün tersine; 0 = dik).")]
            public float shieldAngle;
            public Layer shieldLayer = Layer.Unchanged;
            public ShieldView shieldView = ShieldView.Unchanged;
            [Header("Kılıç")]
            [Tooltip("Tutma noktasının kayması (piksel): +x sağa, +y yukarı.")]
            public Vector2 weaponOffset;
            [Tooltip("Açıya eklenir (derece, saat yönünün tersine).")]
            public float weaponAngle;
            public Layer weaponLayer = Layer.Unchanged;
            [Tooltip("El kabzanın üstünde: yumruk kılıcın üstüne çizilir, kabza yumruğun ortasına oturur.\n" +
                     "Kabza elin üstünde: kılıç eli örter, kabza soket + kaymada kalır.")]
            public Hand hand = Hand.Unchanged;

            public bool Matches(int facing, EquipmentPose framePose) =>
                (direction == Direction.All || (int)direction == facing) &&
                (pose == Pose.All || (int)pose == (int)framePose);
        }

        /// <summary>Bir karenin toplam ayarı.</summary>
        public struct Adjustment
        {
            public Vector2 shieldOffset;
            public float shieldAngle;
            public Layer shieldLayer;
            public int shieldView;
            public Vector2 weaponOffset;
            public float weaponAngle;
            public Layer weaponLayer;
            public Hand hand;

            public static Adjustment None => new Adjustment { shieldView = -1 };
        }

        [SerializeField] private List<Rule> rules = new List<Rule>();

        public List<Rule> Rules => rules;

        /// <summary>Kurallar her değiştiğinde artar (EquipmentRig yeniden yerleştirsin diye).</summary>
        public int Version { get; private set; }

        public void MarkChanged() => Version++;

        public Adjustment Resolve(int facing, EquipmentPose pose)
        {
            var result = Adjustment.None;
            foreach (var rule in rules)
            {
                if (rule == null || !rule.Matches(facing, pose))
                    continue;
                result.shieldOffset += rule.shieldOffset;
                result.shieldAngle += rule.shieldAngle;
                result.weaponOffset += rule.weaponOffset;
                result.weaponAngle += rule.weaponAngle;
                if (rule.shieldLayer != Layer.Unchanged)
                    result.shieldLayer = rule.shieldLayer;
                if (rule.weaponLayer != Layer.Unchanged)
                    result.weaponLayer = rule.weaponLayer;
                if (rule.hand != Hand.Unchanged)
                    result.hand = rule.hand;
                if (rule.shieldView != ShieldView.Unchanged)
                    result.shieldView = (int)rule.shieldView;
            }
            return result;
        }

        private void OnValidate() => MarkChanged();
    }
}
