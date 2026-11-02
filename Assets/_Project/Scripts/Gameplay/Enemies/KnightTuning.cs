using System;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Lanetli Şövalye'nin (ve ileride benzer bossların) kalkan, hamle, mühür ve kalkan fırlatma değerleri. Zamanlamalar
    /// BossTuning'de (lungeTelegraph, sealTelegraph...); bunlar hasar, mesafe ve süreler. Açılmayan özellik kullanılmaz.
    /// </summary>
    [Serializable]
    public class KnightTuning
    {
        [Header("Kalkan")]
        [Tooltip("Açıksa kovalarken önden gelen vuruşların yalnızca shieldPassThrough'u geçer (saldırırken ve toparlanırken kalkan iner).")]
        public bool frontShield;
        [Range(0f, 1f)] public float shieldPassThrough = 0.2f;
        [Tooltip("Kalkanın kapladığı açı (derece).")]
        [Range(10f, 360f)] public float shieldArc = 140f;

        [Header("Öfke")]
        [Tooltip("Öfkede yürüme hızının çarpanı.")]
        [Min(0.1f)] public float enragedSpeedMultiplier = 1f;

        [Header("Lanetli Hamle")]
        [Min(0)] public int lungeDamage = 35;
        [Min(0f)] public float lungeDistance = 6f;
        [Tooltip("Hamlenin arkasında kalan lanetli izin her vuruşu.")]
        [Min(0)] public int trailDamage = 4;
        [Min(0.05f)] public float trailTickSeconds = 0.5f;
        [Min(0f)] public float trailSeconds = 3f;
        [Min(0f)] public float enragedTrailSeconds = 6f;
        [Min(0.1f)] public float trailRadius = 0.6f;

        [Header("Lanet Mührü")]
        [Min(0)] public int sealDamage = 30;
        [Tooltip("Mühür isabet ederse bu kadar sn alınan hasar artar.")]
        [Min(0f)] public float hexSeconds = 5f;
        [Tooltip("Lanetliyken alınan hasar artışı (0.2 = +%20).")]
        [Min(0f)] public float hexBonus = 0.2f;

        [Header("Kalkan Darbesi")]
        [Min(0)] public int bashDamage = 20;
        [Min(0f)] public float bashPushDistance = 4f;
        [Min(0f)] public float bashStunSeconds = 0.8f;
        [Range(10f, 360f)] public float bashArc = 120f;

        [Header("Kalkan fırlatma")]
        [Min(0)] public int throwDamage = 30;
        [Min(0f)] public float throwDistance = 7f;
        [Min(0.1f)] public float throwSpeed = 12f;
    }
}
