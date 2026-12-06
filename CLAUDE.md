# CLAUDE.md — Meyve Kavanozu (çalışma adı)

Bu dosya Claude Code için proje kılavuzudur. Her oturumun başında oku. Bir karar değişirse bu dosyayı da güncelle.

## Proje
- Yazılım Mühendisliği bitirme projesi. Tek geliştirici + Claude Code. Teslim: 15 Ocak 2027.
- Tür: Suika tarzı, fizik tabanlı meyve birleştirme bulmacası + **hareket sensörüyle kavanoz sallama** gücü (projenin ana katkısı).
- Motor: Unity 6.3 LTS, 2D (URP), C#, yeni Input System.
- Platform: Android (öncelik), iOS (sonra, Mac'te derlenecek). Sadece **dikey (Portrait)** ekran, otomatik döndürme KAPALI (telefon eğilince ekran dönmemeli).
- Hedef: orta seviye Android telefonda 60 FPS.
- Hedef: oyunu Google Play Store ve Apple App Store'da yayınlamak. Bu yüzden tüm varlık ve paketler ticari kullanıma uygun lisanslı olmalı.

## Oyun tasarımı

### Temel döngü
1. Oyuncu ekrana dokunup parmağını yatay sürükleyerek meyveyi kavanozun üstünde hizalar (kesikli nişan çizgisi görünür); parmağını kaldırınca meyve düşer. İki bırakma arasında 0.5 sn bekleme.
2. Aynı seviyedeki iki meyve değince ortalarında bir üst seviye meyve oluşur (pop + parçacık + ses). İki karpuz birleşince ikisi de patlar ve büyük bonus verir.
3. Bir meyve kırmızı çizginin üstünde 2 sn kesintisiz kalırsa oyun biter. Yeni bırakılan meyve ilk 1 sn sayılmaz.
4. Skor: oluşan seviyeye göre üçgensel sayı (1, 3, 6, 10, 15 ...). Kalıcı en iyi skor tutulur.

### Meyve zinciri (`FruitDefinition` ScriptableObject'leri)
| Sv | Meyve     | Not                          |
|----|-----------|------------------------------|
| 0  | Kiraz     | rastgele düşebilir           |
| 1  | Çilek     | rastgele düşebilir           |
| 2  | Üzüm      | rastgele düşebilir           |
| 3  | Portakal  | rastgele düşebilir           |
| 4  | Elma      | rastgele düşebilen en büyük  |
| 5  | Armut     |                              |
| 6  | Şeftali   |                              |
| 7  | Hindistan cevizi |                       |
| 8  | Ananas    |                              |
| 9  | Kavun     |                              |
| 10 | Karpuz    | son seviye                   |

Yarıçaplar seviyeyle büyür; karpuz kavanoz genişliğinin yaklaşık %45'i. Tüm sayılar `GameConfig`'ten ayarlanır.

### Görev sistemi (sağ sütun)
- Aynı anda 3 aktif görev kartı. Görev türleri:
  - `MergeLevel` — "2 kez ananas birleştir" (belirli seviyede N birleştirme)
  - `CreateFruit` — "Bir kavun oluştur"
  - `Combo` — "1,5 sn içinde 3 birleştirme yap"
  - `ReachScore` — "500 puana ulaş"
  - `DropCount` — "15 meyve bırak"
- Görev tamamlanınca: kart parlar → SALLA butonuna doğru uçar → **+1 sallama hakkı** (en fazla 3) → yerine yeni görev kayarak gelir. Görevler oyun ilerledikçe zorlaşır.
- Tanımlar `QuestDefinition` ScriptableObject. İlerleme oyun olaylarını (`OnMerge`, `OnDrop`, `OnScoreChanged`) dinleyerek güncellenir.

### Sallama modu (ana özellik)
Oyuncunun hakkı varken SALLA butonuna basmasıyla başlar, `GameConfig.shake.duration` (varsayılan 5 sn) sürer. Tüm sallama/sensör ayarları `GameConfig.shake` (`ShakeSettings`) içinde; çalışma anında `SensorHub.Settings` kopyası kullanılır.

- **Eğim → yerçekimi:** `GravitySensor` okunur (yoksa alçak geçiren filtreden geçirilmiş `Accelerometer`). Ekran düzlemindeki (x, y) bileşeni normalize edilip `Physics2D.gravity` yönü yapılır; büyüklük normal yerçekimiyle aynı kalır. Yön yumuşatılarak (Lerp) değişir. Telefon masada düz yatıyorsa (|(x,y)| < 0.3 g) önceki yön korunur.
- **Sarsma → itki:** `LinearAccelerationSensor` okunur (yoksa yüksek geçiren filtreden geçirilmiş `Accelerometer`). Büyüklük eşiği (1.2 g) aşınca tüm meyvelere impuls + küçük rastgele bileşen uygulanır. Yön varsayılan olarak **eylemsizlik**: telefonun ivmesinin tersi (`invertImpulse` ile çevrilebilir; Android'de varsayılan iyi bulundu). İki itki arası 0.15 sn. Eşik, ayarlardaki hassasiyetle değişir.
- **Sensör yaşam döngüsü:** sensörler hak > 0 iken önceden açılır (filtreler ısınsın), hak 0'a düşünce ve uygulama arka plana geçince kapanır (`SensorHub`).
- **Elde tutulan meyve** (henüz bırakılmamış, `simulated=false`) sallamadan etkilenmez; havada düşen meyve normal simüle edilir.
- **Jiroskop (isteğe bağlı):** açısal hıza göre meyvelere hafif tork. Ana mekanik ivmeölçer tabanlıdır.
- Mod sürerken:
  - meyve bırakma kapalı, oyun sonu kontrolü durur;
  - kavanozun üstünde **kapak collider'ı** açılır (meyveler dışarı uçamaz);
  - meyve hızına üst sınır konur (duvarlardan geçmesin);
  - ekran kenarında renkli vinyet + geri sayım halkası, hafif kamera sarsıntısı. (Titreşim tasarımdan çıkarıldı — Faz 2 kararı.)
- Bitiş: yerçekimi 0.5 sn içinde normale döner, kapak kalkar, 1.5 sn tolerans sonra oyun sonu kontrolü yeniden başlar.
- Birleştirme kuralları sallama sırasında da aynen çalışır. Aynı çiftin iki kez birleşmesini InstanceID karşılaştırmasıyla önle.
- **Editor'da test:** `ISensorProvider` arayüzü + iki uygulama:
  - `DeviceSensorProvider` — gerçek sensörler;
  - `SimulatedSensorProvider` — ok tuşları/WASD = eğim, Space = sarsma, Q/E = jiroskop, F = masada düz.
  Editor'da otomatik olarak simülasyon kullanılır; böylece telefonsuz Play mode'da test edilebilir.
- Input System'de sensörler varsayılan olarak KAPALIDIR: `InputSystem.EnableDevice(...)` ile aç, `.current == null` durumunu ele al. Sensör yoksa yedek: ekranda hızlı kaydırma (swipe) hareketi sarsma itkisi üretir.

## Görsel stil ve arayüz
Hedef his: şeker gibi parlak, canlı, tombul ve zıplayan — profesyonel casual mobil oyun. **Hiçbir oyunun görseli, adı veya logosu kopyalanmaz.** "Suika" ve "Candy Crush" adları oyunun içinde ve mağaza sayfasında geçmez.

- **Meyveler:** proje sahibinin kendi kawaii meyve seti (`Art/Fruits/`, 512 px PNG; düz dolgu, tek gölge tonu, koyu kahverengi kontur, ifadeli yüzler). Tam daire değiller; **gövde konturu collider çemberine oturur** (`FruitDefinition.bodyRadius`, `Tools > Build > Fruit Art` görselden ölçer), sap/yaprak dışarı taşabilir. Orijinaller `Tools/ArtGen/source/fruits` (değiştirilmez); küçük meyvelerde (kiraz, çilek, üzüm, portakal, elma) çizgiler oyundaki boyuta göre kalınlaştırılır, kiraza armudun gözü konur (`artgen.py fruits`). Meyve sırası (sap/yaprak dahil) düz dolgu + kahverengi kontur stilinin referansıdır; diğer tüm görseller buna uyar.
- **Kavanoz:** açık mavi yarı saydam cam (9-slice), sağ duvar/tabanda gölge tonu, sol duvarda parlama, ağız halkası, meyvelerin önünde soluk cam parlaması, altta gölge; sallamada mercan renkli kapak inip zıplayarak gelir. **Kırmızı çizgi:** tam karolu yuvarlak kesikler. **Arka plan:** krem → şeftali → pembe gradyan + süzülen pastel bokeh, sallamada eğime göre paralaks.
- **Efektler:** birleşmede meyve suyu damlaları + sıçrama lekesi (meyve rengi), şok dalgası, parıltı, squash & stretch, uçan "+puan" (beyaz, kahverengi kontur); ananas ve üstünde güçlü efekt; karpuz patlamasında konfeti + parlama + kamera sarsıntısı. Sallamada şeker renkli vinyet (renk döngüsü), itki yönündeki kenarda parlama, hız çizgileri, duvar parıltısı. Açık zeminde beyaz efekt seçilmez: sıcak/doygun renk kullan.
- **UI kiti:** ArtGen ile üretilen B varyantı ("Düz": meyvelerle aynı kural — düz dolgu + tek gölge tonu + koyu kahverengi kontur, küçük parlama noktası; Kenney kullanılmadı). `python artgen.py ui` → `Art/UI` (9-slice buton/panel/kart/kurdele/çubuk, ikonlar, logo; 2x doku, ppu 200), renkler `style.toml [ui]`. Butonlar basınca küçülüp zıplar (`ButtonFeedback`).
- **Font:** **Baloo 2 ExtraBold** (OFL; Fredoka ve Lilita One'da ğ ş İ Ğ Ş eksikti). TMP font asset'i **statik** atlas (`UiArtInstaller.Charset`: ASCII + Türkçe + birkaç işaret; yeni karakter gerekirse oraya eklenip `Tools > Build > UI Art` çalıştırılır). Materyaller: `Baloo2 Outline` (kalın kontur + gölge), `Thin Outline`, `Plain`. Tüm yazılar bu fontta (LiberationSans kullanılmaz; yedek atlası kirlenmesin).
- **Animasyon:** LitMotion (MIT; PrimeTween lisansı MIT olmadığı için seçilmedi). Her ekran geçişi animasyonlu (scale-bounce, fade, slide). Skor sayarak artar. Birleşmede squash & stretch, meyve rengine göre meyve suyu parçacıkları, uçan "+puan" yazısı.
- **Ses:** Kenney ses paketleri (CC0) + Not Jam "ChillMenu" döngüsü (CC0). Birleşmede seviye yükseldikçe perde yükselir. Seçimi proje sahibi yapar.

### Ekranlar
1. **Boot/Splash:** logo animasyonu → ana menü.
2. **Ana menü:** zıplayan oyun logosu, nabız atan büyük OYNA butonu, en iyi skor, ayarlar; arka planda yavaşça süzülen meyveler.
3. **Oyun HUD'u (dikey):**
   - Üst bar: duraklat (sol), skor (orta, büyük), en iyi skor (küçük).
   - Sol ~%72: kavanoz.
   - Sağ ~%25 sütun: üstte "Sıradaki" balonu; ortada 3 görev kartı (ikon + kısa metin + ilerleme çubuğu); altta yuvarlak SALLA butonu (3 noktalı hak göstergesi; hak varken parlar ve nabız atar).
4. **Duraklatma:** arka plan karartılır/bulanıklaşır, panel zıplayarak gelir: Devam, Yeniden Başla, Ayarlar, Ana Menü. `Time.timeScale = 0`; UI animasyonları unscaled time kullanır.
5. **Ayarlar:** müzik, efekt sesi, eğim hassasiyeti (`SaveData.ShakeSensitivity`), "telefonu düz tut → kalibre et", **Lisanslar / Katkıda Bulunanlar** bölümü (içeriği `CREDITS.md`'den gelir; MIT lisans metinleri dahil, kaydırılabilir metin).
6. **Oyun sonu:** skor sayarak gelir, yeni rekorda konfeti, ulaşılan en büyük meyve, Tekrar Oyna / Ana Menü.
7. **İlk sallama öğreticisi:** ilk hak kazanıldığında kısa animasyonlu ipucu ("Telefonu eğ ve salla!").

- Canvas Scaler: Scale With Screen Size, referans 1080x1920, match 0.5. **Safe area** (çentik) desteği.
- Test çözünürlükleri: 1080x1920, 1080x2400 (20:9), 1170x2532.

## Mimari
- Klasörler: `Assets/_Project/{Scripts/{Core,Gameplay,Sensors,Quests,UI,Audio,Data,Editor}, Prefabs, Scenes, Data, Art, Audio, Fonts}`. Görsel üretim betikleri `Tools/ArtGen/` (Assets dışında).
- Sahneler: `Boot`, `MainMenu`, `Game`.
- `GameManager` durum makinesi: `Menu`, `Playing`, `Paused`, `ShakeMode`, `GameOver`. Sistemler C# event'leriyle haberleşir; gereksiz singleton yok.
- Veri: `FruitDefinition`, `FruitChain`, `QuestDefinition`, `GameConfig` (ayarlanabilir tüm sayılar burada).
- **Ses:** `AudioManager` (`Resources/AudioLibrary`'den kendini kurar, `DontDestroyOnLoad`) yalnızca `UiSignals` dinler. Klipler `Audio/SFX/<Sfx adı>_NN.ogg`, müzik `Audio/Music`; atama `Tools > Build > Audio` (var olan düzey/perde ayarlarını korur). Saf kurallar `Scripts/Audio/Rules` (dB, perde, `VoiceLimiter`). Mixer `Audio/Main.mixer` (parametreler `MusicVolume`, `SfxVolume`). İçe aktarma `AudioImportPostprocessor`.
- **Uygulama ikonu:** `artgen.py icon` (`style.toml [icon] selected = "E"`) → `Art/Icon`, `docs/store`; `Tools > Build > App Icons` PlayerSettings'e atar.
- **Lisanslar ekranı:** `CREDITS.md`'de `<!-- gizli -->` blokları ve tabloların "Not" sütunu oyunda gösterilmez.
- Havuzlar sahne açılışında doldurulur (`PoolPrewarm`); oyun sırasında nesne yaratma.
- Kayıt: en iyi skor ve ayarlar PlayerPrefs'te (`SaveData`: müzik/efekt sesi, eğim hassasiyeti, `TiltOffsetDeg` kalibrasyonu, `ShakeTutorialSeen`).
- Nesne havuzu: meyveler ve parçacıklar.
- Fizik: Rigidbody2D Interpolate; küçük meyvelerde Continuous collision; kavanoz duvarları kalın BoxCollider2D; PhysicsMaterial2D (hafif sürtünme, az zıplama).
- **Sahne ve prefab kurulumu Editor betikleriyle** yapılır (`Tools > Build ...` menüleri). `.unity` / `.prefab` YAML dosyaları elle düzenlenmez; sahneler her zaman yeniden üretilebilir olmalı.
- Testler (EditMode, `Assets/_Project/Tests/EditMode`, asmdef `MeyveKavanozu.Tests.EditMode`): birleştirme kuralları, skor hesabı, görev ilerlemesi, sensör filtresi matematiği. Oyun kuralları Unity bileşeni olmayan saf C# sınıflarda tutulur ki test edilebilsin: `Scripts/Gameplay/Rules` (birleşme, skor, oyun sonu, sallama hakkı), `Scripts/Quests/Rules` (görev üretimi/ilerlemesi/metinleri), `Scripts/Sensors/Math` (filtreler, eğim→yerçekimi, sarsma/swipe algılama).
- `Physics2D.gravity` globaldir: değiştiren kod (`ShakeController`) başlangıç değerini saklar ve `OnDisable`'da geri yükler.
- LitMotion ile bir nesneye bağlanan her animasyon `.AddTo(gameObject)` ile sahibine bağlanır (sahne yeniden yüklenince yok edilmiş nesneye yazmasın).
- **Debug paneli** (`SensorDebugPanel`, IMGUI): yalnızca `DEVELOPMENT_BUILD || UNITY_EDITOR`; Game sahnesinde kendini oluşturur; DBG düğmesi sol alt köşede (sol üstte duraklat butonu var). Kapladığı alan `DevOverlay` ile oyun girdisinden düşülür. Kaydedilen ayarlar yalnızca dev build'de PlayerPrefs'ten yüklenir.
- `Tools > Build > Android Dev APK` → `Builds/Android/MeyveKavanozu-dev.apk` (development, Build Settings'teki tüm sahneler). Kurulum Unity SDK'sındaki `adb` ile. Not: test telefonu (vivo) uygulama loglarını logcat'e düşürmüyor; dev build debuggable olduğundan PlayerPrefs `adb shell run-as <paket> cat shared_prefs/<paket>.v2.playerprefs.xml` ile okunabilir.
- Meyve görünümü tek yerden: `FruitView.Resolve` (sprite varsa onu, yoksa geçici renkli daire + numara). SpriteRenderer `Visual` alt nesnesinde; görsel ölçeği `FruitDefinition.SpriteScale` (= 0.5 / bodyRadius) ve squash & stretch yalnızca ona uygulanır, kök ölçeği (= collider) etkilenmez. UI ikonları `Image.useSpriteMesh = true` (sıkı paketli atlas'ta komşu meyve sızmasın).
- **Görsel üretim hattı (`Tools/ArtGen`, Python 3.13 + NumPy + Pillow, `.venv`):** tek ayar dosyası `style.toml`; `python artgen.py all` (jar, bg, fx, fruits) her şeyi yeniden üretir, `fruits-preview` önce/sonra tablosu verir. Jar/Background/FX klasörlerine `slices.json` (ppu, 9-slice kenarları, pivot) yazılır; `ArtImportPostprocessor` içe aktarma ayarlarını buradan ve klasöre göre otomatik verir (ayarlar elle değiştirilmez, kural değişince `GetVersion` artırılır).
- `Tools > Build > Fruit Art`: meyve sprite'larını `FruitDefinition`'lara atar, gövde yarıçapını görselden ölçer, meyve suyu rengini `GameSceneBuilder.FruitTable`'dan yazar, `Art/Fruits/Fruits.spriteatlasv2` atlas'ını kurar. `Game Scene` kurucusu da çağırır.
- Efektler: `MergeEffects` (MergeSystem.OnMerge) ve `ShakeImpulseEffects` (ShakeController.OnImpulse). Parçacıklar kodla kurulan paylaşılan `ParticleSystem`'lerde (`FxEmitter`, yalnızca `Emit()`), sprite darbeleri/yazılar `ObjectPool`'da. Kademe kuralı saf C#: `MergeFxRules`. Tüm sayılar `GameConfig.fx` (`EffectsSettings`) ve `GameConfig.background`.
- Sıralama (sortingOrder): arka plan −100…−96, kavanoz gölgesi −40, iç alan −10, leke −1, meyveler 0 (etiket 1), damlalar 4, cam ön yüz 5, cam parlaması/hız çizgileri 6, kırmızı çizgi 7, kapak 8, halka 9, parıltı 10, konfeti 11, parlama 12, uçan puan 20.
- **Sahne kurucuları:** `Tools > Build > Scenes (Boot, MainMenu, Game)` hepsini kurar (önce `UI Art` + `Credits Text`) ve Build Settings sırasını yazar; tek tek `Boot Scene`, `Main Menu Scene`, `Game Scene`. Ortak UI yardımcıları `UiKit` (güvenli alanlı canvas, kit butonları, panel + kurdele, kaydırıcı), ortak paneller `PanelBuilders` (Ayarlar + Lisanslar), Game arayüzü `GameUIBuilder` (onaylanan HUD maketi ölçüleri). `CreditsExporter` CREDITS.md → `Data/Credits.txt` (kurucularda ve her build öncesinde).
- **Arayüz yapısı:** paneller hep aktif bir "sahip" nesnede (`UiPanel` + ekran bileşeni), yalnızca içerik kökü açılıp kapanır; kapalı kökün altındaki bileşenlerde `Awake`'e güvenme (referansı ilk kullanımda al). UI animasyonları unscaled (`MotionScheduler.UpdateIgnoreTimeScale`). Sahne geçişi `SceneLoader.Load` (geçişi `SceneTransition` kendini tembel kurar). Duraklatma: `GameManager.Pause/Resume` (`PauseState` önceki durumu hatırlar), `Time.timeScale = 0`.
- **Ses kancaları:** `UiSignals` statik olayları (buton, panel, sahne geçişi, skor sayacı, yeni rekor, oyun sonu, görev, hak, sallama, öğretici). Oyun olaylarını `AudioHooks` aktarır; Faz 5 ses yöneticisi yalnızca `UiSignals`'ı dinler.
- **Kalibrasyon:** ayarlardaki "Kalibre et" ekran düzlemi yerçekimi açısının dikten sapmasını (±35°) `SaveData.TiltOffsetDeg`'e yazar; `ShakeController` eğimi `TiltCalibration.Apply` ile düzeltir. Game sahnesinde `SensorHub` (`SensorDemand.Calibration`), menüde panelin kendi sağlayıcısı.
- **Güvenli alan:** `SafeAreaFitter` (canvas'ın `SafeArea` çocuğu), `CameraFitter` üst inset'i hesaba katar. Ekran görüntüsü için Editor/dev'de `ScreenSafeArea.DebugInsets` (sahte çentik).
- `Tools > Build > Game Scene` Game sahnesini, `Fruit.prefab`'ı, geçici sprite'ları ve (yoksa) veri asset'lerini üretir; mevcut `GameConfig`'in üzerine yazmaz (meyve asset'lerinde yalnızca ad/renk/sprite Fruit Art ile güncellenir). **Play mode açıkken çalıştırma** (sahne kurulamaz); önce `editor status` ile `playMode: stopped` doğrula.
- Unity CLI notu: yeni bir `.cs` dosyası eklendikten sonra `CompilationPipeline` kaynak listesinde olduğunu doğrula; değilse dosyayı Assets dışına alıp yenile, geri koyup yenile (Faz 3'te yaşandı).

## Claude Code çalışma kuralları
1. Her fazı **plan modunda** başlat: önce planı göster, onayımı bekle.
2. Küçük adımlarla ilerle. Her değişiklikten sonra derle ve Console'da hata olmadığını doğrula (Unity CLI). Anlamlıysa Play mode'da dene; mümkünse ekran görüntüsü al ve bana göster.
3. Derleme hatası varken commit atma. Tamamlanan her adım için kısa Türkçe commit mesajı yaz.
4. Kod tanımlayıcıları İngilizce; yorumlar kısa ve Türkçe (savunmada anlatabilmem için).
5. Her faz sonunda `docs/DEVLOG.md`'ye Türkçe özet ekle: ne yapıldı, hangi teknik karar neden alındı, karşılaşılan sorunlar ve çözümleri. Bitirme raporu buradan yazılacak.
6. Yalnızca **CC0, MIT, OFL** ya da ticari kullanıma açıkça izin veren ücretsiz lisanslı varlık ve paket kullan. Her birini `CREDITS.md`'ye yaz (ad, kaynak URL, lisans). Ücretli varlık ekleme. Yeni paket eklemeden önce sor.
7. Varlık silmeden veya ProjectSettings'te kapsam dışı bir değişiklik yapmadan önce sor.
8. Görsel işlerde sonucu ekran görüntüsüyle göster; görsel kararlarda son söz benim.
9. Aşağıdaki yol haritasını güncel tut (biten fazları işaretle).
10. Her faz sonunda ve önemli bir adım tamamlandığında commit'leri GitHub'a (origin/main) push et.

## Yol haritası
- [x] **Faz 0 – Kurulum:** Unity CLI + Pipeline paketi, `unity status` doğrulaması, git + Unity .gitignore, klasör yapısı, Input System aktif, Portrait kilidi, Android hedefi, tween kütüphanesi, TextMeshPro, `CREDITS.md`, `docs/DEVLOG.md`, boş sahneler.
- [x] **Faz 1 – Çekirdek oynanış:** kavanoz, nişan + bırakma, birleştirme, skor, sıradaki meyve, oyun sonu; düz renkli geçici görseller; EditMode testleri.
- [x] **Faz 2 – Görevler + sallama modu:** görev sistemi, sensör sağlayıcıları (gerçek + simüle), sallama modu, kapak, yerçekimi geçişleri; **ilk Android cihaz testi** ve eşik ayarı.
- [x] **Faz 3 – Görsel üretim hattı:** ArtGen (Python), meyve seti + küçük meyvelerde çizgi kalınlaştırma, Fruit Art + atlas, kavanoz/kapak/kırmızı çizgi, arka plan + paralaks, birleşme efektleri, sallama vinyeti ve itki efekti.
- [x] **Faz 4 – Arayüz:** ana menü, HUD, duraklatma, ayarlar, oyun sonu, sahne geçişleri, safe area, sallama öğreticisi.
- [x] **Faz 5 – Ses ve cila:** müzik/SFX, uygulama ikonu, performans (Editor ölçümü), nesne havuzu, seçilen rötuşlar.
- [ ] **Faz 6 – Cihaz testi:** Android build, farklı cihazlarda sensör ayarı (iOS eksen işaretleri doğrulanacak), **telefonda 60 FPS, ses ve ikon kontrolü** (Faz 5'te cihaz bağlı değildi), hata düzeltme. Mağazaya ilk yüklemeden önce kalıcı paket adı (Android) ve Bundle ID (iOS) belirlenecek.
