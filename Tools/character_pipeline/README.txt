Parçalı karakter araçları (Faz 10) - Python 3, ek kütüphane gerekmez.

png.py              Basit PNG okuma/yazma.
eyefix.py           Kareleri sabit palete çeker; kafadaki göz bebeğini ayrı mavi tona taşır (göz rengi boyanabilsin).
runattack_body.py   Koşarken saldırı birleşik kareleri: kemer üstü saldırıdan, bacaklar koşudan.
hands.py            Gövde karelerinde ten rengine bakıp el adaylarını bulur (hands.json).
sockets.py          El adaylarından silah/kalkan soketlerini çıkarır (kurallar ve elle düzeltmeler içinde).
export_sockets.py   Soketleri 8 yöne (sağ = sol aynası) ve koşarken-saldırı karelerine genişletir
                    -> Assets/_Project/Data/Characters/body_sockets.json (Unity bunu BodySockets.asset'e çevirir).
shield.py           Basit tahta kalkanın 5 görünüşü.

Sıra: hands.py -> sockets.py -> export_sockets.py, sonra Unity'de sahneleri yeniden kur.
equip_art.py        PixelLab'den seçilen silah/kalkan adaylarını kırpar, kılıcın tutma noktasını bulur,
                    kalkanın önden görünüşünden çapraz/yan/arka görünüşleri türetir.
