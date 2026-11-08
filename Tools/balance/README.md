# Denge Analizi (Balance Analyzer)

*Shards of the Realm* için Monte Carlo tabanlı oyun dengesi analiz aracı.

> **EN:** A Monte Carlo balance simulator for a Unity roguelike. It reads the game's live data straight from Unity
> YAML assets and C# constants, then simulates hundreds of runs per scenario. Each run models upgrade offers,
> equipment drops, tier odds, enemy scaling and damage-type resistances with the game's own formulas. The output is a
> statistical report: power curves, percentiles against a reference run, verdicts ("too strong / balanced / too
> weak"), boss time-to-kill and the marginal value of each upgrade. Balance changes can be checked in seconds
> instead of by hand-playing floors.

## Neden

Bir değer değiştiğinde (ör. "Güç %20 yerine %15 olsun") etkisini görmek için bölümleri tek tek oynamak yavaş ve
yanıltıcıdır: tek bir run şansa bağlıdır. Bu araç aynı soruyu yüzlerce run üzerinden istatistikle cevaplar:

- Bu yükseltmeye yüklenen oyuncu tipik oyuncudan ne kadar güçlü?
- Hangi teklif her seferinde seçilir (baskın), hangisi hiç değer katmaz?
- Düşmanlar oyuncudan hızlı mı güçleniyor; hangi bölümde zorluk sıçrıyor?
- Kalıcı gelişim (Kamp), run içindeki seçimleri gölgeliyor mu?

## Nasıl çalışır

1. **Veriyi oyundan okur.** Hiçbir değer elle girilmez. Kaynaklar:
   - Unity asset'leri: yükseltmeler, düşmanlar, bosslar, 105 ekipman parçası, Kamp gelişimleri, düşman dengesi ve hasar
     tipi tablosu.
   - `Player.prefab`.
   - C# sabitleri, regex ile: kritik çarpanı, azalan getiri katsayısı, teklif ağırlıkları, tier olasılıkları, eşya
     seviyesi ölçeği.

   Oyunda bir değer değişince analiz de kendiliğinden değişir.
2. **Oyunun formüllerini aynen uygular:**
   - Değer hesabı: `(temel + eklemeler) × (1 + yüzdeler)`. Yetenek yüzdeleri büyükten küçüğe sıralanır ve her biri bir
     öncekinin 0,85 katıyla eklenir.
   - Zırh: `Zırh / (Zırh + 100)`, fiziksel dirençle çarpılarak birleşir.
   - Diğerleri: eşya seviyesi ölçeği, düşman büyümesi, düşman havuzu ağırlıkları, hasar tipi direnç ve bağışıklıkları.
3. **Run'ları benzetir.** Her bölümde:
   - Ağırlıklı sandık teklifleri gelir; oyuncu çoğunlukla en iyisini, bazen rastgele seçer.
   - Boss ve elit küreleri düşer.
   - Ekipman düşer (rastgele yuva ve tier) ve daha iyiyse takılır.
4. **Ölçer:**
   - Tek hedef DPS, etkin can.
   - Ortalama düşmanı öldürme süresi ve kaç vuruşunu kaldırdığın.
   - 4'lü sürüden sonra kalan can, boss savaşı süresi.
   - Güç endeksi: etkin DPS × etkin can.
5. **Karşılaştırır.** Her senaryonun medyanı tipik run dağılımına göre yüzdelik ve kat olarak verilir. Karar eşikleri
   bunlardan çıkar: ÇOK GÜÇLÜ, güçlü, dengeli, zayıf, ÇOK ZAYIF.

## Kullanım

Proje kökünden (Python 3 ve PyYAML gerekir):

```
python3 Tools/balance/denge_analizi.py                         # 20 senaryo, 200 run/senaryo
python3 Tools/balance/denge_analizi.py --senaryo guc5,tank     # yalnız bu senaryolar (+ tipik)
python3 Tools/balance/denge_analizi.py --kamp 1 --isabet 0.5   # tam Kamp, daha az becerikli oyuncu
python3 Tools/balance/denge_analizi.py --seed 42               # aynı sonucu tekrar üret
python3 Tools/balance/denge_analizi.py --liste                 # senaryolar, yükseltme/eşya id'leri, düşmanlar
```

| Seçenek | Anlamı |
|---|---|
| `--runs` | Senaryo başına run sayısı (varsayılan 200) |
| `--katlar` | Raporlanacak bölümler (varsayılan `1,4,8,12,16,20,24`) |
| `--kamp` | Kamp gelişimlerinin doluluğu, 0..1 |
| `--isabet` | Düşman saldırılarının isabet oranı; oyuncu becerisini temsil eder |
| `--akil` | Oyuncunun en iyi teklifi seçme olasılığı |
| `--kaydetme` | Raporu dosyaya yazma |

Her rapor `raporlar/<tarih>_seed<seed>.txt` dosyasına, ilk satırında komutla birlikte kaydedilir. Böylece bir denge
değişikliğinden önceki ve sonraki raporlar yan yana konup karşılaştırılabilir. Örnek çıktı için
[`ornek_rapor.txt`](ornek_rapor.txt) dosyasına bak.

## Rapor bölümleri

1. **Tipik run eğrisi:** Bölüm bölüm medyan değerler, %10–%90 aralığıyla. Zorluk sıçramaları ve çok kolay ya da
   süngerimsi bölümler için otomatik yorum.
2. **Senaryolar:** Örneğin 5x Güç, cam top, tank, sınıf dalları, Kamp boş/dolu, baştan turuncu ekipman, bağışıklıkla
   karşılaşan Kan Kılıcı ve Kan Ayı. Her biri için kat, yüzdelik ve karar.
3. **Bosslar:** Öldürme süresi ve kaldırılan boss vuruşu sayısı.
4. **Örnek tipik build.**
5. **Marjinal değer:** Tipik build'e bir yükseltme daha eklenince güç ne kadar artar. Baskın ve değersiz teklifleri
   işaretler.
6. **Özet uyarılar.**

Yeni senaryo eklemek için dosyadaki `SCENARIOS` listesine bir sözlük eklemek yeter. Kesin alınan yükseltmeler,
baştan takılı ekipman, Kamp doluluğu ve Kan Ayı gibi ayarlar verilebilir.

## Modelin sınırları

- Zamanlamaya ve konuma bağlı etkiler sayılmaz: blok, kusursuz blok, karşı vuruş, itme, hareket hızı. Bu etkilere
  dayanan yükseltmeler gerçeğinden zayıf görünür; rapor bunları not olarak belirtir.
- Kanama ve ritim gibi süreli etkiler ortalama doluluk varsayımıyla yaklaşıklanır.
- Ekipmanın yalnız değerleri sayılır; özel etkileri (ör. giysi takımı yetenekleri) sayılmaz.
- Oyuncu becerisi tek parametredir (`--isabet`). Mutlak sayılar bu varsayıma bağlıdır; senaryolar arasındaki göreli
  karşılaştırma daha güvenilirdir.
