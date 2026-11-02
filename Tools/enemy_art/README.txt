Düşman kareleri (Faz 12) - Python 3, ek kütüphane gerekmez.

source/<düşman>/     PixelLab'den seçilen kaynaklar, 5 yön (south, south-west, west, north-west, north):
                     rotation_<yön>.png (bekleme), run_<yön>_<i>.png, attack_<yön>_<i>.png (4 kare);
                     idle_<yön>_<i>.png varsa bekleme onlardır (yarasa havada kanat çırpar).
                     İskelet, goblin ve okçu goblin: PixelLab v3 karakter (64 px) + pixminimax animasyon.
                     Yarasa: 8 yönlü nesne + v3 animasyon. Minotor: v3 karakter (128 px) + pixminimax.
                     Okçu iskelet: iskeletin PixelLab durumu ("Archer": yay ve sadak) + pixminimax; 96 px tuval;
                     kuzey atışında yaydan kopan ok despeckle.py 120 ile silindi. Dev iskelet: v3 karakter (112 px)
                     + pixminimax; 160 px tuval. İkisi de Kemik Kılıcı'nın yoldaşı ve düşman (okçu 14. bölümden).
                     Kalkanlı asker: v3 karakter (64 px) + pixminimax (run, attack 4 kare); kuzey ve kuzeybatı
                     koşusu kalkan taraf değiştirdiği için yeniden üretildi (eski kareler source/shield_soldier/rejected/).
                     Nekromant: v3 karakter (64 px) + pixminimax (run: süzülme, attack: asayı kaldırıp büyü, 4 kare).
                     Balçık: eski tek çizim referans verilerek v3 karakter (48 px) + v3 animasyon (run: zıplama, attack:
                     şişip atılma, 4 kare); batı koşusu önden döndüğü için yeniden üretildi (eski kareler source/slime/rejected/).
                     export: 64 px tuval (küçük balçık aynı kareleri 0.6 boyda kullanır).
                     Bombacı goblin: goblin karakterinin PixelLab durumu ("Bomber": kırmızı bandana, elinde fitilli bomba)
                     + pixminimax (run: bombayla koşu, attack: bombayı başının üstüne kaldırma, 4 kare); güneybatı
                     koşusunun 1-3. karelerinde turuncu çıkan bomba yerelde siyaha boyandı. export: 88 px tuval.
                     Lanetli Şövalye (son boss): v3 karakter (128 px) + pixminimax (run, attack, cast: kılıcı yere saplayıp
                     mor büyü, bash: kalkan darbesi, throw: kalkanı fırlatma 8 kare; lunge: hamle 4 kare). export: 180 px tuval.
                     Fırlatılan kalkan ve süreli lanet simgesi: 32 px 1-direction object adayları, source/cursed_knight/vfx/.
export_enemy.py      Kaynakları ortalayarak tek tuvale genişletir, doğu yönlerini batının aynası olarak yazar
                     -> Assets/_Project/Art/Characters/Enemies/<Klasör>/<ad>_<anim>_<yön>_<i>.png
                     (düşmanlar 88 px, Minotor 180 px tuval; 52 px = 1 birim, ayaklar kare ortasının altında).
                     Minotor: stomp (8 kare, ayak 3. karede havada, 4. karede iner; yönler arası kareler hizalandı),
                     charge (7 kare; ilk geçiş karesi atıldı), stun (8 kare döngü, dönmeden sonra), spin (yönsüz, yalnızca minotaur_spin_south_*,
                     export_enemy 5 yön ister: elle 180 tuvale ortalandı). Ham kareler: source/minotaur/raw/.
contact_sheet.py     Kaynak karelerden kontrol sayfası (satır yön, sütun bekleme + animasyon kareleri).
despeckle.py         Gövdeye bağlı olmayan küçük piksel adacıklarını (toz, kopup uçan ok) siler.
arrow.py             Okçu goblinin oku (16x5).
export_vfx.py        PixelLab VFX "game pack" klibini (behind / front) karelere ayırır, ayaklar tuvalin ortasında
                     -> .../Enemies/<Boss>/Effects/<ad>_<i>.png. Kaynak zip'ler: source/mad_soldier/vfx/, source/minotaur/vfx/
                     (Minotor: whole klibi -> stomp_wave, sarsıntı dalgasının tek patlaması;
                     dönme kasırgası behind -> spin_behind, front -> spin_front).
                     Elit auraları (goblin çevresinde çizildi): source/elite/vfx/elite_<element>_aura.zip
                     -> Enemies/Elite/Effects/<element>_behind|front_<i>.png (ateşin yalnızca front klibi var).

Sonra Unity'de sahneleri yeniden kur (SandboxSceneBuilder / DungeonSceneBuilder düşman prefab'larını karelerden kurar).
