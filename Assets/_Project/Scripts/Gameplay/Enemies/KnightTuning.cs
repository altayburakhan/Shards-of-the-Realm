using System;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Lanetli Şövalye'nin değerleri (tema: lanet, ruhlar, yankı): ön kalkan, yankılı kılıç, hayalet yansımalar, lanetli
    /// kılıç yağmuru, ruh zinciri ve öfkede kalkan fırlatma. Uyarı süreleri BossTuning'de (phantomTelegraph...); bunlar
    /// hasar, sayı, mesafe ve süreler. Açılmayan özellik kullanılmaz.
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

        [Header("Yankılı Kılıç (normal vuruş)")]
        [Tooltip("Kılıç indikten sonra aynı koniye inen hayalet yankı sayısı (0: yok; ötekiler bosslarda 0).")]
        [Min(0)] public int echoCount;
        [Min(0)] public int enragedEchoCount;
        [Tooltip("Yankılar arası süre (ilki kılıçtan bu kadar sonra).")]
        [Min(0.1f)] public float echoDelay = 0.7f;
        [Min(0)] public int echoDamage = 20;

        [Header("Hayalet Yansımalar")]
        [Min(1)] public int phantomCount = 2;
        [Min(1)] public int enragedPhantomCount = 3;
        [Tooltip("Hayaletlerin oyuncuya uzaklığı; oyuncunun bu kadar ötesine geçerler.")]
        [Min(0.5f)] public float phantomDistance = 2.6f;
        [Min(0)] public int phantomDamage = 25;
        [Tooltip("Hayaletin geçişi (sn).")]
        [Min(0.05f)] public float phantomDashSeconds = 0.25f;

        [Header("Lanetli Kılıç Yağmuru")]
        [Min(1)] public int bladeCount = 6;
        [Min(1)] public int enragedBladeCount = 9;
        [Tooltip("İşaretler arası süre (her biri oyuncunun o anki yerine).")]
        [Min(0.05f)] public float bladeInterval = 0.35f;
        [Tooltip("İşaretten kılıcın düşmesine kadar.")]
        [Min(0.1f)] public float bladeFallDelay = 0.8f;
        [Min(0.1f)] public float bladeRadius = 0.8f;
        [Min(0)] public int bladeDamage = 20;
        [Tooltip("Kılıç isabet ederse bu kadar sn alınan hasar artar.")]
        [Min(0f)] public float hexSeconds = 5f;
        [Tooltip("Lanetliyken alınan hasar artışı (0.2 = +%20).")]
        [Min(0f)] public float hexBonus = 0.2f;

        [Header("Ruh Zinciri")]
        [Min(0.1f)] public float chainSpeed = 11f;
        [Tooltip("Bağlıyken oyuncunun boss'tan en fazla uzaklığı.")]
        [Min(0.5f)] public float chainLength = 3f;
        [Min(0f)] public float chainSeconds = 3.5f;
        [Tooltip("Zincir gerilip oyuncuyu geri çekince verdiği hasar.")]
        [Min(0)] public int chainYankDamage = 5;

        [Header("Kalkan fırlatma")]
        [Min(0)] public int throwDamage = 30;
        [Min(0f)] public float throwDistance = 7f;
        [Min(0.1f)] public float throwSpeed = 12f;

        /// <summary>Bu öfke durumunda yankı, hayalet ve kılıç sayısı.</summary>
        public int Echoes(bool enraged) => enraged ? enragedEchoCount : echoCount;
        public int Phantoms(bool enraged) => enraged ? enragedPhantomCount : phantomCount;
        public int Blades(bool enraged) => enraged ? enragedBladeCount : bladeCount;
    }
}
