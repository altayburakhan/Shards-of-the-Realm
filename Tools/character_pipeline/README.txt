Parçalı karakter araçları (Faz 10) - Python 3, ek kütüphane gerekmez.

png.py              Basit PNG okuma/yazma.
eyefix.py           Kareleri sabit palete çeker; kafadaki göz bebeğini ayrı mavi tona taşır (göz rengi boyanabilsin).
runattack_body.py   Koşarken saldırı birleşik kareleri: kemer üstü saldırıdan, bacaklar koşudan.
hands.py            Gövde karelerinde ten rengine bakıp el adaylarını bulur (hands.json).
sockets.py          El adaylarından silah/kalkan soketlerini çıkarır (kurallar ve elle düzeltmeler içinde).
export_sockets.py   Soketleri 8 yöne (sağ = sol aynası) ve koşarken-saldırı karelerine genişletir
                    -> Assets/_Project/Data/Characters/body_sockets.json (Unity bunu BodySockets.asset'e çevirir).
shield.py           Basit tahta kalkanın 5 görünüşü.

south_block.py      Aşağı bakan kalkan: gövde bekleme duruşunda kalır, kalkan gövdenin önüne kayar.

attack_skeleton.py  Saldırı (yatay yay, 4 kare) iskeletleri: PixelLab animate_with_skeleton_v3'e giden pozlar
                    (aşağı, sol, yukarı; sağ = sol aynası). Saldırı soketleri (el, kılıç açısı, önde/arkada)
                    doğrudan buradan okunur; el algılama yalnızca diğer animasyonlar için.
back_arm.py         Sırtı dönük saldırılarda kolu gövdenin arkasına alır (yukarı 1,2,3; yukarı-sol 1,2,3 -> aynası
                    yukarı-sağ). PixelLab'den gelen saldırı karelerine, koşarken saldırı birleşiminden önce uygulanır.
preview_rig.py      Unity açmadan önizleme: gövde karelerine kılıç ve kalkanı rig kurallarıyla oturtur.

Sıra: hands.py -> sockets.py -> runattack_body.py (attack ve block) -> export_sockets.py -> south_block.py,
      sonra Unity'de sahneleri yeniden kur. Gövde kareleri yeniden üretildiyse önce south_block.py bir kez
      (aşağı bakan kalkan karelerini bekleme karelerinden kopyalar) çalıştırılır.
Birim başına piksel Unity'de PixelArtTextureImporter.CharacterPixelsPerUnit'tedir (soketler de onu kullanır).
equip_art.py        PixelLab'den seçilen silah/kalkan adaylarını kırpar, kılıcın tutma noktasını bulur,
                    kalkanın önden görünüşünden çapraz/yan/arka görünüşleri türetir.
