# Farmland

Adada çiftlik kurma oyunu (hyper-casual). Unity 6 (6000.6.4f1) + URP, Android ve iOS.

Projede hiç hazır asset yok: bütün 3D modeller, dokular, HUD ikonları ve ses efektleri
oyun açılırken koddan üretiliyor. Sahne (`Assets/Scenes/Main.unity`) boş; her şeyi
`Game.cs` kuruyor.

## Çalıştırma

Unity Hub > Add > bu klasör. `Assets/Scenes/Main.unity` açıkken Play.
Editörde fare ile sürükleyerek ya da WASD ile yürünür; Space ağaç sallamada dokunuş sayılır.

## Oynanış

- **Tek para birimi altın;** zümrüt yalnızca kostüm ve araç içindir.
- **Arazi ve tarla ayrı satılır:** önce su üstündeki halkadan araziyi alırsın, sonra arazinin
  üstünde çıkan halkadan tarlayı.
- **Tarla:** her tarla bütün olarak, adım adım işlenir: tamamı ekilmeden sulanamaz, tamamı
  sulanıp olgunlaşmadan biçilemez. Tarlanın üstündeyken ortadaki buton sıradaki aleti gösterir
  (tohum → damla → orak). Bir kez basınca alet açılır (buton yeşil olur, karakter aleti eline alır)
  ve yürüdükçe çevresindeki 4 hücre (2×2) işlenir; adım tarlanın tamamında bitince alet kendiliğinden
  kapanır ve buton sonraki alete döner. Büyürken buton çıkmaz.
  Ürünler: havuç, çilek, patates, pamuk, lavanta, ananas, karpuz, üzüm, acı biber.
  Sulanan ürün 2 saniyede olgunlaşır. Biçtikçe ürün seviye atlar (+%15 fiyat).
- **Adalar (her birinin zemini ve meyve ağacı farklı):** ana ada (çayır: portakal, şeftali),
  ahır adası (sonbahar: elma), lavanta adası (mor: erik; arı kovanları), kaz & ördek çiftliği
  (yosun yeşili: armut), balık çiftliği (kar: yaban mersini), hayvan adası (kumsal: hindistan cevizi),
  buğday adası (kil: incir, muz; büyük buğday tarlası ve meyve bahçesi), fırın adası (çiçekli: kiraz), üzüm adası
  (savan: nar), karpuz adası (nane, büyük ada ve büyük tarla: limon), biber adası (volkanik: ejder meyvesi).
- **İçecek fabrikaları:** üzüm, karpuz ve biber adalarında tarlanın yanında ayrı satın alınan bir
  fabrika vardır (üzüm suyu, karpuz suyu, acı sos; 2 ürün → 1 şişe). Fabrikanın önündeki halkada
  ürün teslim edilir, fabrika yükseltilir ve adanın işçisi tutulup yükseltilir (ahırdan değil).
  Bu işçi tarlayı işler ve hasadı fabrikaya taşır; şişeler rafta birikir.
- **Giriş ve ipuçları:** oyun açılışında başlık ve kamera inişi vardır (dokununca atlanır). İlk 8 satın
  almaya kadar ekranın altında ne yapılacağını söyleyen ipucu bandı çıkar; tarlada her adım bitince
  ("Ekildi!", "Sulandı!", "Hasat zamanı!") yazı çıkar. Yeni açılan uzak araziye kamera kısa süre döner.
- **Tabelalar:** her satın alma halkasının üstünde ne alındığını yazan bir tabela vardır
  (örn. "Çilek Tarlası", "Ahır ve Ambar"). Metinler `Loc.cs` içindeki `pad_*` anahtarlarındadır.
- **Ağaçlar:** butona bas, hızlı dokunarak salla. Çok kazandıran meyve daha geç dolar (5–11 dk),
  üstünde geri sayım görünür.
- **Kaz & ördek çiftliği:** halkadaki panelden ördek ve kaz satın alınır; yumurtalar yuvalarda birikir,
  elle toplanır. Çiftlik işçisi tutulursa yumurtaları ambara taşır.
