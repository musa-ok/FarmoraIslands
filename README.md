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
- **Sezon bileti (soldaki yıldız butonu):** bir sezon 28 gün sürer; kazanılan her XP aynı zamanda sezon puanıdır, her
  250 puan bir kademe açar (20 kademe). Her kademenin ücretsiz ödülü ve bilet sahipleri için ikinci bir ödülü vardır
  (altın, zümrüt, güçlendirme, sandık). **Sezon Bileti ₺149,99**, her sezon yeniden alınır. Sezon bitince puanlar
  sıfırlanır. Ayrıca her hafta bir **haftanın ürünü** %50 pahalıya satılır. Kod: `Core/Season.cs`, `Hud.Season.cs`.
- **Yeniden doğuş (Ayarlar'da):** 30. seviyeden itibaren çiftlik baştan başlatılabilir: altınlar, araziler, çalışanlar
  ve yükseltmeler sıfırlanır; zümrütler, evcil hayvanlar, kostümler, araçlar, koleksiyon ve satın alınanlar kalır.
  Karşılığında her şey kalıcı olarak %10 pahalıya satılır (en çok 10 kez, +%100) ve 50 zümrüt verilir.
  Kod: `Core/Prestige.cs`.
- **Yeni oyuncu teklifi:** ilk açılıştan sonraki 48 saat boyunca başlangıç paketi yarı fiyatına (₺24,99) sunulur;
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
  kendine üretir ve deposu dolunca durur. **3 seviye:** zümrüt madeni saatte 1 / 2 / 3 zümrüt üretir, deposu 2 / 4 / 6;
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
- **Ambar:** 9 seviye, kapasite 60'tan 5000'e çıkar; her yükseltmede ahır ve ambar binası da değişir (taş temel, yüksek duvar, kiremit çatı, fener,
  bayraklar, altın süsler).
- **Buğday zinciri (buğday → un → hamur → ekmek):** buğday çiftliği ayrı satın alınır; panelden satın alınca ada
  güneye büyür ve tarlaya 2 sıra eklenir, traktör ve silo yükseltilir. Buğday yalnızca traktörle biçilir ve markette
  satılmaz. Silodan alınan buğday **değirmene** götürülür (3 buğday → 1 un); un **fırına** götürülür, fırın unu önce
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
    yerine 90 saniye sonra yenisi gelir; reklamla hemen gelir. Buğday da sipariş edilebilir (tanesi 12 altın).
  - **Günlük görevler:** her gün üç görev (hasat, satış, kazanç, üretim, balık, meyve, sipariş, satın alma);
    hedefler çiftliğin büyüklüğüne göre ölçeklenir. Her biri altın + 2 zümrüt + 50 XP, üçü bitince 10 zümrüt.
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

## Gelir (reklam ve satın alma)

- **İnternet şartı (`Core/Net.cs`, `Hud.NoNet.cs`):** oyun internet bağlantısı olmadan oynanmaz (gelir reklamdan
  geldiği için). Bağlantı yokken ekranı "İnternet bağlantısı yok" bildirimi kaplar, hiçbir şeye dokunulamaz;
  bağlantı gelince kendiliğinden kalkar ("Tekrar dene" butonu da var). **"Reklamsız + Çevrimdışı" paketi (₺199,99;
  eski "Reklamları Kaldır")** hem reklamları kapatır hem de internetsiz oynamaya izin verir.

- **Ödüllü reklamlar (hep oyuncunun seçimi):** çark çevirme, günlük ödülü ikiye katlama, 3 dakikalık 2x altın, bedava
  zümrüt, yeni sipariş, tahta sandık, oyun kapalıyken kazancı ikiye katlama. Reklam yoksa buton "Şu an reklam yok" der.
- **Ara reklamlar yalnızca doğal molalarda:** tam ekran bir pencere kapatılınca, satış bitince (çanta boşalınca),
  yeni arazi açılınca. Oyun ortasında, öğreticinin ilk dört dersinde, bir satın almadan sonraki 30 saniyede ve son
  reklamdan sonraki 150 saniyelik oyun süresi dolmadan **gösterilmez**; "Reklamları Kaldır" alınınca tamamen kapanır.
  Eski "belli süre oynayınca kendiliğinden gir" davranışı kapalı; `Balance.AdTimedFallback` 0'dan büyük bir saniye
  yapılırsa (ör. 150) 3 saniyelik uyarıyla geri gelir.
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
Şu an yerlerinde deneme sürümleri var (test reklam kartı, test modunda bedava veren mağaza, hafızada sayan analitik).

**Anahtarlar ve bağlantılar kodda değil** `Assets/Resources/services.json` içindedir: `testMode`, reklam kimlikleri
(Android / iOS; ödüllü ve ara), analitik anahtarı, gizlilik ve koşullar bağlantıları, destek e-postası. Bağlantılar
doldurulunca Ayarlar'da butonları kendiliğinden çıkar.

**Analitik olayları** (`Core/Analytics.cs`, adlar `Ev` sınıfında): session_start / session_end, tutorial_step /
tutorial_completed, player_level_up, island_unlocked, factory_unlocked, upgrade_purchased, worker_unlocked,
coin_purchase, order_delivered, quest_completed, rewarded_ad_watched, interstitial_shown, purchase_completed ve dakikada
bir özet (economy_minute: biçilen, satılan, kazanılan, üretilen).

### Yayın kontrol listesi

Hazır olanlar: ses / müzik ayarı, İngilizce, titreşim, yerel bildirimler, puanlama isteği. Hesap gerektirdiği için
bekleyenler:

1. **Reklam (AdMob: ödüllü + geçiş) ve izin ekranı (Google UMP):** AdMob hesabında Android ve iOS için birer uygulama
   aç; uygulama kimliklerini ve dört reklam birimi kimliğini `services.json`'a gir, Google Mobile Ads paketini ekle,
   `IAdBackend` sınıfını yaz. UMP (GDPR / KVKK izni) aynı paketle gelir; reklamdan önce onun penceresi gösterilir.
2. **Satın alma (Google Play Billing / App Store):** Unity IAP paketini ekle, `IStoreBackend` sınıfını yaz; App Store
   Connect ve Play Console'da `Balance.Packs` içindeki kimliklerle ürünleri aç (`noads` tüketilmeyen, diğerleri
   tüketilen).
