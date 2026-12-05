# Farmora Islands (çalışma adı: Farmland)

Oyunun mağazadaki ve ikonun altındaki adı **Farmora Islands** (`PlayerSettings.productName`, açılış ekranındaki yazı da
oradan gelir: ilk kelime büyük, ikincisi altında). Proje klasörü, kod, menü ve paket kimliği (Android `com.nexusys.farmland`; iOS `com.nexvory.farmora`, App Store
hesabı ortak bir geliştiricinin takımında, Team ID `~/Keys/FarmoraIslands/ios_team.txt` içinde)
çalışma adıyla kalır. **Açılış (`Hud.Studio.cs`, `PlayStudio`), iki parça:** önce **NexVory Games** açılışı, Sushi Panda'dakinin
aynısı (`StudioSplash`; resim ve ses dosyası yok, hepsi koddan çizilir): krem zemin, yukarı süzülen pastel noktalar; mercan renkli "N" rozeti
düşer, jöle gibi esneyerek oturur (yere değme sesi), çevresine küçük yıldızlar saçılır, üstünden bir kez ışık geçer, köşesinde yıldız parlar;
"NexVory" harf harf zıplayarak gelir (her harfte bir marimba notası, `Sfx.StudioNote`), altında "GAMES" küçük bir zil akoruyla açılır.
Eski siyah–altın açılışın resimleri ve ses kaydı kaldırıldı (`Store/OpeningSource/` içindeki kaynakları duruyor).
Yaklaşık 3 saniye sonra **yükleme sayfasına** geçer (tasarımcının resmi, `Assets/Resources/Studio/loading.png`: çiftlik resmi;
çubuğun içi boşaltıldı, dolguyu ve yüzdeyi oyun çizer, 3 saniyede üç hamlede dolar). Çubuk dolunca kısa bir an bekler (ya da dokununca)
ve eski açılış gelir: denizin üstünde harf harf **FARMORA ISLANDS** ve kameranın adaya inişi. Yükleme resmi ekranın yüksekliğini doldurur: resimden uzun
telefonlarda üstte ve altta bant kalmaz, yanlardan kırpılır (her yandan en çok %12; çubuk ve başlık hep bütün kalır, `FitPicture`);
tablet gibi geniş ekranlarda resim bütün görünür ve yanları resmin kenar renkleriyle devam eder (`loading_bg`).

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
  Ürünler: mısır, patates, çilek, lavanta, üzüm, karpuz, ananas (pamuk ve acı biber kaldırıldı). Ana adada sırayla: mısır tarlası
  (başlangıç), patates tarlası (doğu), çilek tarlası (güney, büyük). Güneydoğu köşesinde tarla yoktur; çiçek bahçesidir.
  Sulanan ürün 2 saniyede olgunlaşır. Biçtikçe ürün seviye atlar (+%15 fiyat).
- **Meyve ağaçları:** ağaç, arazisi alınınca hemen görünür ama kilitlidir: karartılmış durur, üstünde bir asma
  kilit süzülür. Yanındaki halkadan satın alınınca kilit patlar, ağacın renkleri geri gelir ve meyveleri tek tek
  belirir; ondan sonra silkelenebilir. Fiyatlar: şeftali 500 (ana adanın kuzeydoğusu; batıdaki eski şeftali parçası kaldırıldı), erik 700, armut 900, nar 1.600,
  limon 1.500, ejder meyvesi 2.000. Satın alınmamış ağaç sipariş, gemi ve görevlerde sayılmaz. Eski kayıtlarda arazisi
  alınmış olan ağaçlar açık gelir. Haritada: `T(...)` (`World.Map.cs`).
- **Adalar (her birinin zemini ve meyve ağacı farklı):** ana ada (çayır: şeftali; portakal ağacı kaldırıldı),
  ahır adası (sonbahar; elma ağacı kaldırıldı, yerinde çiçek tarhı var), lavanta adası (mor: erik, çiçek bahçesi; kovanlar artık yalnızca arı bahçesinde),
  kaz & ördek çiftliği (yosun yeşili: armut), balık çiftliği (kar; ağacı kaldırıldı; satın alma paneli iskeledeki halkada açılır, olta butonu panelin altında kalır), hayvan adası (kumsal; tarla yok:
  kümes, inek ağılı, mandıra ve yonca yeşili koyun ağılı), buğday adası (kil; tek ada: güneyde tarla, traktör ve silo,
  kuzeydeki avluda yan yana değirmen ve fırın; kiraz ağacı kaldırıldı), üzüm adası (savan: nar), karpuz adası (nane, büyük ada
  ve büyük tarla: limon), ananas adası (orman yeşili: ejder meyvesi; eski biber adası).
- **Kulübe ve evcil yardımcılar (ana ada, batıya eklenen şeritte):** kulübenin halkasında zümrütle evcil hayvan
  alınır ve hangisinin yanında gezeceği seçilir: **köpek** (80 zümrüt; yakındaki yuva, tezgâh ve raflardan ürün toplayıp
  çantaya getirir, bir seferde 5) ve **kedi** (150 zümrüt; daha hızlı, 3 taşır, yerdeki zümrüt ve nalları da toplar).
  Evcil hayvan çiftçiyi her yere takip eder ve yanındayken kalıcı bir etkisi de vardır: köpek +%10 yürüme hızı, kedi
  +%5 satış fiyatı (`PetWalkBonus`, `PetPriceBonus`). Kod: `World/Pet.cs`; sayılar: `Balance.PetCost`, `PetSpeed`, `PetCarry`.