- **Balık çiftliği:** panelden somon stoğu büyütülür; somonlar kasada birikir, elle toplanır ya da
  işçi ambara taşır. İskeleden oltayla da balık tutulur (şamandıra batınca tekrar bas).
- **İnekler:** balonu çıkan ineğin yanında kova butonuyla elle sağılır (mini oyun; her sağımda 1 süt).
  Süt makinesi ağıl panelinden satın alınır ve yükseltilir; alınınca ikinci buton çıkar, makine
  ineğin altına takılır ve süt standa gider. Sağımcı yalnızca makine varken tutulabilir.
- **Arı kovanları:** kovan dolunca üstünde kavanoz belirir; yanında butona basıp balı kendin alırsın.
  Arıcı tutulursa kovanları o boşaltır ve balı masaya koyar.
- **Ambar:** 9 seviye, kapasite 60'tan 5000'e çıkar; her yükseltmede ahır ve ambar binası da değişir (taş temel, yüksek duvar, kiremit çatı, fener,
  bayraklar, altın süsler).
- **Buğday ve fırın:** buğday çiftliği ayrı satın alınır; panelden satın alınca ada güneye büyür ve
  tarlaya 2 sıra eklenir, traktör ve silo yükseltilir. Buğday yalnızca traktörle biçilir ve satılmaz;
  fırında ekmek olur (3 buğday → 1 ekmek). Fırın yükseltilince daha hızlı pişirir.
- **Her şey ambara:** raf / yuva / stant dolunca oradaki çalışan ürünleri ambara taşır: fabrika işçisi
  (şişeler; fabrika doluysa hasat da), sağımcı (süt), arıcı (bal), kümes ve fırın için tutulan çiftlik
  işçisi (yumurta, ekmek), kaz-ördek ve balık çiftliği işçileri.
- **İşçiler ve ambar:** tarla işçileri eker, sular, biçer ve hasadı ahırın yanındaki ambara bırakır.
  Ambar ve her işçi ayrı ayrı yükseltilir.
- **Garaj:** scooter, bisiklet, ATV ve araba zümrütle bir kez alınır, sonra istediğin zaman sürülür.
- **Kostümler:** 16 kostüm, zümrütle rastgele açılır. İşçilerin kendi ayrı 8 iş kıyafeti vardır.
- **Olaylar:** ara sıra yağmur yağar (ekili her yeri sular, büyüme 2 kat), şans nalı ve zümrüt çıkar.

## Gelir (reklam ve satın alma)

- **Şans çarkı:** günde 1 bedava çevirme, reklam izleyerek 5 çevirme daha. Ödüller altın ve zümrüt.
- **Günlük ödül:** 7 günlük takvim; oyun açılınca kendiliğinden gelir, reklamla 2 katı alınır. Altın ödülleri
  çiftlik büyüdükçe artar (çarktaki gibi).
- **2x kazanç:** reklam izleyince 3 dakika boyunca satışlar 2 kat altın.
- **Paketler:** başlangıç paketi, reklamları kaldır, zümrüt ve altın paketleri; günde 5 kez reklamla bedava zümrüt.
- **Kumbara:** her satışın %25'i kadar altın ayrıca kumbarada birikir (en çok 25.000). 200 zümrütle açılır;
  en az 2.500 altın birikmiş olmalı. Zümrüt yetmezse paketler açılır.
- **Oyun kapalıyken kazanç:** tutulan çalışanlar (tarla ve fabrika işçileri, sağımcı, arıcı, kümes / kaz-ördek / balık
  işçileri) oyun kapalıyken ya da arka plandayken de kazandırır. Oyuna dönünce "Hoş Geldin!" penceresi ne kadar
  süre yok olduğunu ve kazanılan altını gösterir; reklamla 2 katı alınır. Kazanç, çalışanların oyun açıkken
  ürettiğinin %10'udur, en fazla 2 saat birikir, 2 dakikadan kısa aralar sayılmaz (`Balance.cs`: `OfflineShare`,
  `OfflineMaxSeconds`, `OfflineMinSeconds`). Simülasyon yoktur: tutar çalışan hızlarından hesaplanır, ambara ürün eklenmez.
