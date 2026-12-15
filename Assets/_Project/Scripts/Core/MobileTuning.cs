using UnityEngine;

namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Telefonda oyunu kolaylaştıran değerler (SHA-136; PC'de hiçbiri işlemez). Dokunmatikte nişan ve kaçış klavye/fare
    /// kadar keskin olmadığı için oyuncu daha az hasar alır ve düşmanlar biraz yavaştır. Ayar için tek yer burası.
    /// </summary>
    public static class MobileTuning
    {
        /// <summary>Oyuncunun aldığı hasarın çarpanı (düşman, boss, mermi, tuzak; can feda etmek hariç).</summary>
        public const float PlayerDamageTakenMultiplier = 0.75f;

        /// <summary>Düşmanların yürüme hızı çarpanı (SHA-240'ta 0,9'dan indi: düşman da oyuncu da fazla hızlıydı).</summary>
        public const float EnemySpeedMultiplier = 0.75f;

        /// <summary>Oyuncunun yürüme hızı çarpanı (SHA-240): daha sakin, kontrolü kolay yürüyüş. Takla hızı değişmez.</summary>
        public const float PlayerSpeedMultiplierValue = 0.85f;

        /// <summary>Oyuncunun yürüme hızı çarpanı (PC'de 1).</summary>
        public static float PlayerSpeed => Active ? PlayerSpeedMultiplierValue : 1f;

        /// <summary>
        /// Haritadaki düşman yoğunluğu çarpanı (SHA-240): kalabalık, mermi yağmurlu dövüşler. Telefon haritası yarı alan
        /// (SHA-238) olduğu için bölüm başına düşman sayısı PC'dekiyle aynı olur, ama yarı alanda (iki kat sık).
        /// </summary>
        public const float EnemyCountMultiplierValue = 2f;

        /// <summary>Haritadaki düşman yoğunluğu çarpanı (PC'de 1).</summary>
        public static float EnemyCount => Active ? EnemyCountMultiplierValue : 1f;

        /// <summary>Düşmanın saldırı hazırlığı (vurmadan önceki duraksama) bu kat uzun (SHA-205'te 1,5'ten kısaldı).</summary>
        public const float EnemyWindupMultiplier = 1.2f;

        /// <summary>Düşman yanına gelince saldırıya hazırlanmadan önce bu kadar bekler (sn; SHA-205'te 0,5'ten kısaldı).</summary>
        public const float EnemyEngageDelaySeconds = 0.1f;

        /// <summary>
        /// Telefonda hareket (SHA-164): joystick'le karakter kayıyor gibiydi. Çubuk bu kadar itilince tam hız (yön analog,
        /// hız değil; yüzen çubukta parmak hep tam itmiyor, hız dalgalanıyordu).
        /// </summary>
        public const float StickFullSpeedAt = 0.3f;

        /// <summary>
        /// Çubuğun ölü bölgesi (SHA-241; menzilin oranı, eski 0,08): ilk dokunuşta başparmağın yuvarlanması (temas noktası
        /// birkaç piksel yana kayar) yön sayılmasın. Ölü bölgeden sonra hız sıfırdan StickFullSpeedAt'e yumuşak çıkar
        /// (ölçekli dairesel ölü bölge; sınırda sıçrama yok).
        /// </summary>
        public const float StickDeadZone = 0.12f;

        /// <summary>
        /// Dört ana yöne mıknatıs (SHA-241, derece): yön sağ / sol / yukarı / aşağıya bu kadar yakınsa tam o yön olur. Ötesi
        /// serbest ama sürekli yayılır (çapraz yine tam 45°). Koridorlar eksen hizalı; parmak hafif eğik itse de karakter
        /// dümdüz yürür. 8 yön kilidi (SHA-205) değil: her açıya hâlâ gidilir. SHA-242: 12° dar kalıyordu, 30° oldu: her ana
        /// yön 60°'lik geniş bir dilim; çapraza ancak parmak bilerek çapraz itilince (ana yönden 30°'den fazla) gidilir.
        /// </summary>
        public const float CardinalMagnetDegrees = 30f;

        /// <summary>
        /// Köşe yardımı (SHA-235, telefon): dar koridorun ağzına tam hizalı girilmeyince karakter duvarın yüzüne takılıyordu.
        /// Önü düz duvarla kapalıyken yanda bu kadar (karo) içinde açıklık varsa karakter o yana kayar ve koridora girer.
        /// </summary>
        public static bool CornerAssist = true;

        /// <summary>Köşe yardımının yana bakma mesafesi (karo). Karakter çapı 0,6, koridor 1 karo.</summary>
        public const float CornerAssistReach = 0.4f;

        /// <summary>Açıklık sayılması için yan noktadan ileriye boş olması gereken mesafe (karo).</summary>
        public const float CornerAssistClearDistance = 0.5f;

        /// <summary>
        /// Telefonda haritadaki düşmanların altın ve malzeme çarpanı (SHA-239): telefon haritası yarı alan (SHA-238), düşman
        /// sayısı da yarıya indi; Kamp ve Atölye ilerlemesi yavaşlamasın. Dalga, bekçi ve boss ganimeti çarpılmaz.
        /// SHA-240: düşman yoğunluğu 2 kat olunca bölüm başına düşman sayısı PC'yle eşitlendi; ganimet çarpanı 1'e döndü
        /// (düşman başına altın, malzeme, küre ve iksir PC'deki gibi; toplam yine PC'yle aynı).
        /// </summary>
        public const float EnemyLootMultiplierValue = 1f;

        /// <summary>Haritadaki düşmanların altın / malzeme çarpanı (PC'de 1).</summary>
        public static float EnemyLootMultiplier => Active ? EnemyLootMultiplierValue : 1f;

        /// <summary>Telefonda tam hıza çıkma ve durma süreleri (sn; PC'de 0,07 / 0,09): parmak kalkınca hemen durur.</summary>
        public const float MoveAccelerationSeconds = 0.03f;
        public const float MoveDecelerationSeconds = 0.03f;

        /// <summary>
        /// Telefonda otomatik bloğun başlangıç şansı (SHA-200): kalkan her düşman saldırısına bu olasılıkla kalkar, her
        /// darbe bloklanmaz (sabit durup kazanılmasın). Kalkan, sandık kartı ve Kamp artırır (PlayerStat.AutoBlockChance).
        /// </summary>
        public const float AutoBlockBaseChance = 0.5f;

        /// <summary>Otomatik blok şansının üst sınırı: en güçlü yapıda da her darbe bloklanmaz.</summary>
        public const float AutoBlockMaxChance = 0.9f;

        /// <summary>
        /// Telefonda yere düşen ganimet (altın, eşya, malzeme, parşömen, iksir, kalıntı, küre) bu kat büyük (SHA-201):
        /// küçük ekranda zor fark ediliyordu.
        /// </summary>
        public const float LootScaleMultiplier = 1.4f;

        /// <summary>
        /// Telefonda yerdeki parşömenin simge boyu (karo; PC'de 1). Kök LootScale ile büyüdüğünden görünen boy bunun 1,4 katı
        /// (~0,7 karo): 9 birimlik dik ekranda 1,4 karo fazla iri duruyordu (SHA-218). Alma alanı kökle büyük kalır.
        /// </summary>
        public const float ScrollIconWorldSize = 0.5f;

        /// <summary>Telefonda uçan hasar / tepkime / can yazılarının boy çarpanı (SHA-218; PC'de 1).</summary>
        public const float WorldTextScaleValue = 0.75f;

        /// <summary>Uçan yazıların boy çarpanı (PC'de 1).</summary>
        public static float WorldTextScale => Active ? WorldTextScaleValue : 1f;

        /// <summary>Yerdeki ganimetin boyut çarpanı (PC'de 1).</summary>
        public static float LootScale => Active ? LootScaleMultiplier : 1f;

        /// <summary>
        /// Telefonda savaşçının kılıç savurma menzili bu kat uzun (SHA-215): dokunmatikte düşmana tam yanaşmak zor, savurma
        /// kısa kalıyordu. Otomatik saldırı, vuruş alanı ve savurma izi aynı menzili kullanır.
        /// </summary>
        public const float WarriorRangeMultiplierValue = 1.3f;

        /// <summary>Savaşçının savurma menzili çarpanı (PC'de 1).</summary>
        public static float WarriorRangeMultiplier => Active ? WarriorRangeMultiplierValue : 1f;

        /// <summary>Telefonda kameranın oyuncuya yetişme gecikmesi (Cinemachine damping; PC'de 0,3).</summary>
        public const float CameraDamping = 0.08f;

        /// <summary>
        /// Telefonda çubuk değeri: ölü bölgenin altında sıfır, StickFullSpeedAt'ten itibaren tam hız, arada yumuşak geçiş;
        /// yön korunur. PC'de değer aynen döner.
        /// </summary>
        public static Vector2 StickToMove(Vector2 stick)
        {
            if (!Active)
                return stick;
            var magnitude = stick.magnitude;
            if (magnitude < StickDeadZone)
                return Vector2.zero;
            var speed = Mathf.Clamp01((magnitude - StickDeadZone) / (StickFullSpeedAt - StickDeadZone));
            return MagnetToCardinals(stick / magnitude) * speed;
        }

        /// <summary>
        /// Birim yönü ana yönlere çeker (SHA-241): en yakın ana yönden sapma CardinalMagnetDegrees içindeyse sıfır, ötesi
        /// 45°'ye kadar doğrusal yayılır (süreksizlik yok). Uzunluk korunur.
        /// </summary>
        public static Vector2 MagnetToCardinals(Vector2 direction, float magnetDegrees = CardinalMagnetDegrees)
        {
            var length = direction.magnitude;
            if (length < 0.0001f || magnetDegrees <= 0f)
                return direction;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var cardinal = Mathf.Round(angle / 90f) * 90f;
            var offset = angle - cardinal;
            var abs = Mathf.Abs(offset);
            var magnet = Mathf.Min(magnetDegrees, 44f);
            var bent = abs <= magnet ? 0f : (abs - magnet) * 45f / (45f - magnet);
            var radians = (cardinal + Mathf.Sign(offset) * bent) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * length;
        }

        /// <summary>
        /// Telefonda yürüme yalnız 8 yöne (SHA-205): sağ, sol, yukarı, aşağı ve dört çapraz. Analog çubukta her açıya gidilince
        /// kontrol zorlaşıyordu. Sınır açısında titrememek için yön, komşu dilime 22,5 + SnapHysteresisDegrees derece geçmeden
        /// değişmez (sector: son yön, 0 = sağ, saat yönünün tersine 45'er derece; -1 = yok). Hız (uzunluk) korunur.
        /// </summary>
        public static Vector2 SnapToEightDirections(Vector2 move, ref int sector)
        {
            var magnitude = move.magnitude;
            if (!Active || magnitude < 0.0001f)
            {
                sector = -1;
                return move;
            }
            var angle = Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg;
            var nearest = ((Mathf.RoundToInt(angle / 45f) % 8) + 8) % 8;
            if (sector < 0 || Mathf.Abs(Mathf.DeltaAngle(angle, sector * 45f)) > 22.5f + SnapHysteresisDegrees)
                sector = nearest;
            var radians = sector * 45f * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * magnitude;
        }

        /// <summary>
        /// Telefonda yürüme 8 yöne kilitli mi. SHA-209'da kapandı: hareket yeniden serbest joystick (her açı); açılırsa
        /// SnapToEightDirections devreye girer.
        /// </summary>
        public static bool EightWayMove = false;

        /// <summary>8 yön kilidinin sınır payı (derece).</summary>
        public const float SnapHysteresisDegrees = 6f;

        private static bool? cached;

        /// <summary>Kolaylık açık mı (telefon ya da editörde mobil önizlemeyle Play; oyun başında bir kez okunur).</summary>
        public static bool Active
        {
            get
            {
                if (PlatformInfo.Override.HasValue)
                    return PlatformInfo.Override.Value;
                // Yalnızca oyun çalışırken: editör testleri (mobil önizleme açık olsa da) PC değerleriyle koşar.
                return Application.isPlaying && (cached ??= PlatformInfo.IsMobile);
            }
        }

        /// <summary>Oyuncunun alacağı hasar: telefonda azalır (en az 1; 0 olan 0 kalır).</summary>
        public static int PlayerDamage(int amount) =>
            Active && amount > 0 ? Mathf.Max(1, Mathf.RoundToInt(amount * PlayerDamageTakenMultiplier)) : amount;

        /// <summary>Düşmanın saldırı hazırlığı çarpanı (PC'de 1).</summary>
        public static float EnemyWindup => Active ? EnemyWindupMultiplier : 1f;

        /// <summary>Düşmanın menzile girince bekleyişi (PC'de 0).</summary>
        public static float EnemyEngageDelay => Active ? EnemyEngageDelaySeconds : 0f;

        /// <summary>Düşmanın hız çarpanı (PC'de 1).</summary>
        public static float EnemySpeed => Active ? EnemySpeedMultiplier : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => cached = null;
    }
}
