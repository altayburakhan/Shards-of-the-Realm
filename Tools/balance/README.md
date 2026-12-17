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
python3 Tools/balance/denge_analizi.py                         # iki sınıf: savaşçı ve büyücü, 200 run/senaryo
python3 Tools/balance/denge_analizi.py --senaryo guc5,tank     # yalnız bu senaryolar (+ tipik)
python3 Tools/balance/denge_analizi.py --kamp 1 --isabet 0.5   # tam Kamp, daha az becerikli oyuncu
python3 Tools/balance/denge_analizi.py --seed 42               # aynı sonucu tekrar üret
python3 Tools/balance/denge_analizi.py --liste                 # senaryolar, yükseltme/eşya id'leri, düşmanlar
python3 Tools/balance/denge_analizi.py --sinif savasci         # yalnız savaşçı
python3 Tools/balance/denge_analizi.py --sinif buyucu          # yalnız büyücü (+ savaşçıyla karşılaştırma)
python3 Tools/balance/denge_analizi.py --bolge tapinak --kamp 0.75   # Yosunlu Tapınak (2. bölge) düşman ve bossları
python3 Tools/balance/denge_analizi.py --atolye Fighter:15     # her run'a Atölye takımı (alt sınıf:seviye)
```

| Seçenek | Anlamı |
|---|---|
| `--runs` | Senaryo başına run sayısı (varsayılan 200) |
| `--katlar` | Raporlanacak bölümler (varsayılan `1,4,8,12,16,20,24`) |
| `--kamp` | Kamp gelişimlerinin doluluğu, 0..1 |
| `--isabet` | Düşman saldırılarının isabet oranı; oyuncu becerisini temsil eder |
| `--akil` | Oyuncunun en iyi teklifi seçme olasılığı |
| `--bolge` | `zindan` (varsayılan) ya da `tapinak`: düşman ve bosslar Data/Regions/<bölge>.asset içeriğinden |
| `--sinif` | `ikisi` (varsayılan: önce savaşçı, sonra büyücü raporu), `savasci` ya da `buyucu` |
| `--atolye` | Her run'a Atölye takımı ekler: `AltSınıf:seviye` (Fighter, Sentinel, Elementalist, Runesmith) |
| `--kaydetme` | Raporu dosyaya yazma |

Her rapor `raporlar/<tarih>_seed<seed>[_buyucu|_ikisi].txt` dosyasına, ilk satırında komutla birlikte kaydedilir. Böylece bir denge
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
7. **Büyücü - savaşçı** (büyücü raporunda): aynı ayarlarla savaşçının tipik run'larıyla bölüm bölüm güç oranı,
   öldürme süresi, dayanma ve sürü sonrası can; senaryoların sürü çarpanı.

Yeni senaryo eklemek için dosyadaki `SCENARIOS` listesine bir sözlük eklemek yeter. Kesin alınan yükseltmeler,
baştan takılı ekipman, Kamp doluluğu ve Kan Ayı gibi ayarlar verilebilir.

## Sınıflar

Yükseltmeler asset'teki `classId`'ye, ekipman `EquipmentDefinition.FitsClass` kuralına göre süzülür: savaşçıya asa,
odak ve büyücü yükseltmesi çıkmaz; büyücüye kılıç ve kalkan düşmez, giysiler ortaktır. Büyücüde başlangıç değerleri
`PlayerClassLoadout`'tan (can, ok hasarı, atış beklemesi), Kamp ağacı `MetaUpgrades/Mage/` klasöründen okunur.

Büyücünün hasarı (`evaluate_mage`) oyundaki sabitlerle yaklaşıklanır:

- **Atış:** çubuk kapasitesi (3, Geniş Çubuk'la 5'e kadar) × ortalama doluluk `BAR_FILL`; yuva başına temel 5,
  türetilmiş 8, üçlü 12 hasar (Simya'yla daha çok türetilmiş ve üçlü). Bekleme `0,4 sn × (1 + Σ element ağırlığı)`.
  Güç oranı = Saldırı / temel ok hasarı (oyundaki gibi).
- **Tepkime:** atış başına `REACTIONS_PER_CAST` olasılıkla türetilmiş kadar hasar.
- **Yankı:** birleşme (+15) ve tepkime (+20) doldurur; dolunca hayaletler `ECHO_USE` payıyla atışları tekrarlar.
- **Rünler:** tek hedefe küçük katkı (`FORK_SINGLE`, `BOUNCE_SINGLE`, ...), asıl değerleri **sürü çarpanında**.
- **Asa / odak:** asanın elementi atışların ~%55'inde güçlendirir; odaklar yanık, zincir, delme ve tarif atışına katkı.
- **İsabet:** mermi hareketli düşmana `ACCURACY` oranında değer; uzaktan atan büyücüye gelen isabet
  `MAGE_RANGE_HIT` ile çarpılır.
- **Toprak senaryosu:** yalnız Toprak atan büyücü, Toprağa dirençli düşmanlara (yarasa, balçık) karşı.
- **Gecikme:** yalnız ağır mermiye (`HEAVY_SHARE`) işler; 2. seviyeden sonraki tuzaklar (`DelayMines`) da sayılır.
- **Kamp ağacı (büyücü):** Büyü Gücü, Üçlü Dizilim, Ruh Emici, Tepkime Dalgası, Uzun Yankı, Işınlanma Darbesi ve
  Patlayan Varış (ışınlanma beklemesi Kamp'la kısalır); korumalar Mana Kalkanı / Kristal Kalkan (dövüş başına
  `WARD_REFILLS` kez dolan can), Toprak Zırhı (`EARTH_UPTIME` kadar açık) ve Su Şifası (atışların `WATER_SHARE`
  kadarı Su içerir).

## Güç endeksi ve Kamp kesişimleri (iki sınıf)

- **Güç** = etkin DPS × sürü payı × etkin can. Sürü payı `CROWD_SHARE` (dövüşlerin bu kadarı 4'lü sürüye karşı):
  büyücüde sürü çarpanı (bir atışın kaç düşmana değdiği), savaşçıda savurmanın yayılması. Böylece rünler, zincir ve
  Usta Savaşçı gibi sürü yükseltmeleri değer görür.
- **Son Nefes / Yankı Kaçışı** etkin cana azami canın `LAST_BREATH_VALUE` kadarını, **İkinci Rüzgâr / Kristal Koza**
  iyileşme oranı kadarını ekler.
- 2026-11-20 öncesi raporlar bu iki eklemeden önce alındı; güç sayıları onlarla birebir karşılaştırılmaz.

Bu sabitler dosyanın başında, açıklamalarıyla durur; oyun testinden sonra gerçeğe göre ayarlanabilir. Büyücü
sayıları savaşçıdakinden daha çok varsayıma dayanır, en güvenilir kısım senaryoların birbirine göre durumudur.

## Modelin sınırları

- Zamanlamaya ve konuma bağlı etkiler sayılmaz: blok, kusursuz blok, karşı vuruş, itme, hareket hızı. Bu etkilere
  dayanan yükseltmeler gerçeğinden zayıf görünür; rapor bunları not olarak belirtir.
- Kanama ve ritim gibi süreli etkiler ortalama doluluk varsayımıyla yaklaşıklanır.
- Ekipmanın yalnız değerleri sayılır; özel etkileri (ör. giysi takımı yetenekleri) sayılmaz.
- Oyuncu becerisi tek parametredir (`--isabet`). Mutlak sayılar bu varsayıma bağlıdır; senaryolar arasındaki göreli
  karşılaştırma daha güvenilirdir.

## Atölye (alt sınıf ekipmanı)

Parçalar `World/Crafting/CraftedGear.cs`'den okunur: aşamalar (tierin 1/6/11/21. seviyesinde katılan değerler ve Turuncu
40'taki toplamları), tier çarpanları ve özellikler; kodda değer değişince analiz de değişir. İlerleme 1..200 (her tier
40 seviye; tier atlatmada bir özellik, 5. özellik Turuncu 40'ta). Senaryolar: savaşçıda Dövüşçü takımı Beyaz 40 /
Mavi 40 / Turuncu 40 ve Sentinel Turuncu 40, büyücüde Elementçi aynı üçü ve Rünbilimci Turuncu 40 (`atolye40`,
`atolye120`, `atolye200`, `atolye200s` / `atolye200r`). `--atolye Fighter:80` her run'a Yeşil 40 takımı ekler.

Yaklaşım: zindanda bulunan eşya Atölye parçasıyla aynı ya da daha yüksek tierdeyse oyuncu onu takar, değilse Atölye
parçasını taşır (parçanın tieri ilerlemesinden). Aynı tierde hangisinin üstün olduğu ayrıca tartılmaz.

## Malzeme ekonomisi (Atölye ilerleme hızı)

Ayrı script: `python3 Tools/balance/malzeme_ekonomisi.py` (seçenekler: `--alt-sinif Fighter`, `--kariyer 40`,
`--atolye-payi 0.5`, `--olum-payi 0.5`, `--tavan 300`, `--seed`). Dört alt sınıf için yazar:

1. Bir parçanın 1 → 25 toplam bedeli (altın + malzeme, tier tier).
2. Koşu başına ortalama gelir: 8., 16. bölüme kadar ve zafer koşularında, takımın malzemeleri tier tier ve kasaya
   giden altın.
3. Takımın (5 parça: silah, kalkan/odak, zırh/cübbe, ayakkabı, eldiven) en düşük parçasının üretmeye ve her tierin 40. seviyesine kaçıncı koşuda vardığı (medyan;
   tier atlatmalar dahil). Senaryolar:
   hep 8, hep 16, hep zafer ve gelişen oyuncu (4. bölümden başlar, her koşu bir bölüm ileri).
4. Darboğaz: yükseltmeyi en çok bekleten malzeme.

Değerler C#'tan okunur: düşme olasılıkları `CraftMaterials.cs` (MaterialDrops), maliyet `CraftedGear.cs`, eritme
`ItemStash.cs`, altın `GoldDrops.cs`; düşman sayısı, elit, tür ağırlıkları ve tier tablosu `denge_analizi.Game`'den.
Sınırlar: kırılan eşyalar, gizli sandıklar, oda kuralları sayılmaz; bulunan her eşya koşu sonunda eritilir; oyuncu
Atölye'de çalıştığı alt sınıfla oynar.

## Altın verimi (SHA-181)

`python3 Tools/balance/altin_verimi.py` — Kamp ve Atölye'ye (Demirci) verilen altının güç verimi: koşu başına gelir, her Kamp
düğümünün 100 altın başına güç artışı (bölüm 1 / 8 / 16 / 24), Kamp ve Atölye eğrileri (altın → güç çarpanı, kaç koşu),
yükseltmesiz koşunun Kamp'la nereye kadar gittiği ve aynı altına Kamp mı Atölye mi. Kamp/Atölye ayarı değişince çalıştır.