- **Ara reklam (kendiliğinden):** 150 saniye reklamsız oynanınca "Reklam geliyor..." uyarısından 3 saniye sonra
  girer; ayrıca yeni arazi açılınca (son reklamdan en az 90 sn sonra). Yalnızca oynanan süre sayılır, ödüllü
  reklam izlemek sayacı sıfırlar, ilk 4 satın almaya kadar hiç girmez, "reklamları kaldır" alınınca kapanır.
  Süreler `Balance.AdAutoGap`, `AdMinGap`, `AdFirstAfter`.

**Henüz bağlı olmayanlar.** Reklam ağı ve mağaza faturalandırması bağlı değil:

- Reklamlar `Ads` sınıfından (`Ads.cs`) geçer ve şimdilik oyun içi "test reklamı" ekranını gösterir.
  Gerçek SDK için `>>> REAL SDK HOOK` yazan iki yeri doldurmak yeterli.
- Satın almalar `Store.Buy` içinden geçer. `Game.TestTools` açıkken paket **bedava verilir** (test için);
  kapalıyken butonlar "Mağaza yakında" der. Gerçek satış için Unity IAP bağlanmalı ve ürünler
  App Store Connect / Play Console'da açılmalı (`Balance.Packs` içindeki `id`'lerle). Fiyatlar yer tutucu.

**Fiyatların birbirine oranı** (`Balance.cs` içindeki notta da yazıyor): 1 zümrüt en küçük pakette ₺0,30, en büyükte
₺0,18. Dolu kumbara 200 zümrütü 25.000 altına çevirir; altın paketleri lira başına bunun biraz altında kalır.
Zümrütle alınanlar: kostüm 30, iş kıyafeti 20, araçlar 25 / 50 / 90 / 150, kumbara 200.

Denge ayarlarının hepsi `Assets/Scripts/Data/Balance.cs` içindedir; arazi ve tarla fiyatları `World.Map.cs`.

## Kayıt (güncellemede ilerleme silinmez)

İlerleme `PlayerPrefs` içinde tek bir anahtarda (`farmland_save`) JSON olarak durur. Kurallar (`Save.cs`):

- **Anahtar bir daha değişmez.** Eskiden her büyük değişiklikte anahtar değiştirildiği için ilerleme sıfırlanıyordu.
- Yeni eklenen alanlar eski kayıtta yoksa varsayılan değerini alır; bir şey yapmak gerekmez.
- Kayıtlı bir değerin **anlamı** değişirse `Save.Version` bir artırılır ve `Save.Migrate()` içine dönüşüm yazılır
  (örnek: sürüm 1 → 2, kumbaradaki zümrüt altına çevrildi).
- Oyundan bir şey kaldırılırsa (ada, kostüm, seviye) `Save.Repair()` ve `World.PruneSave()` artık olmayanı
  atar ya da sınırlar; kayıt bozulmaz. Mümkünse haritadaki `id`'leri yeniden adlandırma: adı değişen ada
  "satın alınmamış" sayılır.
- Dönüştürmeden önceki kayıt `farmland_save_bak`, okunamayan kayıt `farmland_save_bad` anahtarında saklanır.
- Önceki test sürümünün kaydı (`farmland_save_v9`) ilk açılışta kendiliğinden içeri alınır.

Kayıt cihazda durur: uygulama **silinirse** ya da başka cihaza geçilirse ilerleme gider (bulut kaydı yok).
Android'de farklı imzalı bir APK kurmak için eskisini silmek gerektiğinden, test APK'sından mağaza sürümüne
geçişte de ilerleme bir kez sıfırlanır.

## Build

Menüden **Farmland >**

| Menü | Çıktı |
| --- | --- |
| Build Android APK (test) | `Builds/Android/Farmland.apk` |
| Build Android AAB (Play Store) | `Builds/Android/Farmland.aab` |
| Build iOS Xcode Project (App Store) | `Builds/iOS/` (Xcode ile açılır) |
| Build macOS (desktop test) | `Builds/Mac/Farmland.app` |
| Build WebGL (browser test) | `Builds/WebGL/` (sıkıştırmasız; herhangi bir statik sunucuyla açılır) |

