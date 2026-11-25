using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Bir boss'un değerleri, Unity'den düzenlenir (Data/Bosses altında). BossController uyanınca bunları kullanır;
    /// sahne kurucusu asset'i yalnızca yoksa varsayılanlarla kurar, sonraki kurulumlarda dokunmaz.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Boss Definition", fileName = "BossDefinition")]
    public class BossDefinition : ScriptableObject
    {
        [Header("Genel")]
        public string displayName = BossController.DisplayName;
        [Min(1)] public int maxHealth = BossController.DefaultMaxHealth;
        [Min(0f)] public float moveSpeed = 1.6f;
        [Tooltip("Hücumdaki koşu hızı.")]
        [Min(0f)] public float chargeSpeed = 11f;
        [Tooltip("Vuruşlarının oyuncuyu itme kuvveti.")]
        [Min(0f)] public float knockback = 7f;

        [Header("Kristal parçası")]
        [Tooltip("Yenilince verdiği parçanın tableti (biyom; ör. dungeon). Boş: parça vermez.")]
        public string shardTablet = "";
        [Tooltip("Tabletteki sırası (0, 1, 2); -1: parça vermez.")]
        public int shardIndex = -1;

        [Header("Müzik")]
        [Tooltip("Bu boss çıkınca çalan müzik (DungeonMusic). Boş: zindanın ortak boss müziği.")]
        public AudioClip music;

        [Header("Tanıtım (ilk karşılaşmada çıkan pencere)")]
        [TextArea(2, 5)] public string encounterText;
        [TextArea(1, 3)] public string encounterTip;

        // Oyunda görünen yazılar tr.txt'den (anahtar asset adından: boss.MadSoldier.name); alanlar yedektir.
        public string Name => Loc.GetOr($"boss.{name}.name", displayName);
        public string EncounterText => Loc.GetOr($"boss.{name}.encounter", encounterText);
        public string EncounterTip => Loc.GetOr($"boss.{name}.tip", encounterTip);

        /// <summary>Dil dosyasına yazılacak (anahtar, metin) çiftleri.</summary>
        public IEnumerable<(string key, string text)> LocalizableTexts()
        {
            yield return ($"boss.{name}.name", displayName);
            yield return ($"boss.{name}.encounter", encounterText);
            yield return ($"boss.{name}.tip", encounterTip);
        }

        [Header("Hasarlar")]
        [Min(0)] public int slashDamage = 20;
        [Min(0)] public int slamDamage = 25;
        [Min(0)] public int chargeDamage = 30;
        [Min(0)] public int spinDamage = 20;
        [Min(0)] public int stompDamage = 15;

        [Header("Saldırı biçimi")]
        [Tooltip("Kılıç/balta savurmasının koni açısı (derece).")]
        [Range(10f, 360f)] public float slashArc = 120f;
        [Tooltip("Yer sarsıntısının oyuncuyu ittiği mesafe.")]
        [Min(0f)] public float stompPushDistance = 2f;
        [Tooltip("Hücum oyuncuya çarpınca oyuncuyu bu kadar sn sersemletir (0: sersemletmez).")]
        [Min(0f)] public float chargeStunSeconds;
        [Tooltip("Hücum oyuncuyu yana iter (açık) ya da önüne katar (kapalı).")]
        public bool chargePushesAside;
        [Tooltip("Hücumun vurduğu genişlik (yerdeki uyarı şeridi de bu genişlikte).")]
        [Min(0.1f)] public float chargeWidth = 1.4f;

        [Header("Öfke (can yarıya inince)")]
        [Tooltip("Öfkede kılıç konisine eklenen açı (derece).")]
        [Min(0f)] public float enragedSlashArcBonus;
        [Tooltip("Öfkede kılıcın menzili (0: değişmez).")]
        [Min(0f)] public float enragedSlashReach;
        [Tooltip("Öfkede hücum genişliğinin çarpanı (1: değişmez).")]
        [Min(0.1f)] public float enragedChargeWidthMultiplier = 1f;

        [Header("Zamanlama ve saldırı düzeni")]
        public BossTuning tuning = new BossTuning();

        [Header("Kalkan, hamle, mühür (Lanetli Şövalye)")]
        public KnightTuning knight = new KnightTuning();
    }
}
