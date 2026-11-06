Parçalı karakter araçları (Faz 10) - Python 3, ek kütüphane gerekmez.

El kuralı: kılıç her yönde karakterin SAĞ, kalkan SOL elinde. Aynalama eli değiştirir: doğu yönleri (sağ, sağ-aşağı,
sağ-yukarı) batı karelerinin aynasıdır ama saldırı, kalkan ve kalkan vuruşunda batı karesinin ÖBÜR kolla çizilmiş
hali aynalanır. Bu kaynaklar variants/ klasöründedir (body_<anim>_<yön>~m_<i>.png, batı koordinatında); soketlerde
'<yön>~m' anahtarları. Bekleme/koşu kareleri ortaktır (eller boş), yalnızca soketleri ~m kuralıyla kurulur.

png.py              Basit PNG okuma/yazma.
eyefix.py           Kareleri sabit palete çeker; kafadaki göz bebeğini ayrı mavi tona taşır (göz rengi boyanabilsin).
runattack_body.py   Koşarken saldırı birleşik kareleri: kemer üstü saldırıdan, bacaklar koşudan ('<yön>~m': variants/
                    kaynağından, aynalanıp doğu adıyla yazılır).
hands.py            Gövde karelerinde (ve variants/ ~m karelerinde) ten rengine bakıp el adaylarını bulur (hands.json).
sockets.py          El adaylarından silah/kalkan soketlerini çıkarır (el kuralı ve elle düzeltmeler içinde).
export_sockets.py   Soketleri 8 yöne (doğu = batının ~m soketlerinin aynası) ve koşarken-saldırı karelerine genişletir
                    -> Assets/_Project/Data/Characters/body_sockets.json (Unity bunu BodySockets.asset'e çevirir).
shield.py           Basit tahta kalkanın 5 görünüşü.

south_block.py      Aşağı bakan kalkan: kareler iskeletle üretildi (attack_skeleton.py BLOCK); kılıç soketi bekleme
                    karesinden, kalkan soketi iskeletin elinden.

attack_skeleton.py  Saldırı (yatay yay, 4 kare), aşağı kalkan ve kalkan vuruşu (bash) iskeletleri: PixelLab
                    animate_with_skeleton_v3'e giden pozlar (~m: doğu yönlerinin kaynakları). Saldırı soketleri (el, kılıç açısı,
                    önde/arkada) doğrudan buradan okunur. Bash: kalkan soketi çizimdeki kalkan elinden (hands.py),
                    sırtı dönük yönlerde başın yanından taşan sabit yerden (BASH[..]['peek']); kılıç bekleme elinde.
run_skeleton.py     Aşağı/yukarı koşu iskeletleri (kollar ve bacaklar çapraz zıt sallanır); PixelLab çıktısı body_run_*
                    karelerine yazılır, sonra runattack_body.py (attack ve block) ve rebuild_sockets.py.
back_arm.py         Sırtı dönük saldırılarda kolu gövdenin arkasına alır (yukarı 1,2,3; eski yukarı-sol, şimdi
                    variants/ sol-yukarı~m). PixelLab'den gelen saldırı karelerine, birleşik karelerden önce uygulanır.
roll_skeleton.py    Yukarı takla iskeletleri (aşağı artık PixelLab pixminimax'tan; iskelet yalnızca yukarıda kullanılıyor) (çömel, öne kapan, top ol, çömel; yukarısı aşağının aynası, yüz gizli):
                    PixelLab animate_with_skeleton_v3'e bekleme karesiyle gider.
roll_body.py        Takla kareleri (yön başına 4): aşağı ve sol PixelLab pixminimax'tan, yukarı roll_skeleton.py ile; hepsi
                    bekleme karesinden üretildiği için karakterle aynı boyda. Çaprazlar yan taklayı kullanır, doğu
                    aynalanır. Soket yok (taklada kılıç/kalkan gizli); sonra eyefix.py.
mirror_east.py      Doğu yönlerinin saldırı/kalkan/vuruş karelerini variants/ ~m kaynaklarının aynası olarak yazar.
preview_rig.py      Unity açmadan önizleme: gövde karelerine kılıç ve kalkanı rig kurallarıyla oturtur.

Sıra: mirror_east.py -> runattack_body.py (attack ve block; ~m yönler dahil) -> hands.py -> sockets.py ->
      export_sockets.py -> south_block.py,
      sonra Unity'de sahneleri yeniden kur.
Birim başına piksel Unity'de PixelArtTextureImporter.CharacterPixelsPerUnit'tedir (soketler de onu kullanır).
equip_art.py        PixelLab'den seçilen silah/kalkan adaylarını kırpar, kılıcın tutma noktasını bulur,
                    kalkanın önden görünüşünden çapraz/yan/arka görünüşleri türetir.
armor_frames.py     Zırh katmanı: transfer_outfit ile zırh giydirilmiş kaynak karelerden gövdenin bütün karelerinin
                    zırh katmanını çıkarır (doğu ve koşarken-saldırı kareleri mirror_east.py / runattack_body.py ile;
                    ikisi de VARIANTS ortam değişkeniyle başka bir ~m klasörü alabilir). Takla karelerinde zırh yok. Çıktı sınıfın sabit görünüşüdür (Art/Characters/WarriorArmor); takılan zırhlar karakterde görünmez.