Komut satırından:

```sh
/Applications/Unity/Hub/Editor/6000.6.4f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -projectPath . -buildTarget Android \
  -executeMethod BuildTools.BuildAndroidAab -logFile Logs/android.log
```

Mağazaya göndermeden önce:

- **Paket adı / sürüm:** `BuildTools.cs` içindeki `BundleId` (`com.nexusys.farmland`) ve
  Player Settings > Version / Bundle Version Code.
- **Android:** Player Settings > Publishing Settings'te bir keystore oluşturup seç
  (imzasız AAB Play Console'a yüklenmez).
- **iOS:** `Builds/iOS/Unity-iPhone.xcodeproj` > Signing & Capabilities'te Team seç, Archive al.
- **İkon:** `Assets/Icon/AppIcon.png` (koddan üretildi, istersen değiştir).

## Kod haritası

```
Assets/Scripts/
  Data/   Balance (bütün fiyat, süre, kapasite, seviye ve paket tabloları), Item (ürün listesi)
  Core/   Game (kurulum, ekonomi), CameraRig, GameEvents (olay panosu), Save, Offline, Ads, Store, Daily,
          Loc (TR/EN), InputCtl (joystick), Sfx, Tw (tween), AutoShot (test botu)
  Gfx/    MeshB (mesh üretici), Models/ (modeller, konuya göre 7 dosya), Mats, Island (arazi, yol bulma), Fx
  World/  World (+ World.Map: harita tanımı, World.Content, World.Build), Field, Pad, Market, FruitTree, Barn,
          Worker, Player, Inventory, Character, Factory, Animals/ (kümes, inek, balık, arı, taşıyıcılar),
          Wheat/ (tarla, traktör, silo, fırın)
  UI/     UIKit, Icons, Hud/ (Hud + her pencere grubu ayrı dosyada: Barn, Shop, Animals, Farms, Wheat,
          Garage, Settings, Rewards, Store, Offline, TestAd)
Assets/Resources/Shaders/   Toon, ToonOutline, Ground, Water, Sky, Flat (hepsi ToonCore.hlsl üzerinden)
Assets/Editor/BuildTools.cs kurulum + build menüsü
```

**Üç kural:**

- **Sayılar tek yerde:** dengeyle ilgili her sayı `Data/Balance.cs` içindedir. Sınıflar yalnızca oyuncunun kayıtlı
  seviyesini ekler (ör. `Barn.StoreUpgradeCost` = `Balance.StorageUpgradeCost(kayıtlı seviye)`). Yeni ürün eklemek:
  `Item` listesinin sonuna ekle, `Balance.Price`'a fiyatını yaz; tablo uzunlukları açılışta kontrol edilir.
  Haritanın kendisi (hangi arazi nerede, kaça) `World.Map.cs` içindedir.
- **Sistemler olaylarla konuşur:** bir şey olunca `GameEvents` üzerinden duyurulur (satış, hasat, üretim, balık,
  ağaç, yeni arazi, seviye, altın/zümrüt değişimi, reklam, paket). Dinleyen abone olur: HUD (bildirim, pencere
  açma), reklamlar (yeni arazi), kumbara (satış), ürün seviyesi (hasat). Dünya kodu HUD'u doğrudan çağırmaz.
  Yeni bir sistem (görev, başarım, XP, analitik) eklerken mevcut koda dokunmadan bu olaylara abone olunur.
- **Bir sınıf, bir dosya;** büyük sınıflar (`Hud`, `Models`, `World`) konuya göre `partial` dosyalara bölünmüştür.

## Otomatik ekran görüntüsü botu

`FARM_AUTOSHOT=<klasör>` ortam değişkeniyle editör batch modunda çalıştırılınca oyunu
kendi kendine oynar ve ekran görüntülerini o klasöre yazar (kayıt dosyasına dokunmaz):

```sh
FARM_AUTOSHOT=/tmp/shots Unity -batchmode -projectPath . -executeMethod BuildTools.PlayForShots
```

## Lisans notu

Yazı tipi: Baloo 2 (SIL Open Font License) — `Assets/Resources/Fonts/Baloo2-OFL.txt`.
