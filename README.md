# Havayolu Simülatörü

Unity ile yapılmış bir havayolu yönetim oyunu.

- 3.000'den fazla havalimanı ve gerçek havayollarıyla rekabet
- 40 uçak tipi, kabin düzeni, bakım ve geliştirmeler
- 3D canlı havalimanı, büyüyen üsler ve inşaatlar
- Pilot ve kabin ekibi, tip eğitimi ve kaptanlığa terfi
- Sesli telsiz konuşmaları ve kapı anonsları (Windows Türkçe sesiyle)
- Nadir de olsa uçak kazası: riskli kararların bedeli ağır
- Diğer havayollarının trafiği ve kalkış-iniş tablosu
- Kendi adın, logon ve uçak kaplaman
- Motor, kalkış, iniş, anons, telsiz ve alarm sesleri
- Kule ve yer operasyonu: iniş, geri itme, taksi ve kalkış izinleri; yakıt, bagaj, ikram ve temizlik araçları
- Acil çağrılarda uçağın havadaki canlı görüntüsü
- Yeni pistler, helikopter hangarı ve geliştirdikçe büyüyen terminal
- Terminal kapı sayısı tesis seviyesiyle büyür (7, 9, 11 kapı) ve yeni kanatlar gerçekten eklenir
- Çeşitli trafik: her havayolu kendi filosundan uçak ve kendi renk düzeniyle gelir, uçaklar yerde birbirinin içine girmez
- Çok daha fazla uyarı ve olay: 35 karar olayı ve günlük hava, trafik, bakım uyarıları
- Ana terminal: kemerli cam bölmeler, ağaç kolonlar ve yelken çatı (İstanbul Havalimanı esinli)
- Pistler: en çok 5 (4 seviye), yaklaşma ışıkları, Kule panelinde kısa pist düğmeleri
- Havayolu boyaları: 110 şirket (rakipler + yeni trafik şirketleri) marka renkleri, kuyruk işareti ve gövde yazısıyla iner
- Kargo: kargo terminali kargo uçaklarının (8 tip, 8,5-134 ton) kilidini açar; kargo uçakları ton-kilometre geliriyle çalışır; FedEx, UPS, DHL gibi 8 kargo şirketi de iner
- Otomatik bilet fiyatı (rota başına veya hepsine): %90+ doluluk ya da en yüksek kâr, her gün yeniden ayarlanır; havalimanı listesinde rota açmadan tahmini doluluk ve kâr
- Uydu terminal: ana terminalin karşısında ikinci bir iskele, +4 kapı (iki seviye); pistler daha geride
- İkinci uydu iskelesi: kendi taksi yoluyla, +4/+8 kapı (C kapıları); pistler iskeleler büyüdükçe uzağa kayar
- VIP filo: 31 helikopter ve iş jeti satın al, özel işlere gönder
- Sponsorluk: sponsor anlaşmaları ve kendi sponsorlukların

## Modeller

Uçaklar ve yer araçları Blender (5.2 LTS) betiğiyle üretilir; ölçüler `Veri.cs` içinden okunur:

```
blender -b -P blender/uret.py
```

## Derleme

Unity 6 (6000.0.40f1) ile `Oyun` klasörünü aç ya da komut satırından:

```
Unity.exe -batchmode -quit -projectPath Oyun -executeMethod Derle.Windows
```

Çıktı yolu `Oyun/Assets/Editor/Derle.cs` içinde ayarlıdır.