- **Sezon bileti / FarmPass (soldaki yıldız butonu):** bir sezon 28 gün sürer; kazanılan her XP aynı zamanda sezon puanıdır, her
  400 puan bir kademe açar (50 kademe; build 48'e kadar 20 × 250). Her kademenin ücretsiz ödülü ve FarmPass sahipleri için ikinci bir ödülü vardır
  (altın, zümrüt, güçlendirme, sandık). **FarmPass aylık abonelik, ₺249,99 / ay** (Play ürünü `farmpass`, temel plan `monthly`,
  `Store/IAP/create_play_sub.py`; ABD $4,99): oyuncu iptal edene kadar her ay yenilenir, abonelik sürdükçe her sezonun FarmPass
  ödülleri açıktır. Oyun her açılışta mağazaya aboneliğin sürüp sürmediğini sorar (`IapStore.CheckSubs`); cevap "sürüyor" ise
  7 gün daha sayılır (çevrimdışı oyun için), "bitti" ise hemen kapanır (`Save.passSubUntil`). Pencerede abonelik şartları yazar;
  abone olana Android'de "Aboneliği yönet" butonu Play abonelik sayfasını açar. Eski tek seferlik `season` ürünü artık satılmaz
  (onu bu sezon alanın bileti sezon sonuna kadar geçerli). Sezon bitince puanlar sıfırlanır. Ayrıca her hafta bir **haftanın ürünü** %50 pahalıya satılır. Kod: `Core/Season.cs`, `Hud.Season.cs`.
- **Yeniden doğuş (Ayarlar'da):** 30. seviyeden itibaren çiftlik baştan başlatılabilir: altınlar, araziler, çalışanlar
  ve yükseltmeler sıfırlanır; zümrütler, evcil hayvanlar, kostümler, araçlar, koleksiyon ve satın alınanlar kalır.
  Karşılığında her şey kalıcı olarak %10 pahalıya satılır (en çok 10 kez, +%100) ve 50 zümrüt verilir.
  Kod: `Core/Prestige.cs`.
- **Yeni oyuncu teklifi:** ilk açılıştan sonraki 24 saat boyunca (build 42; önceden 48) başlangıç paketi yarı fiyatına (₺24,99) sunulur;
  2. seviyede pencere bir kez kendiliğinden açılır, sonra sayaçlı pembe buton kumbaranın yanında durur.
- **Gece-gündüz:** yalnızca ışık değişir (8 dakikalık döngü: uzun gündüz, sıcak akşamüstü, mavi gece, şafak); oyunda
  hiçbir şey saate bağlı değildir. Kod: `Core/DayNight.cs`, `Balance.DayLength`.
- **Diller:** Türkçe, İngilizce, Almanca, İspanyolca, Portekizce (Ayarlar → Dil bir menü açar, listeden seçilir; ilk açılışta cihazın
  diline uyar). Türkçe ve İngilizce `Loc.cs` içinde, diğerleri `Loc.De.cs`, `Loc.Es.cs`, `Loc.Pt.cs` dosyalarındadır;
  eksik metin İngilizce gösterilir. Oyunun yazı tipinde Kiril harfleri olmadığı için Rusça eklenmedi.
- **Liman (ana ada, güneydoğu köşesi; **100.000 altın**, güney arazisinden sonra ve 10. seviyeden itibaren):** kıyıdan
  denize uzanan iskele ve yük gemisi. İskele, güney arazisi alınınca hemen görünür ama kilitlidir: karartılmış durur,
  üstünde asma kilit ve "Seviye 10" yazar, üstünde yürünmez; liman satın alınınca kilit patlar ve gerçek iskele gelir. **3 saatte bir** yeni gemi gelir ve **5 sandık** ister (çiftliğin o an
  üretebildiği ürünlerden). Gemi batıdan kıyı boyunca gelip iskeleye yanaşır; gönderilince (ya da süresi dolunca)
  iskeleden ayrılır, dönüp güneydoğuya açılır (yüklenen sandıklar güvertesinde görünür). İskelenin ucundaki halkada
  sandık listesi açılır; bir sandık çantadaki + ambardaki ürünle tek seferde yüklenir. **Yüklerken para verilmez:**
  beş sandık da yüklenince "Gemiyi Gönder" butonu açılır ve **ödül gemi gönderilince** gelir: sandıkların değeri
  (pazar değerinin 1,6 katı) + %25 bonus altın, 2 zümrüt ve bir tahta sandık; sipariş olarak da sayılır. Süresi içinde
  gönderilmeyen gemi kendiliğinden gider: hepsi yüklüyse tam ödül, yarım yüklüyse yüklenen sandıkların değeri (bonussuz)
  ödenir ve yerine yenisi gelir. Giden geminin yerine reklamla hemen yenisi çağrılabilir. Süre gerçek saatle işler.
  Kod: `Core/Shipping.cs`, `World/Harbor.cs`; sayılar: `Balance.HarborCost`, `ShipCrates`, `ShipHours`, `ShipPay`,
  `ShipBonus`, `ShipGems`, `ShipSailSeconds`.
- **Maden adası (kaya zemin; ana adanın batısında, köprüyle; güney arazisinden sonra; 5.000 altın):** oyun sonu hedefi. Üstünde ayrı
  ayrı açılan iki maden vardır ve ikisi de **çok pahalıdır**: **zümrüt madeni** (açılış 100.000, yükseltmeler 200.000
  ve 350.000) ve **altın madeni** (75.000; 150.000 ve 250.000). Madenler gerçek saatle, oyun kapalıyken de kendi
  kendine üretir ve deposu dolunca durur. **3 seviye:** zümrüt madeni saatte 10 / 20 / 30 zümrüt üretir, deposu 30 / 60 / 90;
  altın madeni saatte 1.500 / 3.000 / 4.500 altın üretir, deposu 3.000 / 6.000 / 9.000 (iki saatlik üretim).
  Diğer ürünler gibi taşınmaz: bir şey biriktiğinde madenin üstünde zümrüt / altın simgesi belirir; **simgeye (ya da
  madene) dokununca** birikenler uçarak çiftçiye gelir ve sayaca eklenir. Önündeki halka paneli açar (üretim, depo,
  dolmasına kalan süre, "Topla" ve "Yükselt"). Her seviyede maden değişir: kayada daha çok kristal / külçe, 2. seviyede
  fenerler, 3. seviyede altın kiriş ve bayraklar. Kod: `World/Mine.cs`; sayılar: `Balance.MineCost`, `MineHourly`,
  `MineHold`.
- **Hayvan adası (kumsal; tek, düzgün bir dikdörtgen):** üç köprünün (batıda ana ada, doğuda üzüm adası, kuzeyde
  buğday adası) yolları ortadaki **çeşmeli meydanda** birleşir; meydanın köşelerinde fenerler ve çiçeklikler vardır.
  İlk parça (1.200) meydanı ve kuzeydoğu köşesindeki **büyük pazarı** getirir; kuzeybatı köşesindeki **çitli kümes**
  ayrıca satın alınır (600; eski kayıtlarda adayla birlikte açık gelir). Pazar:
  (kırmızı beyaz tenteli uzun tezgâh, kavanoz rafları, bayraklı direkler) getirir. Güneyde yan yana iki büyük ağıl
  ayrı satın alınır: **inek ağılı** (2.200) ve **koyun ağılı** (1.700); ikisi de kemerli giriş kapılı, kalın direkli
  ahşap çitle çevrilidir, süt / yün tezgâhı ve halkası çitin önündedir. **Mandıra** (3.200) ilk parçanın güneybatısına
  kurulur. Koyunlar: her koyun 24 saniyede bir **yün** verir (tanesi 40 altın, en çok 4 koyun: 600 / 1.020 / 1.730);
  **çoban** (1.400) dolan tezgâhı ambara taşır. Sayılar: `Balance.PenMax`, `PenSecondsEach`, `ShepherdCost`.
- **Meyve suyu fabrikaları:** üzüm, karpuz ve ananas adalarında tarlanın yanında ayrı satın alınan bir
  fabrika vardır (üzüm suyu, karpuz suyu, ananas suyu; 2 ürün → 1 şişe). Fabrikanın önündeki halkada
  ürün teslim edilir, fabrika yükseltilir ve adanın işçisi tutulup yükseltilir (ahırdan değil).
  Bu işçi tarlayı işler ve hasadı fabrikaya taşır; şişeler rafta birikir.
- **Giriş ve ipuçları:** oyun açılışında başlık ve kamera inişi vardır (dokununca atlanır). İlk 8 satın
  almaya kadar ekranın altında ne yapılacağını söyleyen ipucu bandı çıkar; tarlada her adım bitince
  ("Ekildi!", "Sulandı!", "Hasat zamanı!") yazı çıkar. Yeni açılan uzak araziye kamera kısa süre döner.
- **Süsler:** haritada süs ağacı yoktur. Yerlerinde küçük süsler vardır (lale, papatya, mantar, çakıl, kumsalda
  deniz kabuğu, karda buz kristali) ve hiçbiri yolu kesmez: karakter içlerinden geçer. Çarpılan şeyler yalnızca işlevi
  olanlardır (meyve ağaçları, binalar, çitli ağıl, arı ağacının gövdesi, iglo).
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
- **Arı bahçesi (lavanta adasının batısında):** ada lavanta adasından satın alınır (1.500): çitle çevrili, sarı
  çiçekli bir bahçe ve ortasında büyük bir ağaç. Ağacın önündeki halkaya girince "Arı Ağacı" penceresi açılır; ağaç
  oradan **yükseltilir** ve her yükseltme ağaca bir kovan daha asar (en çok 3; 1.200 / 2.000 / 3.200). Ambar gibi,
  ağaç da her yükseltmede değişir: yeni bir dal çıkar, gövde kalınlaşır, taç büyür; ikinci kovanla çiçek açar,
  üçüncüyle altın çiçeklere bürünür. Her kovan 5 dakikada bir **petek bal** yapar ve en çok 3 petek tutar; petekler
  ağacın yanındaki rafta, kovan başına bir sütunda birikir. Rafın yanında durunca çantaya gelir (tanesi 300 altın).
  Sayaç gerçek saatle işler ve kaydedilir, yani oyun kapalıyken de birikir. Sayılar: `Balance.HoneycombSeconds`,
  `HoneycombRack`, `BeeHiveCost`.
  **Arıcı (build 48):** aynı pencerede 12.000 altına işe alınır (`Balance.BeeWorkerCost`, `Save.D.beeWorker`). Bal sarısı
  gömlekli, hasır şapkalı bir çiftlik işçisi (`BeeTree.KeeperLook`, `Carrier.tree`): bir kovan dolunca ya da rafta 3 petek
  birikince raftan petekleri alır (`BeeTree.TakeComb`) ve ambara taşır, boşken bahçede dolaşır. Yeniden doğuşta gider.
  Test: `FARM_QUICK=17` (yarım dakikada raftaki 6 petek ambara).
- **Fırıncı (build 48, `World/Wheat/Baker.cs`):** fırın penceresinde 50.000 altına işe alınır (`Balance.BakerCost`, `Save.D.baker`).
  Aşçı şapkalı. Fırında en az 3 un yeri açılınca (ya da un bitince) değirmenin rafından, raf boşsa ambardan unu alır, fırına
  taşıyıp koyar; fırın da kendiliğinden hamur yapıp ekmeği pişirir (ekmeği ambara taşıyan eski "Çiftlik İşçisi" ayrıdır).
  Test: `FARM_QUICK=35` (değirmenden 12, ambardan 6 un; raf 12 ekmekle doldu).
- **Ambar:** 9 seviye, kapasite 60'tan 5000'e çıkar; her yükseltmede ahır ve ambar binası da değişir (taş temel, yüksek duvar, kiremit çatı, fener,
  bayraklar, altın süsler).
- **Buğday zinciri (buğday → un → hamur → ekmek):** buğday çiftliği ayrı satın alınır; panelden satın alınca ada
  güneye büyür ve tarlaya 2 sıra eklenir, traktör ve silo yükseltilir. Buğday yalnızca traktörle biçilir; build 41'den beri markette
  de satılır (tanesi 20 altın, 3 buğdaydan yapılan un 60 eder). Silodan alınan buğday **değirmene** götürülür (3 buğday → 1 un); un **fırına** götürülür, fırın unu önce
  hamura yoğurur, sonra ekmek pişirir. Fırın **yalnızca ekmek** yapar (yumurta ve sütle pasta kaldırıldı; fırında
  bekleyen yumurta ve sütün parası eski kayıtlara geri ödenir). Ada parça parça satılır: ada (2.000) → buğday
  çiftliği (1.700) → avlunun batı yarısı ve **değirmen** (2.800) → avlunun doğu yarısı ve **fırın** (4.500).
  Değirmenle fırın aynı avluda yan yanadır; aralarında köprü yoktur.
- **Mandıra (süt → peynir):** inek ağılının doğusunda kendi küçük arazisiyle satın alınır; 2 süt → 1 peynir.
  Değirmen ve mandıra elle beslenir (ürünle halkaya girilir), fabrikalar gibi yükseltilir.
- **İşçi özellikleri:** her tarla işçisinin sabit bir özelliği vardır ve ahırda o adla görünür: Hızlı Eller
  (+%10 hasat hızı: mısır), Güçlü (+%15 taşıma: çilek, patates), Gece Kuşu (+%10 çevrimdışı üretim: lavanta),
  Usta (+%10 fabrika hızı: karpuz, üzüm, ananas). Tablo: `Balance.WorkerTrait`.
- **Her şey ambara:** raf / yuva / stant dolunca ya da içinde en az 3 ürün birikince oradaki çalışan ürünleri ambara
  taşır; taşıyacak bir şey yokken yerinde durmaz, çevrede dolaşır: fabrika işçisi
  (şişeler; fabrika doluysa hasat da), sağımcı (süt), çoban (yün), kümes ve fırın için tutulan çiftlik
  işçisi (yumurta, ekmek), kaz-ördek ve balık çiftliği işçileri.
- **İşçiler ve ambar:** tarla işçileri eker, sular, biçer ve hasadı ahırın yanındaki ambara bırakır.
  Ambar ve her işçi ayrı ayrı yükseltilir. Ahır panelindeki **"Ambardakiler → Sat"** satırı ambardaki her şeyi pazar
  fiyatından anında satar (markete taşımak gerekmez); buna karşılık işçiler biraz yavaşlatıldı (yürüme 2,40 → 2,15,
  hücre başına süre 0,30 → 0,34 sn).
- **Garaj:** scooter, bisiklet, ATV ve araba zümrütle bir kez alınır, sonra istediğin zaman sürülür.
- **Kostümler:** 16 kostüm, zümrütle rastgele açılır. İşçilerin kendi ayrı 8 iş kıyafeti vardır.
- **Oyuncu seviyesi:** sol üstteki yıldız seviyeyi, yanındaki çubuk XP'yi gösterir. XP kaynakları: kendi biçtiğin
  ürün (1), satılan her ürün (1), üretilen her yumurta / süt / bal / şişe / ekmek (2), balık (5, altın balık 15),
  ağaç meyvesi (2), yeni tarla / fabrika (40), yeni arazi (60), her yükseltme / işe alım / hayvan (15).
  Seviye başına gereken XP: `100 × 1,22^(seviye-1)`. Her seviye 2 zümrüt (5'in katlarında 10) ve `10 × seviye` altın
  verir, "SEVİYE ATLADIN!" bandı çıkar. En yüksek seviye 50.
- **Yükseltme ağacı:** sağdaki sepet butonu (ya da seviye yıldızı) açar. Üç dal, dokuz düğüm; maliyet
  `taban × büyüme^seviye`:
  ÇİFTÇİ: Çanta, Yürüme Hızı, Olta (iskele gerekir).
  ÇALIŞANLAR: Hasat Hızı (seviye 3, işçiler +%8 hızlı), İşçi Kapasitesi (seviye 5, +2 taşıma), Üretim Hızı
  (seviye 7, hayvanlar / kovanlar / fabrikalar / fırın +%10).
  İŞLETME: Satış Fiyatı, Ambar (ahır gerekir; ahır panelindeki ile aynı yükseltme), Çevrimdışı Süre (seviye 4,
  iki kademe: 1 saat → 2 saat → 3 saat; oyun kapalıyken kazanç **en fazla 3 saat** birikir).
  Her satın almada "YÜKSELTİLDİ!" / "İŞE ALINDI!" / "SATIN ALINDI!" bandı çıkar. Tablo: `Balance.Upgrades`.
- **Hedefler (soldaki ✓ butonu):** üç sekme; alınacak bir şey olunca butonda kırmızı nokta çıkar.
  - **Siparişler:** üç müşteri, çiftliğin o an üretebildiği üç farklı üründen ister (ör. "× 30 çilek"). Çantadan ve
    ambardan birlikte, her yerden teslim edilir (buğday silodan da). Marketin 1,5 katını öder; BÜYÜK sipariş daha çok
    ister ve 1,8 kat öder; ÖZEL sipariş 1,2 kat altın ve zümrüt verir. Teslim edilen ya da reddedilen (✕) siparişin
    yerine 90 saniye sonra yenisi gelir; reklamla hemen gelir. Buğday da sipariş edilebilir (marketin 1,5 katı, tanesi 30 altından başlar).
  - **Günlük görevler:** her gün üç görev (hasat, satış, kazanç, üretim, balık, meyve, sipariş, satın alma);
    hedefler çiftliğin büyüklüğüne göre ölçeklenir (build 48'de yaklaşık üçte bir zorlaştı: 3 tarla, 10. seviyede 360 hasat,
    280 satış, 5 sipariş). Her biri altın + 2 zümrüt + 50 XP, üçü bitince 10 zümrüt.
    Gece yarısı yenilenir. Yeni kurulan çiftlikte görevler gün içinde tamamlanarak üçe çıkar.
  - **Başarımlar:** on uzun vadeli hedef, her biri dört basamak (2 / 5 / 10 / 20 zümrüt): Hasatçı, Tüccar, Zengin,
    Kaşif, Üretici, Bahçıvan, Balıkçı, Kurye, Yatırımcı, Usta.
  Sayaçlar `Stats`, kurallar `Balance.cs` içindeki "customer orders", "daily quests", "achievements" bölümlerinde.
- **Dünya haritası (soldaki harita butonu):** bütün alanlar ölçekli çizilir: açık olanlar kendi renginde, sıradaki
  alınabilecekler fiyat etiketiyle, kilitliler koyu ve "?" ile. Üstte seviye ve "açılan alan" sayısı, altta seçilen
  alanın kartı (adı, fiyatı, kilitliyse önce neyin açılması gerektiği). Bir şey seçilmemişse en ucuz sıradaki hedef
  görünür. "Git" haritayı kapatır ve kılavuz oku o alana götürür. Sağ üstteki buton eski kuşbakışı görünümü açar.
- **Öğretici (üstteki koyu şerit):** altı ders, sırayla: Hasat (20 ürün biç) → Satış (20 ürün sat) → Yükseltme
  (ağaçtan bir yükseltme al) → İşçi (bir işçi tut) → Fabrika (bir fabrika / atölye aç) → Yeni Alan (haritadan bir alan
  daha aç). Şeritte dersin numarası, yapılacak iş ve ilerleme görünür; ders bitince "ÖĞRENDİN!" bandı ve küçük bir
  altın ödülü gelir, hepsi bitince 15 zümrüt. Kılavuz oku ve alt ipucu dersle birlikte çalışır (ör. yükseltme
  dersinde para yetince "sağdaki sepete bas" der ve sepet butonu titrer). Eski kayıtlarda geçilmiş dersler atlanır.
- **Güçlendirmeler (soldaki x2 butonu):** üç geçici 2 kat: Altın (30 dk), Üretim (15 dk: hayvanlar, kovanlar, fabrikalar,
  fırın), İşçi Hızı (20 dk). Önce sahip olunur (sandık, takvim), "Kullan" ile başlar; aynısından bir tane daha
  kullanmak süreyi uzatır. Süre yalnızca oyun açıkken işler; kapalıyken kazanç hesabına katılmaz. Reklamla 3 dakikalık
  2x altın hâlâ var.
- **Sandıklar (hediye butonu → Sandıklar):** Tahta, Gümüş, Altın. İçinden altın, zümrüt ve güçlendirme çıkar; her
  sandığın ne verebileceği açmadan önce yazılıdır ve çıkanlar o aralığın dışına çıkmaz. Sandıklar **satılmaz**, yalnızca
  kazanılır: günün üç görevi bitince tahta, her 5. seviyede gümüş, takvimin 4. günü gümüş, 7. günü altın, öğretici
  bitince gümüş, başarımların son iki basamağında gümüş ve altın, 4 saatte bir reklamla tahta.
- **Günlük giriş takvimi (hediye butonu):** 7 gün: altın, 2x altın, 10 zümrüt, gümüş sandık, 15 zümrüt, 2x üretim,
  altın sandık. Reklamla iki katı alınır. Gün kaçırmak takvimi **sıfırlamaz**, kaldığı yerden sürer.
- **Koleksiyon (Hedefler → Koleksiyon):** 29 ürün, 13 çalışan, 4 araç, 16 kostüm. Bulunanlar renkli, bulunmayanlar
  gölge olarak görünür; üstte toplam yüzde. Yeni bir ürün ilk kez üretilince "YENİ KEŞİF!" çıkar (+5 XP).
- **Olaylar:** ara sıra yağmur yağar (ekili her yeri sular, büyüme 2 kat), şans nalı ve zümrüt çıkar.

## Ekonomi (2026-10-11 ayarı)

Oyunu baştan oynayan botla ölçülür (`FARM_ECON=<dakika>`; bot oyun saatini makinenin kaldırdığı kadar hızlı işletir, 50 saatlik oyun
yaklaşık 20 dakikada oynanır; bot hiç durmaz ve verimli oynar, gerçek oyuncu daha uzun sürer).

- **İlk hâl (2026-10-09'a kadar):** bütün adalar 1 saatte açılıyor, fenerin parası 2 saatte birikiyordu.
- **Kural:** bir ürünün satış fiyatı geldiği adanın pahalılığıyla artar (`Balance.Price`): ev adası 1x, lavanta 1,5x, yumurta / kümes hayvanı / bal
  2x, yün ve fırın 2,5x, süt ürünleri 3x, balık 3,5x, üzüm adası 5x, şeker pancarı 7x, ananas 10x, karpuz 14x, pamuk 20x; tropik adanın meyveleri
  (yalnızca ağaç olan en pahalı ada) hepsinin çok üstünde (mango 15.000, avokado 17.000). Ağaçların fiyatı kendi getirisine göredir: her ağaç
  yaklaşık 45 dakikalık oyunda parasını çıkarır.
- **Maliyetler** kazançla birlikte büyür: lavanta adası 1.200, hayvan adası 2.500, koyun 24.000, inek 30.000, balık adası 65.000, üzüm adası
  170.000, şeker pancarı 420.000, ananas 1,4 milyon, karpuz 2,4 milyon, pamuk 5,5 milyon, liman 8 milyon, **tropik ada 15 milyon (adaların
  sonuncusu)**, fener köprüsü **25 / 40 / 55 / 80 milyon**. İlk beş dakikanın fiyatları (pazar, ilk tarlalar, ahır adası) hiç değişmedi.
- **Ölçüm (fener 30 / 50 / 70 / 100 milyon iken):** lavanta 12. dk, hayvan adası 19. dk, koyun 57. dk, inek 1 sa 34 dk, balık adası 2 sa 23 dk,
  üzüm adası 4 sa 34 dk, fırın 6 sa 27 dk, şeker pancarı 7 sa 10 dk, ananas 10 sa 33 dk, karpuz 13 sa 11 dk, pamuk 15 sa 46 dk, liman 19 sa 25 dk,
  tropik ada 23 sa 30 dk, fenerin aşamaları 27 sa 25 dk, 32 sa 13 dk, 39 sa 13 dk ve 48 sa 44 dk. Kazanç dakikada 2.600'den (ilk 3 saat)
  200.000'e (24. saatten sonra) çıkar. Fener sonradan 200 milyona indirildi: **hesapla oyunun sonu yaklaşık 43–44 saat** (yeniden ölçülmedi).
- Mağazadaki altın paketleri çiftlikle birlikte büyür (`Store.CoinsOf`, `Balance.CoinScale`: yeni çiftlikte 1x, her şey açıkken yaklaşık 100x);
  ödül altınları da (`Balance.CoinUnit`). Zümrütle alınanlar: kostüm çekilişi 60, kıyafet 40, araçlar 60 / 150 / 300 (araba gerçek parayla),
  evcil hayvanlar 400–750. Gerçek para fiyatları ₺39,99 – ₺899,99. Altın sayısı `int` olarak tutulur (en çok ~2,1 milyar): bütün oyunda
  kazanılan toplam yaklaşık 320 milyon.

### Son fiyat turu (2026-10-11, build 27)

Yukarıdaki maliyet ve ölçüm satırlarından sonra değişenler (bunlar geçerlidir):

- **Oran kuralı:** her ekin adasının bütün maliyeti (ada + tarla + fabrika) kendi gelirinin yaklaşık 2 saatinde, her ağaç yaklaşık 45
  dakikada çıkar. Geç adalar erken adalardan daha yavaş geri dönmez.
- **Liman:** seviye şartı yok, **150.000** altın (build 42) (`HarborCost`, `HarborLevel 0`); gemi siparişinin en düşük ikramiyesi 7.500 (`ShipBonusMin`).
- **Fener köprüsü:** 50 / 80 / 110 / 160 milyon (`LightCost`).
- **Fabrika yükseltmesi** artık kazandırır: seviye başına o fabrikanın ürününe +%20 satış fiyatı (`FactoryPricePerLevel`, `Game.BasePrice`).
- **Fırın ve mandıra** 50.000 (`World.Map.cs`), **ekmek** 150 (`Balance.Price`).
- **Madenler:** zümrüt madeni saatte 10, deposu 30; altın madeni saatte 1 milyon, seviyeleri 6 / 9 / 12 milyon; arazi 1,1 milyon (`MineHourly`, `MineCost`, `MineLandCost`).
- **Ölçüm (botla, fenerin 2. aşamasına kadar; sonrası saatte ~19–20 milyon gelirden hesap):** lavanta 13. dk, hayvan adası 19. dk, koyun
  58. dk, inek 1 sa 35 dk, balık 2 sa 24 dk, üzüm 4 sa 33 dk, şeker pancarı 7 sa 10 dk, liman 8 sa 30 dk, ananas 11 sa, karpuz 13 sa 14 dk,
  pamuk 15 sa 08 dk, tropik ada 18 sa 37 dk, fener yaklaşık 22 / 26 / 32 / **40. saat**.

## Şans Kartları (build 31)

- **Nerede:** soldaki sütunun en altındaki mor kart butonu. Tam ekran bir sayfa açılır (`Hud.Cards.cs`; kurallar `Core/Cards.cs`,
  sayılar `Balance.Card*`): çayırda **ileriye doğru kıvrılan bir yol**, 20 aşama tek ekranda (beş beş dört sıra; alttan başlar,
  her sıranın sonunda sandık, en üstte büyük altın sandık). Çiftçi oynanan aşamanın üstünde durur, aşama geçilince bir sonrakine
  zıplar. Sandıkların altında o noktada birikmiş ödül yazar. Üstte biriken ödül, altta tahta panoda dört kart (ya da o anki seçim).
  Bedava tur ya da yarım tur varsa butonda kırmızı nokta yanar.
- **Kurallar (build 41):** her aşamada 4 kart kapalı gelir: **3'ünde 1 zümrüt, 1'inde bomba**, yerleri karışık (her kart %25,
  sayfada yazılı; `Balance.CardPrizes`). **5, 10 ve 15. aşamada bomba yok, dört kart da 5 zümrüt** (`CardTopPrize`), **20. aşamada
  dört kart da 25 zümrüt** (`CardFinalPrize`). Seçilen kartın zümrüdü biriken ödüle eklenir; **bomba** turu bitirir ve biriken
  zümrütler oyuncuya verilir: hiçbir şey kaybedilmez, zümrütle devam ya da "al / riske at" seçimi yoktur (Apple bireysel hesapta
  kumar benzeri içeriğe izin vermiyor; yaş formunda Simulated Gambling: None). 20. aşamayı geçen 2 Altın Sandık + 300 altın birimi
  de alır (eski 500 zümrüt build 41'de kaldırıldı). Eski sürümden kalan yarım tur `Cards.Settle()` ile o aşamayı yeniden dağıtır.
- **Bilet (build 33):** her tur **1 bilet** ister (`Cards.Tickets`, `Save.D.cardTickets`). Oyuna başlarken **1 bilet** verilir, günlük
  bedava tur **yoktur**. Günde **3 video** izleyen **1 bilet** alır (`CardAdsPerTicket`; sayfada üç nokta ilerler). Sandıklardan bilet
  çıkabilir: **tahta %0, gümüş %10, altın %17** (build 42; `ChestTicketChance`; sandık kartında yazar, açılınca satırı çıkar). Gerçek parayla:
  **1 bilet ₺19,99** (sayfada "1 bilet al"), mağazanın "Şans Kartı Biletleri" bölümünde **5'li ₺79,99, 25'li ₺324,99, 100'lü ₺999,99**
  (ürün kimlikleri `ticket1`, `ticket5`, `ticket25`, `ticket100`; mağaza ürünü sayısı 20 oldu). Butonun üstünde eldeki bilet sayısı yazar.
  Yarım kalan tur kayıtta durur.
- Test: `FARM_QUICK=29`.

## Öğretici: ambar ve ilk eleman zorunlu (build 31)

- **Ders sırası:** hasat → satış → **ambarı aç ve ilk elemanı tut** → yükseltme → fabrika → yeni alan (`Tutorial.cs`; metin anahtarları
  eski numaralarıyla kaldı, `Tutorial.Key`).
- **İlk eleman tutulana kadar başka hiçbir şey yapılamaz** (`Tutorial.Guided`): yan butonların hepsi gizlenir (yalnızca ayarlar kalır),
  kendiliğinden açılan pencereler (günlük ödül, başlangıç teklifi) bekler, yalnızca yoldaki alanlar alınabilir: hasat ve satış
  derslerinde pazar, sonra "Arazi" ve **ambar** (`Tutorial.PadAllowed`). Kapalı alanın etiketi soluktur, üstünde durunca
  "Önce görevi bitir!" yazar. Üstteki görev çipi ambar için biriken altını gösterir (ör. 230/400). Satış dersinin ödülü 300 altın
  (ambara yetişmek için). Ambar alınınca ilk elemanın parası eksikse oyun tamamlar.
- **Basılacak buton gösterilir:** ekran kararır, butonun üstünde yuvarlak bir ışık, sarı halka ve dokunma dalgası açılır; beyaz
  bir el gelip butona basar gibi yapar; üstünde beyaz bir balonda ne yapılacağı yazar. Başka bir yere dokunulamaz. Sırayla: ilk
  tarlada eylem butonu, ambarın penceresinde ilk eleman, yükseltme butonu ve en ucuz yükseltme, harita ve "Git".
- Test: `FARM_QUICK=30`. (Öğreticiyle ilgisi olmayan bot testleri öğreticiyi bitmiş sayar.)

## Fırsatlar (özel teklifler, build 34–35; build 41 ve 42'de değişti)

**Build 42:**
- **Açılır pencereler (`Hud.TickDeals`):** bütün teklifler arka arkaya **yalnızca oyun açılınca** gelir (`DealChainFirst` saniye sonra).
  Sonra oyunda **4 dakikada bir rastgele tek teklif** (`DealRandomEvery`, `Deals.RandomPool`, aynısı üst üste gelmez) ve kumbara
  açılabilecek kadar doluysa **5 dakikada bir kendi penceresi** (`DealPiggyEvery`) gelir. İkisi arasında en az 1 dakika olur.
- **Fiyatlar** (App Store ve Google Play'de de değişti):
  - Araba ₺69,00.
  - Reklamsız + Çevrimdışı ₺49,99.
  - Kumbara ₺80,00.
  - Unicorn ₺59,99. Unicorn sahip değilse 3. seviyeden itibaren ayrı teklif olarak da çıkar (`Deals.UnicornOn`, `Hud.BuildUnicornDeal`).
- **Kumbara kârı (`Deals.PiggyProfitPercent`):** içindeki zümrütleri en avantajlı zümrüt paketinin fiyatıyla karşılaştırır.
  Pencerede "%X Daha Fazla" rozeti ve "Mağazadaki zümrütlerden %X daha kârlı!" yazar. Örnek değerler: 150 zümrütte %0, 250'de %10,
  350'de %55, 500'de %120.
- **Bedava ödüller dörtte bir (`Deals.Quarter`):**
  - Merdivenin bedava basamakları 2 zümrüt + 2.500 altın ve 3 zümrüt + 1 bilet.
  - Kral tahtasında bedava çekiş ödülün dörtte birini verir; butonda "1/4 ÖDÜL" yazar.
  - Sonsuz zincirlerdeki bedava kartlar da dörtte bire indi. Zümrüt, altın ve bilet dörde bölünür (en az 1); tek sandık, güçlendirme
    ve kostüm bölünemediği için aynı kalır.
- **Sonsuz Hasat**'ta **ilk 2 kart bedava** (`DealEndless0Free`), sonra ücretli ve bedava kartlar sırayla gelir; zincir bitmez.
- **Sandıklar üçte birine indi:**
  - Altın aralığı `ChestLoot` içinde CoinUnit'in onda biri cinsinden yazılır.
  - Zümrüt: tahta 0, gümüş 0–1, altın 1–2.
  - Güçlendirme şansı %10 / %20 / %33.
  - Bilet şansı %0 / %10 / %17.
- **Diğer değişiklikler:**
  - Araç zümrüt fiyatları iki katı: 120 / 300 / 600 / 1000.
  - Liman 150.000.
  - Yeni oyuncu teklifi 24 saat.
- **Ekran:**
  - Kumbara ikonunda zümrüt varken atan kırmızı nokta durur.
  - Sağ üstte, taşınan eşyaların solunda, üstü çizili "ADS" butonu Reklamsız teklifini açar (paket alınmadıysa, 3. seviyeden itibaren).
- **Ayarlar:**
  - **Grafik** Düşük / Orta / Yüksek (`Core/Gfx.cs`), Mac'te de çalışır.
    - Düşük: gölge yok, son işleme (renk düzeltme, parlama) ve HDR yok, kenar yumuşatma yok, düşük çözünürlük, 30 fps.
    - Orta: sert ve kısa gölge (2048'lik harita), hafif kenar yumuşatma, biraz düşük çözünürlük; ortam gölgesi (SSAO) yok.
    - Yüksek: yumuşak gölge (4096'lık harita), ortam gölgesi, tam kalite.
    - **Otomatik (build 47):** oyuncu Ayarlar'dan seçmedikçe herkes **Yüksek**'te başlar; `Gfx.Watch` oyun sırasında
      kare hızını 8 saniyelik dilimlerle ölçer, üst üste iki dilim yavaşsa (Yüksek'te 45 fps altı, Orta'da 26 fps altı)
      bir kademe düşer ve bunu kayıtta tutar (`gfxAuto`). Ayarlar'dan seçilen seviyeye dokunulmaz (`gfxPicked`).
      Build 45–46'nın Düşük'te başlattığı yeni oyuncular (14 Kasım 2026'dan sonra başlayıp seçim yapmamış olanlar)
      otomatiğe geçirilir. Test: `FARM_QUICK=33` (kareleri 20 fps'e kısıp iki düşüşü dener).
    - Eski kayıtta hiç seçilmemişse cihaza göre seçilir: belleği 3,5 GB'tan az ya da 4 ve daha az çekirdekli cihazda Orta, diğerlerinde Yüksek.
    - Ortam gölgesi (SSAO) sahneyi derinlik ve normal için bir kez daha çizer ve ekranı bulanıklaştırır; telefonda en pahalı
      kısımdı ve eskiden her seviyede açıktı. Gölge haritası çözünürlüğü ve SSAO yalnızca derlenmiş oyunda değişir (editörde açık kalır).
  - **Promo Kod** (`Core/Promo.cs`). `FARM50` oyuncu başına bir kez 50 zümrüt verir. (Test için yazılan sınırsız zümrüt kodu
    mağazaya gitmeden kaldırıldı.) Build 48'den itibaren gizli bir kod **Sınırsız Kaynak Cenneti**'ni bedava açar; oyunda yalnızca
    kodun SHA-256'sı durur, kodun kendisi `~/Keys/FarmoraIslands/promo.txt` içindedir (git'e girmez). Test: `FARM_QUICK=33 FARM_PROMO=<kod>`.
  - "Puan ver" artık "Çiftliğini seviyor musun?" penceresini açar. Pencerede **Yorum Gönder** butonu destek adresine e-posta açar.
- **Analitik (GameAnalytics, `Core/GaAnalytics.cs`):** telefonlarda oyunun olayları GameAnalytics'e gider.
  - Oturum, geri dönüş oranı (1., 7., 30. gün) ve oynama süresini GameAnalytics kendisi ölçer.
  - Öğretici adımları ve oyuncu seviyeleri ilerleme olayı olarak gider; hangi adımda oyuncu kaybedildiği görülür.
  - Ödüllü reklamlar ve geçiş reklamları reklam olayı, satın almalar mağazanın aldığı gerçek fiyat ve para birimiyle
    satış olayı olarak gider (`IapStore.PriceInfo`). Bedava ödüller satış sayılmaz.
  - Diğer olaylar (ada, fabrika, yükseltme, sipariş, görev, dakikalık ekonomi özeti) tasarım olayı olarak gider.
  - Anahtarlar projede değil: `~/Keys/FarmoraIslands/gameanalytics.txt` (`ios_key=`, `ios_secret=`, `android_key=`,
    `android_secret=`). `BuildTools.ConfigureGameAnalytics` her telefon derlemesinde bunları SDK'nın ayar dosyasına yazar
    (`Assets/Resources/GameAnalytics/Settings.asset`, git dışında). Dosya yoksa o derleme analitik göndermez.
  - Paket: `com.gameanalytics.sdk` 8.3.1 (OpenUPM). AdMob olduğu için SDK `gameanalytics_admob_enabled` tanımını kendisi açtı.
- **Ahır ve işçiler:**
  - Ahırın halkası artık **ambarın içini** gösterir (`Hud.BuildBarn`). Her ürünün adı, adedi ve değeri yazar; yanında **Al**
    (`Barn.Take`: çantaya sığdığı kadar koyar) ve **Sat** (`Barn.SellKind`) butonları vardır. En üstte ambar yükseltmesi ve
    **Hepsini sat** butonu durur.
  - Ambarın yanında durunca ürünlerin kendiliğinden çantaya dolması **kalktı**; ne alınacağını oyuncu seçer.
  - **İşçi tutma ve geliştirme** Yükseltmeler penceresinin **İşçiler** sekmesine taşındı (`Hud.BuildWorkers`, `OpenWorkers`).
  - Öğreticinin işçi dersi bu yüzden Yükseltmeler butonunu gösterir. Ahır alınınca buton görünür ve pencere İşçiler sekmesinde açılır.
  - Mağaza butonunda alışveriş arabası (`Models.Cart`), Yükseltmeler butonunda altın para üstünde yeşil yukarı ok
    (`Models.UpArrow`) var.
- **Görünüm:**
  - **Pencere renkleri (`Hud.ThemeOf`):** yükseltmeler yeşil, mağaza ve kumbara pembe, garaj mavi, çark mor, ödüller ve sandıklar
    altın, kostümler turkuaz, güçlendirmeler turuncu. Bu pencerelerin çerçevesi, kurdele başlığı (iki ucunda yıldız), üstten renk
    geçişi, kenarlardaki konfeti ve arkada dönen ışınlar o renkte. Satırlar (`Hud.Row`) da açık tonunu alır.
  - Yükseltme kartları dal renginde, sandık kartları türünün renginde, takvim günleri ayrı açık renklerde.
  - **Şans çarkı (build 48, `Hud.BuildWheel`):** gösteri tarzı: gökyüzü, bulutlar ve dönen ışık önünde yeşil tepe, kırmızı
    sahne üstünde **16 dilimli** çark (`UIKit.MakeWheel`, `Balance.WheelSlices`: altın, zümrüt, 25 zümrütlük büyük ödül,
    güçlendirme, tahta sandık, şans kartı bileti), altın çerçevede yanıp sönen 32 ampul, her dilimde sallanan ibre. Kazanılan
    dilim büyür, ibreden yıldızlar saçılır, ödülü yağar. Ortalama bir çevirme ~0,9 zümrüt + 1,3 CoinUnit (+ ara sıra
    güçlendirme/sandık/bilet).
  - **Günlük ödül takvimi (build 48):** her gün renkli bir kart, üstünde günün bandı, ödül yumuşak bir ışık içinde; bugünün kartı
    altın ışıkla nefes alır, alınanlara yeşil onay mührü basılır, 7. gün iki kat geniş "BÜYÜK ÖDÜL". Butonlar parlak hap butonlar.
    Son hali (`Hud.BuildRewards` / `BuildDaily`): pencerenin üstünde üç altın yıldızlı ahşap "Günlük Ödüller" tabelası, kenarlardan
    sarkan çiçekli sarmaşıklar, turuncu/mor sekmeler; günler altın çerçeveli renkli kartlarda (üstte ahşap "Gün N" etiketi, ortada
    ödül, altta beyaz yazı "+100 Altın"), alınanlarda büyük yeşil tik, 7. gün uzun kırmızı "GÜN 7 - BÜYÜK ÖDÜL" kartı; yeşil **AL**,
    klaket simgeli mavi **2 Katı Al!**. Test: `FARM_QUICK=34`.
  - **Tekrar Hoş Geldin (çevrimdışı kazanç, build 48, `Hud.OpenOffline`):** kart yok; kararan çiftliğin üstünde "FARMORA", sarmaşıklı
    ahşap tabela, ışık içinde el sallayan çiftçi, "Süre: 29 dakika", konfeti ve uçuşan paralar arasında altın dolu sandık, kocaman
    "+119 ALTIN", yeşil **AL** ve "Oynat ▶ / 2x" etiketli mavi **2 Katı Al!**. Test: `FARM_QUICK=34`.
  - **"Çiftliğini seviyor musun?"** ve **başlangıç teklifi** artık gösterişli pencerede (`OpenShow`):
    - Puan penceresinde el sallayan çiftçi, sırayla beliren 5 yıldız, altın "Puan ver", yeşil "Yorum Gönder", "Belki sonra" ve
      "Asla" (oyun bir daha kendiliğinden sormaz) var. Puan verene ödül yok: Google Play ve App Store bunu yasaklıyor.
    - Başlangıç teklifinde kırmızı "YENİ OYUNCULARA ÖZEL" kurdelesi, -%50 rozeti, içerik, üstü çizili eski fiyat ve "SADECE BUGÜN!"
      sayacı var.
  - **İşçi kıyafetleri (`Character.WorkerOutfits`)** artık meslek üniformaları: Çiftçi, Arıcı, Madenci, Çoban, Fırıncı, Balıkçı,
    Kaşif, Çiçekçi, Tamirci, Rock Yıldızı. Her birinin gömleği, pantolonu, şapkası ve aksesuarı ayrı; işçiler kendi saç renklerini
    korur. Yeni şapkalar 12–15: arıcı, baret, balıkçı, kaşif. Test: `FARM_QUICK=32` her pencerenin görüntüsünü alır.

**Build 41:** Hasat Merdiveni ve Çiftlik Kralı artık **her gece yarısı** yenilenir (`Deals.DaySeconds`); merdivenin bedava
basamakları 10 zümrüt + 10.000 altın ve 15 zümrüt + 1 bilet, Kral tahtasındaki zümrütler 80 / 40 / 250 (bonus 120) oldu.
Süresi dolan tekliflerde (Hasat Fırsatı, Merdiven, Kral) sayaç kırmızı ve kalan süreye göre **SADECE BUGÜN! / SON SAATLER! /
SON DAKİKALAR!** yazar (`Hud.UrgentNote`; her zaman gerçek süre, sahte aciliyet yok). **Reklamsız + Çevrimdışı** (sahip değilse,
3. seviyeden itibaren) ve **Kumbara** (açılabilecek kadar dolunca) zincirde **günde bir kez** en başta çıkar ve Fırsatlar listesinde durur
(`Deals.NoAdsDue / PiggyDue`, `Save.D.dNoAdsDay / dPiggyDay`). Ödüller de azaldı: seviye zümrüdü yalnız her 5. seviyede 3, özel sipariş
%8 ve en çok 2 zümrüt, görev bonusu 3, başarımlar 1/2/4/8, gemi 1, takvim (2x altın, 3 ve 4 zümrüt, tahta ve gümüş sandık), çark
zümrütü 1/2/3/5 ve 25 (build 48'de 16 dilim), reklamla zümrüt 3x2, sandıklar yaklaşık yarıya, yerde zümrüt 150–240 saniyede bir (aynı anda en çok 1), at nalı
altını %5, zümrüt madeni saatte 6; kumbara kazanılan her zümrüt için 5 biriktirir (eskiden 3), böylece dolma süresi aynı kalır.


Soldaki sütunun en altındaki pembe hediye butonu **Fırsatlar** listesini açar (`Hud.Deals.cs`; kurallar `Core/Deals.cs`, ürünler
`Balance.Packs` içinde `deal = true`, sayılar `Balance.Deal*`). Görünüm `Hud.Show.cs` (koyu mor arka plan, renkli sahneli kart, kalın
başlık, kırmızı "%X Daha Fazla" rozeti, yeşil fiyat butonu; büyük resimler `Icons` içinde 512 pikselde çizilir).

- **Hasat Fırsatı** (`deal_harvest`, ₺94,99): günde bir, ilk açıldığından itibaren 4 saat; 400 zümrüt + 200.000 altın + güçlendirme + 3 bilet.
- **Hasat Merdiveni** (6 basamak): **1. ve 4. basamak bedava** (içerikleri küçük), 2. ₺79,99, 3. ₺149,99, 5. ₺149,99, **6. (son)
  ₺249,99** (`ladder1`–`ladder6`; fiyatı boş olan basamak bedavadır). Biri alınınca sıradaki açılır, her hafta yenilenir; hiç basamak
  alınmamışken **hepsi birden** `ladder_all` ₺299,99 (build 42'de ₺529,99'dan indi): alınmamış basamakların hepsini verir, bedava
  ilk basamak alınınca da durur, "%X Daha Fazla" rozetiyle (`Deals.LadderAllOn`, `LadderAllPercent`).
- **Çiftlik Kralı** (`king`, çekiş başına ₺47,99; **her yeni tahtada ilk çekiş bedava**): 12 ödüllü tahta (altın, zümrüt, sandıklar, güçlendirme, bilet, sahip olunmayan bir
  kostüm), ortada Kral. Her çekişte kalanlardan biri çıkar, **hepsi eşit şans** (pencerede yazılı); her 4 çekişte bonus. 60 saatte bir
  yeni tahta.
- **1+6 Paket** (`one6`, ₺94,99): 1 satın alınır, ardından 6 bedava ödül sırayla alınır; bitince bir hafta sonra yeniden gelir.
- **Sonsuz Hasat** (`endless0`, ücretli kartı ₺149,99) ve **Sonsuz Teklif** (`endless1`, ₺144,99): bitmeyen kart zinciri (ilki dikey: build 42'den beri
  ilk 2 kart bedava, sonra ücretli ve bedava sırayla; ikincisi ızgara: bedava ×3, ücretli, bedava ×2…). **İkisinde de ilk kart bedava ve küçük.** Her kart çubuğa puan ekler (sepet / tohum); çubuk dolunca
  bonus sandık.
- **Kendiliğinden açılma** (`Hud.StartDealChain`, `Deals.Active`; build 42'den beri yukarıya bakın): oyuna girince (birkaç saniye sonra), o an
  açık olan **bütün teklifler sırayla** gelir: biri çarpıyla kapatılınca sıradaki açılır. Sıra: Hasat Fırsatı → Çiftlik Kralı →
  Merdiven → 1+6 → Sonsuz Hasat → Sonsuz Teklif. Öğretici oyuncuyu yönlendirirken (ilk eleman tutulana kadar) gelmez; başka bir
  pencere açıkken ya da reklamdan hemen sonra bekler. (`Balance.DealChainFirst`)
- Mağaza ürünleri: 10 yeni (`deal_harvest`, `ladder2`, `ladder3`, `ladder5`, `ladder6`, `ladder_all`, `king`, `one6`, `endless0`,
  `endless1`; bedava basamaklar ürün değildir), toplam 30.
- Test: `FARM_QUICK=31`.

## İnternetsiz oynama

Oyun internet ister. İnternet yoksa ve oyuncu **Reklamsız + Çevrimdışı** paketini (`noads`, ₺49,99) almamışsa ekranı kaplayan
"İnternet bağlantısı yok" uyarısı çıkar; altında bu paketin adı, açıklaması ve fiyatı yazar, "Tekrar dene" butonu vardır
(`Hud.NoNet.cs`, `Net.MayPlay`). Satın alma bu ekrandan yapılamaz (mağaza internetsiz çalışmaz); paket internet varken mağazadan alınır.

## Mağaza ve FarmPass

- **Mağaza (`Hud.Store.cs`, `BuildPacks`; sağdaki sütunun en üstündeki pembe tezgâh butonu, zümrüt sayacının "+"sı, ve altın sayacının
  "+"sı (o, mağazayı altın paketlerinde açar)):** gerçek parayla
  alınan her şey tek pencerede, kaydırmalı bir listede. Her şey bir kart: üstte resmi, adı, içindekiler, **altında fiyat butonu**. Sırayla:
  reklamla bedava zümrüt, **Paketler** (Başlangıç Paketi + üç karma paket), **Zümrüt** (4), **Altın** (2), **Özel** (FarmPass, Reklamsız +
  Çevrimdışı, Kumbara, Unicorn). Bir kere alınanlar alındıktan sonra "Alındı" yazar; kumbara yeterince dolmadan açılmaz. Satın alınca liste
  olduğu yerde kalır. İndirimli başlangıç teklifi listede yoktur (aynı paketin süreli indirimi, kendi penceresiyle gelir).
- **Araba gerçek parayla:** dört araçtan en hızlısı (araba) zümrütle değil gerçek parayla satılır (`car` ürünü, ₺69,00, `Balance.VehiclePack`,
  `Pack.vehicle`); garajda fiyat butonu, mağazada "Özel" bölümünde kartı vardır. Önceden zümrütle almış olan oyuncuda alınmış sayılır.
- **Karma paketler (`Balance.Packs`, `Pack.boosts`):** Çiftçi Paketi (200 zümrüt + 10.000 altın + her güçlendirmeden 2, ₺69,99), Hasat
  Paketi (600 + 40.000 + 5'er, ₺179,99, "EN POPÜLER"), Ada Paketi (1.500 + 120.000 + 10'ar, ₺379,99, "EN AVANTAJLI"). Parçaları ayrı
  almaktan ucuzdur. Mağaza ürün kimlikleri: `bundle1`, `bundle2`, `bundle3` (toplam 15 ürün oldu).
- **FarmPass (eski adıyla sezon bileti; `Hud.Season.cs`):** adı her dilde FarmPass. Amblemi (`Hud.PassEmblem`: altın çerçeveli turuncu
  madalya, beyaz yıldız, iki yaprak, büyük boyda "PASS" kurdelesi) pencerede, ekrandaki butonda, satın alma butonunda ve mağaza kartında
  durur. Kademe listesi artık **kaydırmalı**: bütün kademeler listededir, pencere alınacak ilk kademede açılır, önceki (alınmış)
  kademelere yukarı kaydırarak bakılır.
  **Build 48 görünümü (`Hud.BuildSeason`, `PassCard`):** yapraklı ahşap "FARM PASS" tabelası, "SEZON N" ve kalan gün, yıldızlı
  ilerleme çubuğu, gökkuşağı uçlu "Haftanın ürünü" şeridi; altta mavi ÜCRETSİZ ve turuncu FARMPASS yarıları, ortada mavi-turuncu
  şerit üstünde altın "Seviye N" madalyaları; kartlarda ödül resmi ve adı ("50 Altın"), alınanlarda yeşil tik, alınabilirler
  parlar, FarmPass yokken turuncu kartlarda kilit ve madalyadan karta zincir. Altta yapraklı yeşil "AL (n)" ve iki satırlı altın
  "₺249,99 / ay · FarmPass" butonu.

- **Halkalar:** bir binanın tam pencereli halkası (çiftlik, fabrika, arı ağacı, maden, liman, kulübe) pencereyi ancak oyuncu içinde
  **durunca** açar (`Hud.RingStand` = 0,3 sn, `Player.stillFor`); içinden yürüyüp ya da arabayla geçince bir şey açılmaz.

## Mağaza videosu (App Store önizlemesi)

`Store/AppPreview/` içindeki video oyunun kendisinden kare kare çekilir: `AutoShot.Trailer.cs` (yalnızca editörde) `FARM_TRAILER=<klasör>`
ve `FARM_SIZE=886x1920` ile sabit bir sahne dizisini oynatır (NexVory Games resmi ve sesi, yükleme resmi, ekim, hasat, satış, yeni ada, çiftliğin havadan
görünüşü, sandık, fener, son kart), her kareyi resim olarak ve çalınan her sesi zamanıyla yazar. Ses (oyunun kendi müziği ve efektleri,
logo için kısa bir giriş) ve film bunlardan birleştirilir: H.264 High 4.0, 30 kare/sn, 886x1920, stereo AAC 256 kb/sn, 30 saniyenin altında
(Apple'ın 6,5 / 6,7 / 6,9 inç iPhone önizleme ölçüsü). Yazılar Türkçe; İngilizcesi için oyun İngilizce açılıp yeniden çekilir.

## App Store ekran görüntüleri

`Store/Screenshots/<dil>/` içinde her dil (tr, en, de, es, pt) için 7 iPhone (eski ölçü 1290x2796: App Store Connect artık
6,3 inç 1206x2622 istiyor, bunlar yüklenmez; tam ekran stilini kullan) ve 7 iPad (2048x2732,
13 inç) görüntüsü: adalar, ekim-biçim, hayvanlar, üret-sat, evcil dostlar, sandık, fener. İki adımda yapılır:

1. Oyunun kendisi çekilir: `AutoShot.Store.cs`, `FARM_STORESHOTS=1` ile büyümüş bir çiftlik kurar (bütün adalar, işçiler,
   inekler, kedi), teklif pencerelerini ve bildirimleri susturur ve sekiz sahneyi çeker (satış sahnesi kullanılmıyor).
   ```sh
   FARM_AUTOSHOT=/tmp/raw FARM_STORESHOTS=1 FARM_SIZE=1170x2106 FARM_LANG=0 Unity -batchmode -projectPath . -executeMethod BuildTools.PlayForShots
   ```
   iPad için `FARM_SIZE=1546x2062`; `FARM_LANG` 0 tr, 1 en, 2 de, 3 es, 4 pt.
2. Başlık ve çerçeve eklenir: `python Store/Screenshots/mkshots.py /tmp/raw iphone tr Store/Screenshots/tr` (Pillow gerekir).
   Başlıklar, sahne sırası ve renkler betiğin başındadır.

**Tam ekran stili** (`Store/Screenshots/full/<dil>/`, mağazaya yüklenen bu; iPhone 1206x2622, iPad 2048x2732, Google Play
`android_*` 1080x1920: Play tam 9:16 istiyor; telefon ve iki tablet alanına aynı set yüklenir): oyun görüntüsü bütün ekranı kaplar, başlık üstüne biner. Bot ekran
ölçüsünde ve HUD butonları gizli çeker (`FARM_STOREFULL=1 FARM_SIZE=1206x2622` ya da `2048x2732`; kamera biraz geri çekilir,
sandık penceresi aşağı kayar), betik sonuna `full` alır: `mkshots.py /tmp/raw iphone tr Store/Screenshots/full/tr full`.
`FARM_STOREONLY=chest` yalnızca sandık sahnesini çeker (build 42'de sandık ödülleri değişince sadece o fotoğraf yenilendi; çekilen
sandık gerçek bir çekiliştir: o türün en çok zümrüdü, iki ayrı güçlendirme ve bilet çıkan tohum seçilir).

## Gelir (reklam ve satın alma)

- **İnternet şartı (`Core/Net.cs`, `Hud.NoNet.cs`):** oyun internet bağlantısı olmadan oynanmaz (gelir reklamdan
  geldiği için). Bağlantı yokken ekranı "İnternet bağlantısı yok" bildirimi kaplar, hiçbir şeye dokunulamaz;
  bağlantı gelince kendiliğinden kalkar ("Tekrar dene" butonu da var). **"Reklamsız + Çevrimdışı" paketi (₺199,99;
  eski "Reklamları Kaldır")** hem reklamları kapatır hem de internetsiz oynamaya izin verir.

- **Ödüllü reklamlar (hep oyuncunun seçimi):** çark çevirme, günlük ödülü ikiye katlama, 3 dakikalık 2x altın, bedava
  zümrüt, yeni sipariş, tahta sandık, oyun kapalıyken kazancı ikiye katlama. Reklam yoksa buton "Şu an reklam yok" der.
- **Ara reklamlar 3 dakikada bir (build 47):** önce doğal molalarda (tam ekran bir pencere kapatılınca, satış bitince,
  yeni arazi açılınca); mola gelmezse 3 dakikalık oyun dolunca 3 saniyelik "Reklam geliyor..." uyarısıyla
  (`Balance.AdGap` = `AdTimedFallback` = 180). Öğreticinin ilk dört dersinde, bir satın almadan sonraki 30 saniyede
  ve son reklamdan sonraki 3 dakika dolmadan **gösterilmez**; "Reklamsız" alınınca tamamen kapanır.
- **Reklam kütüphanesinin cevapları** (onay formu, başlatma, yükleme, kapanma) `AdMobAds.Pump` ile oyunun kendi
  kuyruğundan çalıştırılır. Build 46'ya kadar kütüphanenin `RaiseAdEventsOnUnityMainThread` seçeneği kullanılıyordu:
  ilk açılışta onay cevabı hiç gelmediği için reklamlar başlamıyordu (emülatörde `[Ads]` kayıtlarıyla doğrulandı).
- **Sınırsız Kaynak Cenneti** (`unlimited_resource_paradise`, `Core/Paradise.cs`, build 47): sadece Google Play'de,
  sadece ABD'de, 99,99 $. Alan oyuncunun altını, zümrüdü, bloğu, bileti ve güçlendirmesi hiç bitmez (harcamak
  eksiltmez, HUD "∞" gösterir); bütün kostümler, işçi kıyafetleri, evcil hayvanlar (unicorn), araçlar (araba),
  reklamsız ve her sezonun FarmPass'i onundur; ona teklif penceresi açılmaz. Mağazada yalnızca mağaza fiyatını
  bildirdiğinde (satıldığı ülkede) ya da alınmışsa görünür. Test: `FARM_QUICK=33`.
- **Paketler:** başlangıç paketi, reklamları kaldır, zümrüt ve altın paketleri. Fiyat, mağaza bağlanınca mağazanın
  o oyuncuya gösterdiği fiyattır; o zamana kadar `Balance.Packs` içindeki yer tutucu görünür.
- **Sıradaki adalar:** satın alınabilecek her **ada** (kendi köprüsüyle ulaşılan arazi; halkası çıkmış olan) alınmadan önce
  yerinde görünür: mavi bir sis içinde ada, üstünde kulübe, ağaçlar ve kayalar, kıyısında köpük halkası (`IslandPreview.cs`).
  Köprüsü de durur; köprünün ortasının üstünde asma kilit simgeli, **adanın adını** yazan lacivert bir levha asılıdır. Adanın
  halkasında ayrıca tabela yoktur (isim iki kere yazmasın, yazılar üst üste binmesin diye). Bunlara basılamaz, sadece görüntüdür;
  satın alma halkası suyun üstünde değil köprünün tahtaları üstünde durur (`World.PadPos`). Ada alınınca görüntü kalkar, gerçek
  ada yükselir. Aynı kara parçasına eklenen araziler (pazar, kuzey, ağıllar, değirmen avlusu...) böyle gösterilmez. Test botu
  her arazi alımından sonra ekranda üst üste binen tabela var mı diye bakar (`World.SignClashes`); uzun adlar tabelaya küçük yazılır.
- **Tropik ada:** balık adasının batısında, köprüyle bağlı, yemyeşil büyük ada (18 x 11, fiyatı 12.000; kodda adı `coco`).
  Ortasında uzun mavi bir **lagün** ve çevresinde halka yol var. Yolun dışında iki sıra halinde **yedi meyve ağacı** durur,
  her biri ayrıca satın alınır (ağaç fiyatı; meyvesinin satış fiyatı): kuzeyde **böğürtlen** (1.800; 60), **kakao** (2.600; 75),
  **mango** (2.800; 90), **avokado** (3.200; 100); güneyde **yaban mersini** (1.600; 50), **ejder meyvesi** (2.000; 80),
  **hindistan cevizi** (2.400; 70). Lagünün doğusunda iki palmiye arasında hamak, meşaleli pazar tezgâhı, köprünün yanında
  şemsiyeli ve sörf tahtalı küçük bir plaj; kuzey kıyısında fener köprüsünün başlangıcı. Diğer adalar gibi anahtar verir.
  Mango, avokado ve böğürtlen yeni ürünlerdir (`Item` listesinin sonuna eklendi); yaban mersini ve kakao eskiden vardı, geri
  geldi (kakaonun fiyatı 22'den 75'e çıktı). Ejder meyvesi ağacı eskiden ananas adasındaydı; onu almış olanlara parası (2.000)
  geri verilir (kayıt sürümü 17).
- **Ekin adaları ve fabrikaları (son düzen):** üzüm adasındaki fabrika artık **pekmez** yapar (ürünün kodu `Item.Molasses`,
  eskiden üzüm suyuydu; fiyatı 120). Eski karpuz adası **şeker pancarı adası** oldu: tarlasında şeker pancarı yetişir, fabrikası
  **şeker** yapar (105). Karpuz ve karpuz suyu fabrikası (140) kuzeydeki yeni **karpuz adasına** (7.500) taşındı; onun da
  kuzeyinde yeni **pamuk adası** (9.500) var, pamuk tarlası ve **kumaş fabrikasıyla** (160). İkisi de köprüyle bağlı, ikisi
  de anahtar verir (toplam 14 anahtar). **Ananas adası** güneye doğru büyüdü (11 x 8 → 13 x 12), tarlası da (3,6 x 3,6 → 5,4 x 7,2).
  Eski kayıtlarda karpuz adasının işçisi, seviyeleri ve fabrikasının seviyesi/stoğu şeker pancarına geçer (kayıt sürümü 18).
  Şeker pancarı yeni bir ekin (`Balance.Crops` sonuna eklendi), pamuk eski yerinde yeniden açıldı.
- **Sandık açma gösterisi (`Hud.OpenChest`):** "Kır"a basınca içindekiler hemen oyuncunun olur, sonra gösteri oynar: sandık
  yukarıdan düşüp seker, üç kez gittikçe sertleşerek sarsılır, beyaz bir parlamayla kapağı açılır (açık kapaklı, içi altın
  dolu ikinci resim: `Models.ChestOpen`, ikon `chestopen0..2`), arkasında sandığın renginde ışınlar döner, yıldızlar
  saçılır; çıkan her şey sandıktan fırlayıp kendi satırına konar, en son "Tamam" butonu gelir. Yaklaşık 2,5–3 saniye.
  Pencere gösterinin ortasında kapatılırsa bir şey kaybolmaz.
- **Kostüm nadirlikleri:** 15 kostüm üç sınıfta: **Nadir** (7: Kovboy, Denizci, Şef, Kışlık, Profesör, Plajcı, Bahçıvan), **Destansı** (5: Korsan,
  Palyaço, Ninja, Astronot, Viking), **Efsanevi** (3: Kral, Büyücü, İskelet). Sınıf, karenin çerçeve rengi ve etiketiyle gösterilir (mavi / mor /
  altın). Özel kostümlerin kendi parçaları vardır (`Character.Special`: palyaçonun peruğu, burnu, yakası ve dev ayakkabıları; iskeletin kafatası,
  kaburgaları ve kemikleri; kralın pelerini ve kürk yakası; büyücünün şapkası, sakalı ve cübbesi; ninjanın maskesi ve kılıcı; astronotun kaskı ve
  tüpü). Çekiliş şansa bağlıdır ve oranlar butonun altında yazar (`Balance.CostumeOdds`: nadir %75, destansı %21, efsanevi %4). Önce sınıf
  belirlenir, sonra o sınıftan sahip olunmayan bir kostüm verilir; o sınıfın hepsi alınmışsa biri tekrar çıkar ve zümrütün bir kısmı geri gelir
  (`CostumeDupGems`: 30 / 40 / 60). Efsanevisiz 40 çekilişten sonraki çekiliş kesin efsanevidir (`CostumePity`). Kral, Başlangıç Paketi'yle de gelir.
- **Kostüm çekilişi:** "Rastgele aç"a basınca kostüm hemen oyuncunun olur, sonra gösterisi oynar: altın ışık kapalı kostümlerin
  üstünde gittikçe yavaşlayarak gezer, kazanılanın üstünde durur, karanlık şekil renklenip fırlar, yıldızlar saçılır, adı yazılır
  (`Hud.BuildCostumes`). Gösteri sırasında pencere başka dokunuşa cevap vermez.
- **Pencerelerin görünüşü (CHECKPOINT-GAMMA'dan sonra):** bütün pencereler ahşap çerçeveli krem bir sayfadır (üstte hafif
  parlama, altında yumuşak gölge); başlık, iki ucunda yaprak olan ahşap bir tabeladadır; satırlar gölgeli kart gibidir
  (`Hud.Open`, `Hud.Row`).
- **Görüntü kalitesi (CHECKPOINT-GAMMA'dan sonra):** gölgelendirme sert basamak yerine yumuşak geçişlidir (`_RampLo/_RampHi`),
  güneş gölgeleri 4096'lık haritadan ve en yumuşak ayarda çizilir, nesnelerin yere ve birbirine değdiği yerler hafifçe kararır
  (ekran-uzayı ortam gölgesi; `BuildTools.EnsureAmbientOcclusion` bunu çizime bir kere ekler), son görüntüde film tipi ton
  eşleme, biraz sıcak renk dengesi, parlama ve hafif kenar kararması vardır (`Resources/PostFx`, `BuildTools.CreatePostFx`;
  `Exposure` sayısı değişince profil yeniden yapılır). Bunların telefondaki hız etkisi ölçülmedi.
- **Evcil hayvanlar penceresi:** kulübenin halkasında açılır. Solda sayfalar (Tümü, Çiftlik, Orman, Deniz, Özel), sağda
  resimli kartlar: her kartta hayvanın kendi modelinden çekilmiş resmi, arkasında geldiği yerin küçük manzarası, altında adı,
  köşesinde zümrüt fiyatı ya da (yanındaysa) yeşil tik. Karta basınca altta ne yaptığı ve butonu çıkar (Satın al / Yanına al /
  Kulübeye). Sekiz hayvan var (`Balance.Pet*` tabloları). Köpek (3.000) ve kedi (8.000) **altınla**, unicorn **gerçek parayla** (`unicorn` ürünü, ₺79,99), diğerleri **zümrütle** alınır:
  tilki 200, rakun 220, papağan 260, penguen 300, panda 380. Papağan yürümez, çiftçinin yanında kanat çırparak **uçar**. Modelleri iri başlı, parlak gözlü çizildi; her birinin taşıma miktarı ve varsa yürüme / satış bonusu ya da zümrüt bulması farklıdır.
- **Fabrika kapasitesi:** bir fabrika yükseltilince hızlanmanın yanında içine aldığı ekin de artar: 40 → 70 → 110
  (`Balance.FactoryStockCaps`); çatısındaki tabela ve yükseltme satırı yeni kapasiteyi gösterir. Fırının un deposu da aynı.
- **Çalılar:** yaban mersini, böğürtlen, ahududu ve frenk üzümü ağaçta değil, büyük ve alçak bir çalıda yetişir
  (`Models.BerryBush`, `FruitTree.bush`); sallama oyunu aynıdır. **Ahududu** çalısı (3.000; meyvesi 70) karpuz adasında,
  **frenk üzümü** çalısı (3.600; 78) pamuk adasında, köprünün yanında durur; ikisi de ayrıca satın alınır.
  Karpuzun şekli yenilendi: uzunca gövde, boydan boya koyu çizgiler, sap (`Models.Melon`).
- **Anahtarlar, fener köprüsü ve final:** kendi köprüsüyle ulaşılan 14 ada (maden, ambar, lavanta, arı, ördek, balık, tropik,
  hayvan, buğday, üzüm, şeker pancarı, karpuz, pamuk, ananas) satın alınınca **1 anahtar** verir; anahtar oyuncuya uçar, ekranda "Anahtar bulundu! 3 / 14"
  çıkar. **Deniz feneri** ilk günden beri uzakta, tropik adanın kuzeyinde, eski yerinde ve eski görünüşüyle durur (kum, yeşil
  tepe, üç ağaç; balkonunda "İmdat!" diye el sallayan kız var) ama oraya yol yoktur. Adacık bir arazi parçası değildir: yuvarlak
  şekli yürünebilir zemin olarak işaretlenir, tepenin yüksekliğini `World.LightHeight` verir. Tropik adanın kuzey kıyısında
  köprünün **karartılmış, asma kilitli ilk parçası** durur, kilidin üstünde **anahtar sayacı** ("11/12") yazar: 12 anahtar toplanmadan köprü
  yapımı başlamaz. 12 anahtar tamamlanınca kilit açılır ve ilk aşama satışa çıkar. Köprü dümdüz kuzeye, fenerin kapısının önündeki
  kıyıya gider; 16 birim uzunluğundadır ve **4 aşamadır**, her ödeme 4 birimlik bir parça açar (`Balance.LightCost`:
  50.000 / 100.000 / 175.000 / 275.000, toplam 600.000; `Balance.LightStageLen`). Her aşamanın halkası bir öncekinin ucunda,
  tahtaların üstündedir. Son aşama ödenince **final sahnesi** oynar (`Ending.cs`, ~24 sn, "Geç" ile atlanır): çiftçi köprüden
  koşar, anahtarlar kapıyı açar, kız çıkar, büyük gemi iskeleye yanaşır, ikisi binip akşam güneşine doğru açılır, "MUTLU SON"
  kartı gelir. İlk izleyişte +100 zümrüt (`Balance.EndingGems`). Sonra oyun fenerin önünde devam eder: kız kapının yanında durur,
  gemi iskelede bağlıdır. Oyun final sırasında kapanırsa sahne açılışta baştan oynar (`Save.D.ended`). Harita kuzeye ve güneye doğru
  büyütüldü (`Island.H` 60 → 88, `Z0` -12 → -16); dünya haritası penceresi haritayı sığacak ölçekte çizer.
- **Kumbara:** zümrüt biriktirir. Oynayarak kazanılan her zümrüt için (görev, sipariş, seviye, çark, sandık, sezon, gemi...)
  kumbaraya 3 zümrüt daha girer; satın alınan zümrütler, zümrüt madeni ve kumbaranın kendi ödemesi saymaz. En çok 500 tutar,
  en az 150 birikince **gerçek parayla** açılır (`piggy` ürünü, ₺59,99, mağaza listesinde görünmez, kumbara penceresinde satılır).
  Sayılar `Balance.PiggyMin / PiggyMax / PiggyPerGem`.

**Servisler arayüzlerin arkasında** (`Core/Services.cs`): reklam ağı `IAdBackend`, mağaza `IStoreBackend`, analitik
`IAnalyticsBackend`. Oyun yalnızca bu arayüzlerle konuşur. Gerçek SDK bağlamak = o arayüzü uygulayan bir sınıf yazıp
`Services.Ads` / `Services.Store` / `Services.Analytics` alanına atamak; oyunun başka hiçbir yeri değişmez.
Analitik hâlâ deneme sürümü (hafızada sayar). **Reklam ve mağaza bağlandı:** telefonda `Core/AdMobAds.cs` (Google AdMob)
ve `Core/IapStore.cs` (Unity IAP 5: App Store / Google Play) çalışır; bilgisayarda ve editörde eski test reklam kartı ve
test modunda bedava veren mağaza kalır.

**Satın alma (`Core/IapStore.cs`, paket `com.unity.purchasing` 5.4.3):** telefonda oyun açılırken `Services.Store` yerine geçer,
mağazaya bağlanır ve `Balance.Packs` içinde fiyatı olan her paketi ürün olarak ister (`once` olanlar tüketilmeyen, diğerleri
tüketilen; fiyatsız merdiven adımları ürün değildir). Ürün kimliği App Store Connect'te `com.nexvory.farmora.<paket id>`
(ör. `com.nexvory.farmora.gems1`), Google Play'de yalnızca paket kimliğidir (`gems1`). Mağazanın gösterdiği yerel fiyat
butonlarda görünür. Satın alma mağaza "ödendi" deyince verilir, kayıt yazılır ve ancak ondan sonra mağazaya "tamam" denir:
oyun ortada kapanırsa ya da ebeveyn onayı (Ask to Buy) sonradan gelirse ürün sonraki açılışta verilir. Oyuncu iptal ederse
bir şey yazılmaz; hata, onay bekleme ve mağazaya ulaşılamama için ayrı mesaj çıkar (`Hud.StoreFailed`). "Satın alımları
geri yükle" iOS'ta önce App Store ile eşitler, sonra hesabın tüketilmeyen ürünlerini geri verir.

**İzleme izni (iOS, `Core/Tracking.cs` + `Assets/Plugins/iOS/FarmTracking.mm`):** Google'ın izin penceresinden sonra, ilk
reklam yüklenmeden önce Apple'ın "uygulamalar arası izleme" sorusu bir kez sorulur (cevap ne olursa olsun reklam gösterilir).
Metni `BuildTools.ConfigureAds` Info.plist'e yazar; framework'ü iOS build sonrası `BuildTools.IosPlist` bağlar.

**AdMob (`Core/AdMobAds.cs`, paket `com.google.ads.mobile` 11.5.0, OpenUPM'den):** `services.json` içinde `ads.live` açıksa
telefonda oyun açılırken `Services.Ads` yerine geçer. Önce Google'ın izin penceresi (UMP) gereken ülkelerde gösterilir,
sonra bir ödüllü ve bir geçiş reklamı yüklenip hazır tutulur; gösterilen reklamın yerine yenisi yüklenir, yüklenemezse
30 / 45 saniye sonra tekrar denenir. Reklam oynarken oyunun sesi kapanır. **`ads.testUnits` açıkken senin kimliklerin
yerine Google'ın örnek reklam birimleri gösterilir ("Test Ad" yazar):** geliştirme sırasında kendi gerçek reklamına
basmak hesabı kapattırır. Mağazaya çıkarken `testUnits: false` yapılır (ya da telefonlar AdMob'da deneme cihazı olarak
kaydedilir). Uygulama kimlikleri (`~` içerenler) build sırasında `BuildTools.ConfigureAds` ile eklentinin ayarına yazılır
(Android manifest'i ve iOS Info.plist'i oradan dolar). Android bağımlılıkları `Assets/Plugins/Android/*.gradle`
şablonlarına işlenir; **iOS'ta CocoaPods çalışır, Xcode'da `Unity-iPhone.xcworkspace` açılır (`.xcodeproj` değil).**

**Anahtarlar ve bağlantılar kodda değil** `Assets/Resources/services.json` içindedir (git'e girmez; yeni bir kopyada `services.example.json` oraya kopyalanıp doldurulur, gerçeğinin yedeği `~/Keys/FarmoraIslands/` içinde): `testMode`, reklam kimlikleri
(Android / iOS; ödüllü ve ara), analitik anahtarı, gizlilik ve koşullar bağlantıları, destek e-postası. Bağlantılar
doldurulunca Ayarlar'da butonları kendiliğinden çıkar.

**Analitik olayları** (`Core/Analytics.cs`, adlar `Ev` sınıfında): session_start / session_end, tutorial_step /
tutorial_completed, player_level_up, island_unlocked, factory_unlocked, upgrade_purchased, worker_unlocked,
coin_purchase, order_delivered, quest_completed, rewarded_ad_watched, interstitial_shown, purchase_completed ve dakikada
bir özet (economy_minute: biçilen, satılan, kazanılan, üretilen).

### Yayın kontrol listesi

Hazır olanlar: ses / müzik ayarı, İngilizce, titreşim, yerel bildirimler, puanlama isteği. Hesap gerektirdiği için
bekleyenler:

1. **Reklam (AdMob: ödüllü + geçiş) ve izin ekranı (Google UMP): bağlandı.** Kalanlar: mağazaya çıkarken
   `services.json` içinde `ads.testUnits: false`; AdMob'da "Gizlilik ve mesajlaşma" bölümünden izin mesajını (GDPR)
   oluşturup yayınla; uygulama mağazada yayınlanınca AdMob'da mağaza kaydına bağla ve `app-ads.txt` dosyasını koy.
2. **Satın alma (Unity IAP 5): bağlandı.** Kalanlar: App Store Connect'te Ücretli Uygulamalar sözleşmesini, banka ve
   vergi bilgilerini tamamla; aşağıdaki ürünleri aç ve ilk sürümle birlikte incelemeye gönder. Play Console'da aynı
   ürünleri paket kimliğiyle aç. Denemek için App Store Connect'te bir Sandbox hesabı aç (TestFlight'ta satın almalar
   zaten ücretsizdir).
3. **Analitik ve çökme raporu (Firebase Analytics + Crashlytics):** Firebase projesi aç, `google-services.json` ve
   `GoogleService-Info.plist` dosyalarını projeye koy, Firebase paketlerini ekle, `IAnalyticsBackend` sınıfını yaz.
   **Bulut kaydı (Play Games / iCloud)** da hesap ayarı ister; `Save.cs` tek bir JSON metni tuttuğu için eklemesi kolaydır.
4. **Gizlilik politikası ve destek sayfası: yayında.** Kaynakları `Store/Legal/` (Türkçe + İngilizce), yayın yeri GitHub'da
   `musa-ok/farmora-legal` reposu (GitHub Pages): destek https://musa-ok.github.io/farmora-legal/ , gizlilik
   https://musa-ok.github.io/farmora-legal/privacy.html . Değiştirince dosyaları o repoya kopyalayıp push et.
   `services.json`'da gizlilik linki ve destek e-postası (nexvorygames@gmail.com) dolu; Ayarlar'da butonları çıkar.
5. **`services.json`: `"testMode": false` ve `ads.testUnits: false` yapıldı** (gerçek reklam). Kendi telefonunu AdMob'da
   deneme cihazı olarak kaydet: kendi gerçek reklamına basmak hesabı kapattırır. Ayarlar'daki para veren TEST butonu
   kaldırıldı. `appStoreId` (App Store Connect > Uygulama Bilgileri > Apple Kimliği) girilince Ayarlar'da "Puan ver" çıkar.
6. Android için keystore oluştur ve seç; iOS için Xcode'da Archive al.
7. Gerçek cihazlarda dene: düşük seviye bir Android telefon, bir iPhone, bir tablet.

**App Store Connect ürünleri** (Tüketilmeyen = Non-Consumable, Tüketilen = Consumable; fiyat Türkiye fiyatıdır):

| Ürün kimliği | Tür | Fiyat |
| --- | --- | --- |
| `com.nexvory.farmora.starter` | Tüketilmeyen | ₺99,99 |
| `com.nexvory.farmora.starter_offer` | Tüketilmeyen | ₺49,99 |
| `com.nexvory.farmora.noads` | Tüketilmeyen | ₺349,99 |
| `com.nexvory.farmora.unicorn` | Tüketilmeyen | ₺199,99 |
| `com.nexvory.farmora.car` | Tüketilmeyen | ₺249,99 |
| `com.nexvory.farmora.season` | Tüketilen | ₺249,99 (oyun artık Play'deki `farmpass` aboneliğini satar; App Store'da abonelik yok) |
| `com.nexvory.farmora.gems1` / `gems2` / `gems3` / `gems4` | Tüketilen | ₺59,99 / ₺249,99 / ₺499,99 / ₺899,99 |
| `com.nexvory.farmora.coins1` / `coins2` | Tüketilen | ₺39,99 / ₺179,99 |
| `com.nexvory.farmora.piggy` | Tüketilen | ₺119,99 |
| `com.nexvory.farmora.bundle1` / `bundle2` / `bundle3` | Tüketilen | ₺149,99 / ₺379,99 / ₺799,99 |
| `com.nexvory.farmora.ticket1` / `ticket5` / `ticket25` / `ticket100` | Tüketilen | ₺19,99 / ₺79,99 / ₺324,99 / ₺999,99 |
| `com.nexvory.farmora.deal_harvest` / `one6` | Tüketilen | ₺94,99 / ₺94,99 |
| `com.nexvory.farmora.ladder2` / `ladder3` / `ladder5` / `ladder6` / `ladder_all` | Tüketilen | ₺79,99 / ₺149,99 / ₺149,99 / ₺249,99 / ₺299,99 |
| `com.nexvory.farmora.king` / `endless0` / `endless1` | Tüketilen | ₺47,99 / ₺149,99 / ₺144,99 |

(Tablodaki her `/` ayrı bir üründür, kimliğin başına `com.nexvory.farmora.` gelir.) Bir ürün App Store Connect'te yoksa
yalnızca o ürünün butonu "Mağazaya bağlanılamadı" der; diğerleri çalışır.

**Fiyatların birbirine oranı** (`Balance.cs` içindeki notta da yazıyor): 1 zümrüt en küçük pakette ₺0,30, en büyükte
₺0,18. Dolu kumbara ₺59,99'a 500 zümrüttür (zümrüt başı ₺0,12, oyundaki en iyi fiyat); en azında (150) açılırsa paketlerden pahalıdır.
Zümrütle alınanlar: kostüm 30, iş kıyafeti 20, araçlar 25 / 50 / 90 / 150.

Denge ayarlarının hepsi `Assets/Scripts/Data/Balance.cs` içindedir; arazi ve tarla fiyatları `World.Map.cs`.

## Ses, ayarlar ve performans

- **Müzik:** arka plan müziği de koddan üretilir (dört akor üstünde yumuşak bir zemin, bas ve pentatonik melodi,
  yaklaşık 21 saniyelik döngü). Açılışı yavaşlatmamak için her karede bir dilimi hesaplanır.
- **Ayarlar:** Müzik, Ses, Titreşim ve Bildirim aç/kapat (ayrı ayrı), Dil (Türkçe / İngilizce), Satın Alımlar,
  İlerlemeyi Sıfırla (ayrı bir onay penceresi açar: "Vazgeç" / "Sil"); altta "Puan ver" ve varsa gizlilik / koşullar /
  destek bağlantıları.
- **Titreşim (`Core/Haptics.cs`):** satın alma, seviye atlama, sipariş teslimi, balık, ağaç ve buton basışlarında kısa
  bir tık. iOS'ta Taptic Engine (`Assets/Plugins/iOS/FarmHaptic.mm`), Android'de titreşim servisi kullanılır.
- **Bildirimler (`Core/Notify.cs`, yerel; sunucu yok):** oyun arka plana alınınca iki hatırlatma kurulur, oyuna
  dönünce silinir: çalışanların kazancı dolduğunda (çevrimdışı süre bitince) ve arı bahçesindeki kovanların hepsi
  dolduğunda; liman açıksa yeni gemi geldiğinde, maden varsa madenler dolduğunda da. İzin ilk açılışta değil, ilk çalışan tutulunca / ilk kovan ya da
  liman alınınca bir kez sorulur.
  Paket: `com.unity.mobile.notifications`.
- **Puanlama (`Core/Rating.cs`):** 6., 12. ve 20. seviyelerde (her biri bir kez) puan istenir; mağaza sayfası bir kez
  açıldıysa bir daha sorulmaz, test modunda hiç sorulmaz. iOS'ta Apple'ın kendi puanlama penceresi (`SKStoreReviewController`) çağrılır;
  Android'de küçük bir pencere Play Store sayfasını açar (Google'ın uygulama içi penceresi için Play Core
  kütüphanesi gerekir, sonra eklenebilir). iOS'taki "Puan ver" butonu için `services.json` içine `appStoreId` girilir.
- **Sıralama (`Core/Leaderboard.cs`, yalnızca iOS, Game Center):** oyuncunun seviyesi `farmora_level` kimlikli lider
  tablosuna gönderilir (oturumdaki ilk seviye atlamada Game Center'a girilir, sonra her seviyede). Ayarlar'daki mavi
  "Sıralama" butonu tabloyu açar. Tablo App Store Connect'te açılır (Game Center → Leaderboards, aynı kimlikle); Xcode
  projesine Game Center yetkisini `BuildTools.IosPlist` ekler.
- **Geri bildirim:** satışta altınlar oyuncudan altın sayacına uçar, XP çubuğu kayarak dolar, sandık / görev / satın
  alma için ayrı sesler vardır, oyuncu biçerken yaprak saçılır.
- **Nesne havuzu (`Gfx/Pool.cs`):** sırttaki yığın, raflar ve yuvalar, ambar yığını ve traktör balyaları artık nesne
  yaratıp yok etmez; modeller havuzdan alınıp geri bırakılır. Tween nesneleri de yeniden kullanılır
  (`Tw`), taşınan ürün listesi karede en fazla bir kez yeniden çizilir. Listede en çok 5 çeşit görünür (6 çeşit varsa hepsi); fazlası için altta mavi "+N" butonu çıkar. Butona basınca liste açılır, sağdaki tuşların (kıyafet, sepet, araç) üstünde biter ve sığmıyorsa parmakla kaydırılır; ok butonuna tekrar basınca kapanır (`Hud.DrawInventory`, `Inv*` sabitleri).
- **Ölçüm:** `FARM_QUICK=14` bütün çiftlik çalışırken 30 saniyelik kesintisiz satışta kare süresini ve bellek
  ayırmayı ölçer. Mac'te (editör, batch): kare 2,47 → 2,19 ms, en kötü kare 7,3 → 5,0 ms, kare başına ayrılan bellek
  15,1 → 12,5 KB; 30 saniyede 13.926 model yaratılmak yerine havuzdan alındı. Bunlar telefon ölçümü değildir.
- **İkonlar:** ikonlar açılışta 3B modellerden çizilir. Bazı telefonlarda ilk çizim boş çıkabildiği için çizim
  düz bir hedefe kopyalanıp okunur ve oyun 3., 40. ve 200. karede ikonların boş olup olmadığına bakar; boşsa aynı
  dokulara yeniden çizer (ekrandaki bütün ikonlar kendiliğinden düzelir).
- **Ekran oranları:** `FARM_SIZE=GxY FARM_QUICK=15` arayüzü istenen boyutta çizer; 16:9, 20:9 ve 3:4 (tablet) için
  en uzun pencereler dahil taşma yok.

## Kayıt (güncellemede ilerleme silinmez)

İlerleme `PlayerPrefs` içinde tek bir anahtarda (`farmland_save`) JSON olarak durur. Kurallar (`Save.cs`):

- **Anahtar bir daha değişmez.** Eskiden her büyük değişiklikte anahtar değiştirildiği için ilerleme sıfırlanıyordu.
- Yeni eklenen alanlar eski kayıtta yoksa varsayılan değerini alır; bir şey yapmak gerekmez.
- Kayıtlı bir değerin **anlamı** değişirse `Save.Version` bir artırılır ve `Save.Migrate()` içine dönüşüm yazılır
  (örnek: sürüm 1 → 2, kumbaradaki zümrüt altına çevrildi; sürüm 6 → 7, kaldırılan pamuk tarlası, eski ananas
  tarlası ve arazisi, arıcı ve fazla çevrimdışı seviyeleri altın olarak geri ödendi, biber işçisi ananas işçisi oldu).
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
- **Android:** yükleme anahtarı projenin dışında, `~/Keys/FarmoraIslands/` içinde (`upload.keystore` ve şifresini
  tutan `signing.txt`); `BuildTools.ConfigureSigning` her Android build'inde onu kullanır, dosya yoksa debug anahtarıyla
  imzalar (Play kabul etmez). **Bu iki dosyanın yedeğini al** (USB / şifreli bulut): Play App Signing açık olduğu için
  kaybolursa Google destekten yeni yükleme anahtarı istenebilir ama uğraştırır.
- **iOS:** `Builds/iOS/Unity-iPhone.xcodeproj` > Signing & Capabilities'te Team seç, Archive al.
- **İkon:** `Assets/Icon/AppIcon.png` (koddan üretildi, istersen değiştir).

## Kod haritası

```
Assets/Scripts/
  Data/   Balance (bütün fiyat, süre, kapasite, seviye ve paket tabloları), Item (ürün listesi)
  Core/   Game (kurulum, ekonomi), CameraRig, GameEvents (olay panosu), Services (reklam / mağaza / analitik
          arayüzleri ve ayarları), Analytics, Progress (seviye / XP), Upgrades
          (yükseltme ağacı), Stats (sayaçlar), Orders (siparişler), Quests (günlük görevler, başarımlar), Tutorial (öğretici), Boosts, Chests, Collection,
          Save, Offline, Ads, Store, Daily,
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