3. **Analitik ve çökme raporu (Firebase Analytics + Crashlytics):** Firebase projesi aç, `google-services.json` ve
   `GoogleService-Info.plist` dosyalarını projeye koy, Firebase paketlerini ekle, `IAnalyticsBackend` sınıfını yaz.
   **Bulut kaydı (Play Games / iCloud)** da hesap ayarı ister; `Save.cs` tek bir JSON metni tuttuğu için eklemesi kolaydır.
4. **Gizlilik politikası ve koşullar** bağlantılarını ve destek e-postasını `services.json`'a gir (iki mağaza da
   gizlilik politikası ister; reklam varsa iOS'ta izleme izni metni de gerekir).
5. **`services.json` içinde `"testMode": false` yap.** Açıkken satın almalar bedava verilir, reklamlar test kartıdır ve
   Ayarlar'da TEST butonu çıkar. Build alırken açıksa konsola uyarı yazılır.
6. Android için keystore oluştur ve seç; iOS için Xcode'da Archive al.
7. Gerçek cihazlarda dene: düşük seviye bir Android telefon, bir iPhone, bir tablet.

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
  açıldıysa bir daha sorulmaz, test modunda hiç sorulmaz. iOS'ta Apple'ın kendi puanlama penceresi çağrılır;
  Android'de küçük bir pencere Play Store sayfasını açar (Google'ın uygulama içi penceresi için Play Core
  kütüphanesi gerekir, sonra eklenebilir). iOS'taki "Puan ver" butonu için `services.json` içine `appStoreId` girilir.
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
- **Android:** Player Settings > Publishing Settings'te bir keystore oluşturup seç
  (imzasız AAB Play Console'a yüklenmez).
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
