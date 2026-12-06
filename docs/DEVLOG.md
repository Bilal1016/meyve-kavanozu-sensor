# Geliştirme Günlüğü (DEVLOG)

Bitirme raporu bu dosyadan yazılacak. Her faz sonunda: ne yapıldı, hangi karar neden alındı, sorunlar ve çözümleri.

---

## Faz 0 – Kurulum (1 Aralık 2026)

### Yapılanlar
- **Unity CLI** 1.0.0-beta.13 → **1.1.0** güncellendi. Unity hesabıyla giriş zaten yapılmıştı; Unity 6000.3.26f1 (6.3 LTS) + Android modülleri (SDK/NDK, OpenJDK) kurulu.
- **Pipeline paketi** (`com.unity.pipeline` 1.0.1) eklendi. `unity status` → `ready`; Claude Code artık açık Editor'u CLI üzerinden sürebiliyor (C# çalıştırma, Console okuma, derleme kontrolü).
- **git** deposu (`main`) + GitHub'ın resmi `Unity.gitignore`'u + proje eklemeleri (Python önbelleği, OS dosyaları). `.gitattributes` ile Unity YAML dosyaları metin, görsel/ses/fontlar ikili olarak işaretlendi. Uzak depo: `origin` → GitHub.
- **Klasör yapısı:** `Assets/_Project/{Scripts/{Core,Gameplay,Sensors,Quests,UI,Audio,Data,Editor}, Prefabs, Scenes, Data, Art, Audio, Fonts}` ve `Tools/ArtGen/`.
- **Assembly tanımları:** `MeyveKavanozu.Runtime` (oyun kodu) ve `MeyveKavanozu.Editor` (yalnızca Editor betikleri).
- **Proje ayarları:** ekran yönü yalnızca **Portrait**, otomatik döndürme dört yönde de kapalı; yalnızca yeni Input System etkin (şablonda zaten açıktı, doğrulandı); aktif hedef **Android**. Paket adı bilerek değiştirilmedi (Faz 6'da kalıcı ad belirlenecek).
- **TextMeshPro:** Unity 6'da ayrı paket değil, `com.unity.ugui` 2.0.0'ın içinde. TMP Essential Resources (`Assets/TextMesh Pro/`) içe aktarıldı.
- **Sahneler:** `Tools > Build > Scenes` menüsündeki `SceneBuilder` betiği Boot, MainMenu ve Game sahnelerini üretiyor (2D ortografik kamera + URP global 2D ışık) ve Build Settings'e bu sırayla ekliyor. Şablondaki `SampleScene` silindi.
- `CREDITS.md` oluşturuldu.

### Teknik kararlar
- **Sahne/ayar kurulumu Editor betikleriyle:** `.unity` ve `ProjectSettings` YAML'ları elle düzenlenmiyor; `ProjectSetup` ve `SceneBuilder` betikleri tekrar çalıştırılabilir (idempotent). Böylece sahneler her zaman yeniden üretilebilir ve hata riski düşük.
- **Asmdef kullanımı:** oyun kodu ve Editor kodu ayrı derleniyor; değişiklik sonrası derleme süresi kısalıyor, ileride EditMode testleri `MeyveKavanozu.Runtime`'a referans verebilecek.
- **Kamera boyutu 9.6:** 1080x1920 referans çözünürlükte 100 piksel = 1 Unity birimi.
- **Boş klasörler** git'te `.gitkeep` ile tutuluyor (git boş klasör saklamaz; Unity nokta ile başlayan dosyaları içe aktarmaz).
- **Commit yalnızca derleme temizken** atıldı (CLAUDE.md kuralı 3).

### Sorunlar ve çözümleri
- **Pipeline paketi Editor açıkken eklendi:** Editor manifest değişikliğini pencere odaklanınca fark ediyor. Çözüm: Editor penceresine bir kez tıklandı.
- **Derleme hatası `Light2D` bulunamadı:** URP'nin 2D sınıfları ayrı bir assembly'de (`Unity.RenderPipelines.Universal.2D.Runtime`). Editor asmdef'ine bu referans eklenince düzeldi. Derleme hatası varken Editor yeniden yüklenmediği için Pipeline sunucusu da açılmamıştı; hata giderilince bağlantı kuruldu.
- **Console uyarıları:** Android'e geçişte URP'nin kendi shader'larından gelen tip dönüşümü uyarıları; proje kodumuzla ilgisiz, yok sayıldı.

### Tween kütüphanesi: PrimeTween yerine LitMotion
- İlk tercih PrimeTween'di. Kurulumdan önce lisansı kontrol edilince **MIT olmadığı**, yazarın kendi lisansı olduğu görüldü (ticari oyunda kullanım serbest, kaynak kodun yeniden dağıtımı yasak). Mağazada yayın hedefi ve sade bir lisans tablosu için gerçekten MIT lisanslı **LitMotion 2.0.2** seçildi.
- LitMotion sıfır GC ayırmalı (zero allocation) çalışır ve Burst/Collections ile hızlıdır; mobilde 60 FPS hedefine uygundur. Bağımlılıkları (Burst, Collections, Mathematics) Unity'nin kendi paketleridir.
- Kurulum: git adresi + `#v2.0.2` etiketiyle sabitlendi (sürüm kendiliğinden değişmez). `MeyveKavanozu.Runtime` asmdef'ine `LitMotion` ve `LitMotion.Extensions` referansları eklendi; derleme 0 hata, 0 uyarı.
- MIT lisans metni `CREDITS.md`'nin "Lisans metinleri" bölümüne kopyalandı (Ayarlar > Lisanslar ekranı buradan beslenecek).

### EmojiOne sprite'ları kaldırıldı
- TMP Essential Resources ile gelen **EmojiOne** sprite'larının lisansı belirsizdi (dosya yalnızca firmanın sitesine yönlendiriyordu). Mağaza hedefiyle çelişebileceği için onayla silindi: `EmojiOne.png/.json`, atıf dosyası ve `EmojiOne.asset` sprite asset'i, ayrıca boş kalan `Sprites/` ve `Resources/Sprite Assets/` klasörleri.
- Silmeden önce referanslar arandı; yalnızca `TMP Settings.asset` içindeki varsayılan sprite asset alanı (`m_defaultSpriteAsset`) EmojiOne'ı gösteriyordu. Bu alan Editor üzerinden (SerializedObject ile) boşaltıldı, YAML elle düzenlenmedi.
- Doğrulama: derleme 0 hata / 0 uyarı; üç sahne açılınca Console'da uyarı yok; projede EmojiOne GUID'ine kalan referans yok. `<sprite=0>` etiketli bir TMP test metni uyarısız işlendi. Türkçe karakterler (ğ ş ı İ ç ö ü) LiberationSans'ta bulundu.
- Not: oyunda ikon gerekirse kendi ürettiğimiz sprite asset'i kullanılacak (Faz 3/4).

---

## Faz 1 – Çekirdek oynanış (1 Aralık 2026)

### Yapılanlar
- **Veri (ScriptableObject):** `FruitDefinition` (seviye, Türkçe ad, geçici renk, sprite), `FruitChain` (11 meyve, sıra = seviye), `GameConfig` (tüm ayarlanabilir sayılar: yarıçaplar, kavanoz ölçüleri, bekleme süresi, oyun sonu süreleri, puan çarpanı, karpuz bonusu, fizik değerleri, animasyon süreleri). Asset'ler `Data/` altında.
- **Saf C# kurallar (`Gameplay/Rules`):** `MergeRules`, `ScoreRules`, `MergeGuard`, `FruitQueue`, `OverflowTracker`. Unity'ye bağımlı değiller → EditMode testleriyle doğrudan sınanabiliyor.
- **EditMode testleri (28 test, hepsi geçti):** birleştirme kuralı, üçgensel puan, çift birleşme engeli (aynı çift iki yönden, A-B-C aynı anda temas), sıradaki meyve kuyruğu, 2 sn oyun sonu kuralı + 1 sn muafiyet.
- **Kavanoz:** `GameConfig`'ten kurulan kalın duvarlar ve taban (BoxCollider2D), yarı saydam iç alan, kırmızı çizgi; tehlikede çizgi yanıp söner.
- **Kamera uydurma (`CameraFitter`):** görünür genişlik her ekranda 10.8 birim; 9:16'da ortho 9.6, 20:9'da 12. Sol %72 kavanoz, sağ ~%25 sütun Faz 2 görevlerine boş.
- **Nişan ve bırakma (`FruitDropper`):** `Pointer.current` ile dokunmatik ve fare aynı kodla. Basış kavanoz bölgesinde başlarsa nişan alınır, x değeri `[iç sol + r, iç sağ − r]` aralığına sıkıştırılır (meyve duvar dışına bırakılamaz). Bırakınca 0.5 sn bekleme. Kesikli nişan çizgisi (`AimLine`) raycast ile yığının üstüne kadar iner.
- **Birleştirme (`MergeSystem`):** aynı seviye çarpışınca ortada bir üst seviye; hız ikisinin ortalaması; LitMotion ile 0.6→1 `OutBack` büyüme. İki karpuz → ikisi de yok olur + 100 bonus.
- **Skor:** oluşan seviye n için T(n) = n(n+1)/2 (çilek 1 … karpuz 55). En iyi skor PlayerPrefs'te (`SaveData` — anahtarlar tek yerde), oyun sonunda ve uygulama arka plana atılınca kaydediliyor.
- **Oyun sonu:** meyvenin üst kenarı çizgiyi 2 sn kesintisiz geçerse (yeni bırakılan 1 sn muaf) meyveler donar, panel gelir (skor, en iyi skor, "Yeni rekor!", "Tekrar oyna").
- **Geçici görseller:** betikle çizilen beyaz daire/kare PNG'ler (`Art/Placeholder`), meyve rengine boyanır + seviye numarası. **Değiştirme tek yerden:** `FruitView.Resolve` — Faz 3'te meyve asset'lerine sprite atanınca numara kendiliğinden kalkar.
- **Sahne kurucusu:** `Tools > Build > Game Scene` veri asset'lerini (yoksa), geçici sprite'ları, `Fruit.prefab`'ı ve tüm sahneyi (sistemler + UI + EventSystem) sıfırdan üretip referansları bağlıyor.
- Olaylar Faz 2 görevleri için hazır: `FruitDropper.OnDrop`, `MergeSystem.OnMerge`, `ScoreManager.OnScoreChanged`.

### Teknik kararlar
- **Çift birleşme engeli iki katmanlı:** (1) bir çarpışmayı iki meyve de görür, yalnızca InstanceID'si küçük olan bildirir; (2) `MergeGuard` aynı fizik adımında bir meyveyi tek birleşmeye rezerve eder. İstekler çarpışma geri çağrısında toplanıp bir sonraki `FixedUpdate`'te işleniyor (fizik geri çağrısı içinde nesne yok etmekten kaçınmak için).
- **Collider = görsel:** collider yarıçapı 0.5, transform ölçeği = çap. Böylece görsel çember ile collider birebir örtüşüyor ve büyüme animasyonu collider'ı da büyütüyor.
- **Kütle otomatik (`useAutoMass`):** büyük meyve daha ağır → doğal yığılma.
- **Fizik materyalleri çalışma anında `GameConfig`'ten üretiliyor:** ayar değişince asset güncellemeye gerek yok.
- **Nesne havuzu şimdiden (`UnityEngine.Pool.ObjectPool`):** birleşmeler sürekli oluştur/yok et yaptığı için. Havuzdan dönen nesne aynı InstanceID'yi taşıdığından `MergeGuard` her adımda temizleniyor (testle de doğrulandı).
- **Yeniden başlat = sahneyi yeniden yükle:** en sade ve hatasız sıfırlama.
- **Kesikli çizgi sprite dizisiyle:** ek materyal/shader gerektirmiyor.
- **Testler `Assets/_Project/Tests/EditMode`** (ayrı asmdef, yalnızca Editor).

### Doğrulama (Play mode, CLI ile)
- Fare girdisi Input System'e sahte olay basılarak sınandı: sürükle → bırak çalışıyor; duvarın dışına sürükleyince meyve tam sınırda kalıyor (−4.80 + r 0.62 = −4.18); sağ sütuna dokunmak meyve bırakmıyor.
- Üç kiraz aynı anda temas → tek birleşme (1 çilek + 1 kiraz kaldı, +1 puan). İki karpuz → ikisi de yok oldu, +100.
- Çizginin üstünde tutulan meyveyle oyun **2.03 sn** sonra bitti; "Tekrar oyna" skoru sıfırlayıp oyunu yeniden başlattı.
- Ekran görüntüleri: `docs/screenshots/faz1/` (1080x1920 ve 1080x2400).

### Sorunlar ve çözümleri
- **Kamera config referansı sahnede boş kaydedildi:** `EditorSceneManager.NewScene(Single)` kullanılmayan asset'leri bellekten atıyor; sahneden önce yüklenen `GameConfig` referansı geçersiz kalıyordu (kavanoz doğrudan atandığı için sorun görünmüyordu, `SerializedObject` ile bağlanan kamera boş kalıyordu). Çözüm: önce sahne oluşturuluyor, asset'ler sonra yükleniyor.
- **Ekran dışı yakalamada kamera oranı:** farklı çözünürlükte yakalamada `CameraFitter` uygulanmıyordu. Render kancası yerine yakalamadan önce oran açıkça ayarlanıyor; Play mode görüntüleri için Game view çözünürlüğü (1080x1920 / 1080x2400) Editor iç API'siyle ayarlandı.
- **Test kurgusu hatası:** oyun sonunu sınamak için aynı seviyeleri üst üste koyunca zincirleme birleşip kavanoz boşaldı; meyve kinematik yapılarak çizgi üstünde sabitlendi.
- Testlerde Editor'deki en iyi skor kaydı kirlendi; test sonunda `best_score` anahtarı silindi.

### Sonraki faza notlar
- 20:9 ekranlarda kavanozun altında ve HUD ile kavanoz arasında boşluk kalıyor (`extraHeightTopShare` ile ayarlanabilir); nihai düzen Faz 4'te.
- Meyve hızına üst sınır ve kapak collider'ı Faz 2'de (sallama modu).

---

## Faz 2 – Görevler + sallama modu (1–2 Aralık 2026)

### Yapılanlar
- **Görev kuralları (saf C#, `Scripts/Quests/Rules`):** `QuestTemplate` (şablon verisi), `QuestInstance` (ilerleme), `ComboCounter` (kayan pencere), `QuestGenerator` (tier'a göre üretim, tohumlu Random), `QuestBoard` (3 slot, tamamlanma, zorluk kademesi), `QuestText` (Türkçe metinler). `ShakeCharges` (0–3 hak) `Gameplay/Rules`'ta.
- **`MergeResult.SourceLevel` eklendi:** "2 kez ananas birleştir" görevi birleşen seviyeyi bilmeli; karpuz patlamasında oluşan seviye yok (−1) ama kaynak seviye 10.
- **Görev sistemi:** 6 `QuestDefinition` asset'i (sahne kurucusu yoksa üretir, varsa dokunmaz). `QuestManager` Faz 1 olaylarını (`OnDrop`, `OnMerge`, `OnScoreChanged`) dinler; tamamlanınca +1 hak, 0.9 sn sonra yerine yeni görev. Her 3 tamamlanan görevde zorluk bir kademe artar (seviye/adet büyür, üst sınırla kırpılır). `Combo` görevi 1. kademede açılır. Aynı türden iki kart aynı anda çıkmaz.
- **Geçici görev UI'ı:** sağ sütunda 3 kart (meyve ikonu + metin + ilerleme çubuğu). Tamamlanınca kart parlar, sarı ödül yıldızı SALLA butonuna uçar, buton zıplar, yeni kart sağdan kayarak gelir. SALLA butonu: 3 noktalı hak göstergesi, hak varken nabız atar, sallama sırasında geri sayım halkası.
- **Sensör filtre matematiği (saf C#, `Scripts/Sensors/Math`):** üstel alçak/yüksek geçiren filtre, `TiltGravity` (eğim → yön, düz yatma kuralı, açısal yumuşatma), `ShakeDetector` (eşik + bekleme + güç), `SwipeShakeDetector`, `SensorMath` (birim dönüşümü, eksen düzeltme, itki yönü).
- **Sensör sağlayıcıları:** `ISensorProvider`; `DeviceSensorProvider` (GravitySensor / LinearAccelerationSensor, yoksa ivmeölçer + filtre; Gyroscope isteğe bağlı; `EnableDevice`, 60 Hz örnekleme, `.current == null` her yerde ele alınıyor) ve `SimulatedSensorProvider` (oklar/WASD eğim, Space sarsma, Q/E jiroskop, F masada düz). Editor'da otomatik simülasyon.
- **`SensorHub`:** sağlayıcının sahibi ve yaşam döngüsü (talep bayrakları: hak var / sallama sürüyor / debug paneli açık). Ayarların çalışma anı kopyası da burada.
- **Sallama modu (`ShakeController`):** `GameManager`'a `ShakeMode` geçişleri. Eğimle `Physics2D.gravity` yönü (büyüklük sabit 9.81), sarsmada tüm meyvelere aynı hız değişimi (kütleyle ölçeklenen impuls) + rastgele pay, jiroskopla hafif tork, hız sınırı (16 birim/sn), kapak (tavan + yan uzantılar), vinyet, kamera sarsıntısı. Bitiş: yerçekimi 0.5 sn'de açısal olarak normale döner → kapak kalkar → `Playing`; oyun sonu kontrolü 1.5 sn bekler ve sayaçlar sıfırdan başlar.
- **Swipe yedeği:** ivme sensörü yoksa sallama sırasında hızlı kaydırma, kaydırma yönünde itki verir (debug panelinden zorla açılabilir).
- **Development build debug paneli (`SensorDebugPanel`):** canlı sensör değerleri (ham yerçekimi, birim, lineer ivme + tepe, jiroskop, `Physics2D.gravity` açısı, FPS), sekmelerde eşik kaydırıcıları, eksen çevirme, itki yönü, +1 hak / SALLA / Bitir / Kaydet / Sıfırla / Logla. Yalnızca `DEVELOPMENT_BUILD || UNITY_EDITOR` ile derlenir.
- **Android:** `Tools > Build > Android Dev APK` (IL2CPP, ARM64, development; ~47 MB, ~8 dk). vivo V2318 (Android 16, API 36) üzerinde kuruldu ve oynandı.
- **Testler:** 40 yeni EditMode testi (toplam 68, hepsi geçiyor): görev türleri, combo penceresi sınırı, ReachScore hedefinin mevcut skorun üstünde üretilmesi, zorluk artışı ve sınırlar, tür tekrarı yok, hak üst sınırı, Türkçe metinler, filtrelerin yakınsaması ve kare hızından bağımsızlığı, düz yatma kuralı, zıt yöne dönüşte büyüklüğün korunması, eşik/bekleme/hassasiyet, swipe eşiği ve parmak kaldırınca sıfırlanma, eylemsizlik yönü.

### Teknik kararlar
- **Saf sınıflar + ince MonoBehaviour'lar:** görev ve sensör mantığı Unity'siz test edildi; telefona gitmeden önce filtre ve eşik davranışı doğrulandı.
- **Kare hızından bağımsız filtre:** `α = 1 − e^(−dt/τ)`. Sabit α kullanılsaydı 30 FPS ve 60 FPS'te aynı filtre farklı gecikme verirdi; test 30 ve 120 FPS'te aynı sonucu doğruluyor.
- **Yön açısal yumuşatılıyor (Lerp + normalize yerine):** telefon ters çevrilince vektörel Lerp sıfırdan geçip yön sıçrar; açı üzerinden dönünce büyüklük hep 1 kalıyor.
- **İtki yönü = eylemsizlik (varsayılan):** gerçek bir kavanozu sağa ittiğinizde içindekiler kavanoza göre sola savrulur, çünkü cam ivmelenirken içerik eylemsizliği nedeniyle yerinde kalmak ister. Oyunda kavanoz ekrana sabit olduğundan bu, "telefonun ivmesinin tersine itki" demektir. `invertImpulse` ile ters çevrilebilir. **Android cihaz testinde eylemsizlik yönü doğal bulundu, varsayılan değişmedi.**
- **Her meyveye aynı hız değişimi:** sabit impuls verilseydi büyük meyveler neredeyse kıpırdamaz, küçükler fırlardı; `Δv × kütle` ile hepsi benzer savrulur, ağırlık farkı çarpışmalarda hissedilir.
- **Sensör ısınması:** sensörler yalnızca mod başında açılsaydı ilk kareler sıfır/gecikmeli gelirdi (alçak geçiren filtre de ilk değerden başlar). Hak > 0 olunca önceden açılıyor; hak bitince ve `OnApplicationPause`'da kapanıyor (pil).
- **Platform eksen/birim düzeltmesi:** `ShakeSettings.android/ios` (X/Y çevirme). Yerçekimi büyüklüğü ~9.8 gelirse m/s² kabul edilip g'ye çevriliyor. Varsayılanlar Android'e göre.
- **Ayarlar çalışma anında kopyalanıyor:** debug paneli `GameConfig` asset'ini değil kopyayı değiştiriyor (Editor'da Play mode sırasında SO değişiklikleri kalıcı olurdu). Cihazda bulunan değerler kaydedilip asset'e elle aktarılıyor.
- **`Physics2D.gravity` geri yükleme:** global bir proje ayarı; sallama ortasında Restart ya da Play mode çıkışında bozuk kalmasın diye `OnDisable`'da başlangıç değerine dönüyor.
- **Kapak yan uzantılı:** kapak doğrudan ağza konsaydı ağızdan hafif taşan meyvelerle çakışıp onları dışarı itebilirdi; tavan 1 birim yukarıda, yan duvarlar ağızdan tavana uzanıyor.
- **Elde tutulan meyve:** zaten `simulated=false` olduğundan yerçekimi, itki, tork ve hız sınırı yalnızca simüle meyvelere uygulanıyor; nişan mod başında iptal ediliyor, mod bitince parmak kaldırmak yanlışlıkla bırakma yapmıyor.
- **Debug paneli IMGUI ile ve sahneye eklenmeden:** `RuntimeInitializeOnLoadMethod` ile Game sahnesinde kendini oluşturuyor; sürüm build'inde dosya hiç derlenmiyor, sahnede eksik betik referansı da kalmıyor. EventSystem IMGUI'yi görmediği için panel alanı `DevOverlay` ile meyve bırakma ve swipe girdisinden düşülüyor.
- **Titreşim kaldırıldı:** başta JNI ile (API 31+ `VibratorManager`, 26+ `VibrationEffect`, 25 eski API) ve manifest'e Editor betiğiyle eklenen VIBRATE izniyle yapıldı. Cihaz testinden sonra titreşime ihtiyaç duyulmadığına karar verildi ve **tasarımdan tamamen çıkarıldı** (kod, izin, ayar). APK artık VIBRATE izni istemiyor (mağaza izin listesi de sadeleşti).

### Doğrulama
- **Editor (simülasyon, CLI ile klavye/fare olayı basılarak):**
  - Eğim: sola → yerçekimi açısı −146° (dik konum −90°), |g| hep 9.81; ters çevirince 90°; "masada düz" (F) iken yön korundu.
  - Elde tutulan meyve sallama boyunca 0.0000 birim hareket etti; aynı anda havada düşen meyve eğik yerçekimiyle yana aktı.
  - Telefon sola ivmelenince (Space + sol) ortalama yatay hız −2.97 → +2.94 (meyveler sağa: eylemsizlik).
  - Sallama sırasında bırakma yok sayıldı; bitişte yerçekimi (0, −9.81), kapak kalktı, tolerans 1.50 sn; ardından bırakma ve `OnDrop` normal çalıştı.
  - Sallama sırasında 7–12 birleşme gerçekleşti. Çizgi üstüne sabitlenen meyveyle oyun **3.49 sn** sonra bitti (1.5 sn tolerans + 2 sn).
  - Sallama ortasında Restart: yerçekimi normale döndü, yeni oyun `Playing` başladı, Console 0 hata.
  - Sensör yaşam döngüsü: hak 0→1 açıldı, pause'da kapandı/açıldı, talep yokken kapandı.
  - Swipe: yavaş sürükleme itki vermedi, hızlı sağa kaydırma sağa itki verdi; sensörler geri gelince swipe kapandı.
- **Android cihaz (vivo V2318, Android 16):** eğimle meyveler istenen yöne aktı (eksen çevirme gerekmedi), sarsma savrulması iyi; varsayılan değerler (eşik 1.2 g, Δv 3–9, bekleme 0.15 sn, eylemsizlik yönü) korundu ve `GameConfig.asset`'e yazıldı.
- Ekran görüntüleri: `docs/screenshots/faz2/` (görev kartları, görev tamamlanınca, sallama ortası 1080x1920 ve 1080x2400).

### Sorunlar ve çözümleri
- **Restart sonrası yüzlerce `MissingReferenceException`:** sonsuz döngülü LitMotion animasyonları (SALLA nabzı, vinyet) sahne yeniden yüklenince yok edilmiş UI nesnelerine yazmaya devam ediyordu. Tüm bağlı animasyonlara `.AddTo(gameObject)` eklendi (Faz 1'in HUD/oyun sonu animasyonları dahil).
- **Play mode çıkışında havuz hatası (Faz 1'den kalma):** Unity havuzu temizlerken zaten yok edilmiş meyveye erişiyordu; `actionOnDestroy`'a null kontrolü eklendi.
- **`Gyroscope` belirsiz referans:** hem `UnityEngine` hem `UnityEngine.InputSystem`'de var; takma adla çözüldü.
- **Debug panelinin engellediği alan neredeyse tüm ekrandı:** üstteki panel ile alt köşedeki düğmenin birleşimi alınıyordu; düğme panelin hemen üstüne taşındı.
- **Cihaz logları görünmedi:** vivo ROM'u uygulama loglarını logcat'e düşürmüyor (oyun sürecinden 0 satır). Development build debuggable olduğundan kaydedilen ayarlar `adb shell run-as` ile PlayerPrefs dosyasından okundu.
- **Kaldırılan VIBRATE izni APK'da kaldı:** Unity'nin artımlı Android build'i önceki Gradle projesinin manifest'ini (`Library/Bee/Android/.../AndroidManifest.xml`) yeniden kullandı. `Tools > Build > Android Dev APK (Clean)` (`BuildOptions.CleanBuildCache`) eklendi; manifest/izin değişince temiz build alınmalı.
- **Yeni görev kartı ekran görüntüsünde boş:** hata değil; görüntü kartın sağdan kayarak geldiği ana denk gelmişti.

### Sonraki faza notlar
- **iOS'ta eksen işaretleri doğrulanacak** (Input System iOS'ta da g ve aynı yön vermeli; `ShakeSettings.ios` ile düzeltilebilir). Faz 6.
- Elde tutulan meyve kapak tavanıyla aynı yükseklikte görünüyor (çarpışma yok, yalnızca görsel çakışma); Faz 3/4 görselinde ele alınacak.
- Vinyet, kart ve buton görselleri geçici (Faz 3/4). Sallama öğreticisi Faz 4'te.
- Dev APK şimdilik yalnızca Game sahnesini içeriyor; Boot/MainMenu Faz 4'te dolunca tam sahne listesine geçilecek.

---

## Faz 3 – Görsel üretim hattı (4 Aralık 2026)

### Yapılanlar
- **Python ortamı:** bilgisayarda Python yoktu (yalnızca Windows Store kısayolu). winget ile kullanıcıya özel Python 3.13.17 (PSF lisansı) kuruldu; `Tools/ArtGen/.venv` sanal ortamına NumPy 2.5.5 (BSD-3) ve Pillow 13.0.0 (MIT-CMU), sürümleri `requirements.txt`'te sabit. Yalnızca geliştirme aracı; oyuna girmez, yine de CREDITS'e yazıldı.
- **ArtGen (`Tools/ArtGen`):** tek giriş noktası `artgen.py`, tek ayar dosyası `style.toml` (palet + ölçüler). `python artgen.py all` her şeyi ~8 sn'de yeniden üretir. Çizim çekirdeği NumPy ile işaretli mesafe alanları (SDF): şekiller 4 kat büyük çizilip ön-çarpımlı renkle küçültülür (pürüzsüz kenar).
- **Stil seçimi:** önce kiraz/portakal/karpuz 3 varyantta (A parlak yüzsüz, B sevimli yüzlü, C kalın çizgili) çizildi; oyundaki gerçek piksel boyutları da aynı tabloda gösterildi. B seçildi ve 11 meyve bu stilde üretildi (`docs/screenshots/faz3/stil_karsilastirma.png`, `meyveler.png`).
- **Meyve seti değişti:** proje sahibi kendi önceki çalışmasındaki kawaii meyve setini önerdi ve bu set seçildi. Zincir sete uyduruldu: **Mandalina çıktı, Hindistan cevizi seviye 7'ye girdi** (kiraz, çilek, üzüm, portakal, elma, armut, şeftali, hindistan cevizi, ananas, kavun, karpuz). Meyve asset'leri silinmeden yeniden adlandırıldı (GUID korundu). Rastgele düşen en büyük meyve artık elma.
- **Gövde konturu = collider:** set tam daire değil (sap/yaprak taşar, armut ve üzüm daire değil). `Tools > Build > Fruit Art` her görselden gövde yarıçapını ölçer (merkezden ışınlar, üstteki sap/yaprak bölgesi atlanır, medyan). Ölçülen oran: çoğunda genişliğin 0.381'i, üzüm 0.339, armut 0.335. Görsel `Visual` alt nesnesinde `0.5 / bodyRadius` ölçeğiyle çizilir; kontur collider çemberine oturur.
- **Küçük meyvelerde çizgi kalınlaştırma:** oyunda kiraz 52 px'e küçülünce 512 px'teki ~12 px kontur ~1 piksele iniyordu (üzüm 86 px'te ~3 px). Önce kiraz/çilek baştan çizildi; proje sahibi beğenmedi, orijinal tasarımın korunmasını istedi. Bunun yerine orijinal görsellerdeki çizgiler kademeli kalınlaştırıldı (kiraz +12, çilek +9, üzüm +5, portakal +4.5, elma +3 px) ve kiraza armudun gözü (aynı tasarım, kiraza göre ölçekli) kondu. Orijinaller `Tools/ArtGen/source/fruits`'te değişmeden durur; işlem her seferinde orijinalden yapılır.
- **Unity'ye aktarma:** `ArtImportPostprocessor` (klasöre göre otomatik ayar: meyvede PPU = genişlik, Tight mesh, sıkıştırmasız kaynak; ArtGen klasörlerinde `slices.json`'dan ppu/9-slice/pivot). 11 meyve tek SpriteAtlas'ta (ASTC 6x6). UI ikonları `useSpriteMesh` ile çizilir.
- **Kavanoz:** 9-slice cam ön yüz (duvarlar + taban + ağız halkası), meyvelerin önünde soluk cam parlaması, alt gölge; GameConfig ölçülerine gerilir, collider'lar hiç değişmedi. Kırmızı çizgi tam sayıda karolu kesik çizgi. Kapak: görsel collider'lardan ayrıldı; yukarıdan inip zıplayarak gelir (collider'lar anında açılır).
- **Faz 2 notu çözüldü:** sallamada elde tutulan meyve kapak tavanıyla çakışıyordu; mod başında küçülerek saklanır, bitince geri büyür.
- **Arka plan:** gradyan + süzülen bokeh daireleri (`BackgroundParallax`); her ekran oranını kaplar, sallamada `Physics2D.gravity` yönüne göre katman derinliğiyle orantılı kayar (ek sensör açmaz).
- **Birleşme efektleri (`MergeEffects`):** meyve suyu rengiyle damlalar (hız yönünde uzar) + sıçrama lekesi, şok dalgası, parıltı, squash & stretch (yalnızca görsel), uçan "+puan" (beyaz, kahverengi kontur + gölge). Ananas ve üstünde iki kat parçacık, ikinci halka, kamera itkisi; karpuz patlamasında konfeti, parlama, üç halka, büyük "+100", kamera sarsıntısı.
- **Sallama görselleri:** 9-slice şeker vinyeti (pembe → turuncu → sarı döngü + nabız), itki yönündeki ekran kenarında parlama, kavanoz içinde hız çizgileri, çarpılan duvardan altın parıltı (`ShakeImpulseEffects`).
- **Testler:** `MergeFxRules` (efekt kademesi ve parçacık sayısı) için 6 yeni EditMode testi; toplam 74, hepsi geçiyor.

### Teknik kararlar
- **Görseller kodla üretiliyor:** her görsel `style.toml`'dan tekrar üretilebilir; renk değişikliği tek satır. Rapor için "üretim hattı" olarak anlatılabilir; telif riski yok.
- **Collider görsele değil, görsel collider'a uyar:** fizik kuralları (birleşme, nişan sınırı, oyun sonu) yarıçapa dayandığı için çember collider korundu; daire olmayan meyvelerde ölçülen medyan yarıçap kullanıldı.
- **Kalınlaştırma filtresi tasarımı korur:** çizgi maskesi (kontur rengine yakın pikseller) Gauss bulanıklığı + dar eşikle genişletilir. Gövde konturu içe doğru büyür (dış sınır, yani collider uyumu değişmez); çemberin dışındaki sap/yaprak konturu dışa doğru büyür (yaprağın içi yenmez); iç çizgiler (göz, ağız) 0.4 oranında az büyür (yüz detayları karışmasın); beyazlar korunur.
- **Parçacık havuzu:** her efekt türü için kodla kurulan tek bir `ParticleSystem`, yalnızca `Emit()` ile; ParticleSystem parçacıkları sabit bir tamponda tuttuğu için birleşme başına nesne oluşturulmaz. Leke/halka/parlama sprite'ları ve yazılar `ObjectPool`'da.
- **Atlas için kaynak dokular sıkıştırmasız:** sıkıştırmayı atlas yapar; kaynak da sıkıştırılırsa iki kez kayıplı olur (Unity bu yüzden uyarı veriyordu).
- **9-slice vinyet:** düz gerilen bir doku 9:16 ve 20:9'da farklı kalınlıkta görünürdü; 9-slice'ta kenar bandı her oranda aynı.
- **Açık zeminde efekt rengi:** beyaz hız çizgisi ve parıltılar krem zeminde kayboluyordu; sıcak/doygun renkler seçildi.

### Sorunlar ve çözümleri
- **Yeni C# dosyaları derlenmedi:** Unity dosyaları tanıdı (MonoScript) ama derleme listesine eklemedi; pencereyi öne getirmek de çözmedi. Dosyalar Assets dışına alınıp yenilendi, geri konup yenilenince listeye girdi. Sonraki dosyalarda `CompilationPipeline` kaynak listesi kontrol edildi.
- **Play mode açık kalmıştı:** bir adımda sahne kurucusu Play mode'da çalıştırıldı ve hata verdi (sahneye zarar gelmedi); ekran görüntüsünde eski oyunun meyveleri vardı. Konsol temizlendiği için hata ilk anda görülmedi. Artık kurucudan önce `playMode: stopped` doğrulanıyor.
- **Atlas sızıntısı:** UI ikonlarında atlas'taki komşu meyveden şerit görünüyordu (UI Image dikdörtgen çiziyor) → `useSpriteMesh`.
- **Cam rengi gri çıktı:** yarı saydam cam, kontur rengi üzerine boyanıyordu → kontur yalnızca kenar bandına boyandı.
- **Kalınlaştırmada yaprak boğuldu / ince kaldı / bulanık hale:** önce yaprak içi kontura boğuldu; sap/yaprak az kalınlaştırılınca ince kaldı; dışa büyütmede gövde üst konturu da sap bölgesine sayılınca bulanık hale oluştu. Sap/yaprak bölgesi "üst sektör + gövde çemberinin dışı" olarak tanımlandı, büyütme eşiği daraltıldı, kenara değen görsele (kiraz) 16 px saydam pay eklendi (Unity gövde oranını yeniden ölçtüğü için boyut değişmedi).
- **"+puan" konturu görünmedi:** TMP mobil SDF gölgelendiricisinde kontur `OUTLINE_ON` anahtarıyla açılıyor.
- **Hız çizgileri cam duvarı aşıyordu:** başlangıç noktası hareket sonunda da iç alanda kalacak şekilde seçildi.

### Ekran görüntüleri (`docs/screenshots/faz3/`)
Stil karşılaştırması, meyve tablosu, küçük meyve denemeleri ve çizgi kalınlaştırma önce/sonra, meyveler oyunda, kavanoz (1080x1920 ve 1080x2400), sallamada kapak, birleşme efektleri (normal, ananas, karpuz), sallama itkisi.

### Sonraki faza notlar
- Font hâlâ LiberationSans; nihai tombul font (Türkçe karakter kontrolüyle) Faz 4'te.
- HUD, görev kartları ve SALLA butonu geçici görünümde (Faz 4).
- Performans: efektler havuzlu, ama 60 FPS ölçümü cihazda Faz 5/6'da yapılacak. Efekt durum nesneleri (LitMotion bağlama durumu) birleşme başına küçük bir ayırma yapıyor; gerekirse havuzlanır.
- Unity'nin kendiliğinden değiştirdiği ayar dosyaları (URP asset'leri, TMP fallback, `ProjectSettings`, `UnityConnectSettings`) commit'lenmedi; ne yapılacağına karar verilecek.

## Faz 4 – Arayüz (5–6 Aralık 2026)

### Yapılanlar
- **Unity'nin kendiliğinden değiştirdiği ayar dosyaları (Faz 3 notu):** URP asset'leri, `ProjectSettings` ve benzerlerindeki sürüm/serileştirme güncellemeleri incelendi ve ayrı commit'lendi ("Unity otomatik ayar güncellemeleri"). TMP'nin LiberationSans yedek (fallback) atlasındaki değişiklikler ise geçici gürültüydü; kaynağı aşağıda.
- **Stil seçimi:** ArtGen ile üç UI varyantı (A şeker, B düz, C tombul) ve dört OFL font adayı aynı tabloda, Faz 3 oyun görüntüsü üzerine gerçek boyutlu HUD maketleriyle karşılaştırıldı (`docs/screenshots/faz4/ui_stil_karsilastirma.png`). Tablo aynı zamanda Türkçe karakter kontrolüydü. **B (meyvelerle aynı kural: düz dolgu + tek gölge tonu + kahverengi kontur) ve Baloo 2** seçildi.
- **UI kiti (`python artgen.py ui`):** renkli 9-slice butonlar ve daireler, krem panel, kart, mercan kurdele, ilerleme çubuğu, kaydırıcı topuzu, SALLA yüzü (açık/kapalı), hak noktaları, geri sayım halkası, 13 ikon, kavanoz logosu ve kapağı, öğretici telefonu. Dokular 2x çözünürlükte (ppu 200) üretilir; `UI.spriteatlasv2` (ASTC 4x4, 9-slice'lar için sıkı paketleme kapalı).
- **Font:** Baloo 2 ExtraBold (OFL). `Tools > Build > UI Art` TMP font asset'ini **statik** atlas olarak üretir (ASCII + Türkçe + birkaç işaret) ve üç yazı materyali kurar: kalın kontur + gölge (başlık, buton, skor), ince kontur (küçük yazılar), konturuz (kart ve ayar metinleri). Tüm yazılar bu fontta; uçan "+puan" yazısı ve geçici meyve etiketi de.
- **Ortak altyapı:** `ButtonFeedback` (basınca küçülür, bırakınca yaylanır, unscaled), `UiPanel` (karartma + zıplayarak/kayarak açılan panel), `SafeAreaFitter` + `ScreenSafeArea.DebugInsets` (Editor'da sahte çentik), `SceneLoader` + `SceneTransition` (şeker renkli daire geçişi, kendini tembel kurar), `UiSignals` (Faz 5 ses kancaları), `AppBootstrap` (kare hızı).
- **Ekranlar:**
  - *Boot:* kavanoz düşüp zıplar, meyveler sırayla belirir, kapak kapanır, başlık harf harf "pop" yapar (~1.6 sn); dokununca atlanır.
  - *Ana menü:* nefes alan logo, nabız atan OYNA, taçlı en iyi skor rozeti, ayarlar, arkada yavaşça süzülen meyveler.
  - *HUD:* onaylanan maketle aynı yerleşim. Skor sayarak artar, "Sıradaki" balonu, görev kartları (ikon + metin + ilerleme çubuğu), SALLA (hak varken mercan, nabız, arkada dönen ışık; geri sayım halkası; 3 nokta).
  - *Duraklatma:* `Time.timeScale = 0`, önceki durum (Playing/ShakeMode) hatırlanır, bulanık arka plan; Devam, Yeniden Başla, Ayarlar, Ana Menü. Mobilde uygulama arka plana geçince otomatik açılır.
  - *Ayarlar:* müzik, efekt sesi, eğim hassasiyeti, kalibrasyon (ilerleme çubuğu + durum yazısı), sıfırla, Lisanslar.
  - *Lisanslar:* `CREDITS.md`'den üretilen kaydırılabilir zengin metin.
  - *Oyun sonu:* 0.6 sn bekleme, skor 0'dan sayar, yeni rekorda eğik kurdele + UI konfetisi, ulaşılan en büyük meyve, Tekrar Oyna / Ana Menü.
  - *İlk sallama öğreticisi:* ilk hak kazanılıp ödül yıldızı SALLA'ya ulaşınca oyun durur; eğilip sarsılan telefon, "Telefonu eğ ve salla!", SALLA'yı gösteren zıplayan ok, "Anladım". Yalnızca bir kez.
- **Kalibrasyon:** "telefonu oynarken tuttuğun gibi tut" duruşu 1.2 sn ölçülür. Ekran düzlemindeki yerçekimi açısının dikten sapması ±35° ile sınırlanıp kaydedilir ve sallamada eğimden çıkarılır. Telefon masada düz yatıyorsa reddedilir. Game sahnesinde `SensorHub`'ın sağlayıcısı (`SensorDemand.Calibration`), menüde panelin kendi kısa ömürlü sağlayıcısı kullanılır.
- **Sahne kurucuları:** `Tools > Build > Boot Scene / Main Menu Scene / Game Scene / Scenes (hepsi)`. Ortak yardımcılar `UiKit`, ortak paneller `PanelBuilders` (Ayarlar + Lisanslar iki sahnede aynı). Build Settings sırası Boot → MainMenu → Game. `CreditsExporter` CREDITS.md'yi `Data/Credits.txt`'e çevirir (kurucularda ve her build öncesinde).
- **Build:** `Tools > Build > Android Dev APK` artık Build Settings'teki tüm sahneleri alır (Boot → MainMenu → Game; 71 MB, ~10 dk, 0 hata). Cihaza kurulum bu fazda yapılmadı.
- **Testler:** `PauseState`, `MaxLevelTracker`, `TiltCalibration`, `CreditsFormatter`, `NumberFormat`, `BoxBlur` için 25 yeni EditMode testi; toplam 99, hepsi geçiyor.

### Teknik kararlar
- **UI kiti de kodla üretiliyor (Kenney yerine):** meyvelerle birebir aynı kontur rengi ve gölge kuralı; tek ayar dosyasından renk değişikliği; lisans riski yok.
- **Statik font atlası:** dinamik atlas Play mode'da büyüyüp asset'i sürekli değiştiriyordu (git gürültüsü). Gerekli karakterler önceden çizilir; yeni karakter gerekirse `UiArtInstaller.Charset`'e eklenir.
- **Buton kenarları oranlı:** 9-slice buton sprite'ı 120 px yükseklik için çizildi; farklı yükseklikte `pixelsPerUnitMultiplier = 120 / yükseklik` ile köşe yarıçapı ve kontur oranı korunur.
- **Ölçek animasyonları ayrı nesnelerde:** nabız (sarmalayıcı), basma hissi (görsel kök) ve ödül zıplaması (yüz) farklı RectTransform'lara uygulanır; aynı nesnede çakışıp birbirini bozmasın.
- **Paneller hep aktif bir "sahip" nesnede:** bileşen olaylara abone kalır, yalnızca içerik kökü açılıp kapanır. Kapalı kökün altındaki bileşenlerin `Awake`'i çalışmadığı için (ör. `PauseBackdrop`) referanslar ilk kullanımda alınır.
- **Duraklatma bulanıklığı tek seferlik:** kamera bir kez ekranın 1/8'i çözünürlüğe (2 kat büyük çizilip küçültülerek) çizilir, CPU'da ayrık kutu bulanıklığı (2 geçiş ≈ Gauss, ~30 bin piksel) uygulanır. Her kare maliyeti yok.
- **Ses kancaları tek yerde:** ekranlar ve oyun sistemleri ses kodunu bilmez; `UiSignals` olaylarını Faz 5'teki ses yöneticisi dinleyecek. Oyun olaylarını `AudioHooks` aktarır. Domain reload kapalı olduğu için statik olaylar `SubsystemRegistration`'da sıfırlanır.
- **Titreşim eklenmedi** (Faz 2 kararı geçerli).

### Doğrulama (Play mode, CLI ile)
- Boot → MainMenu → OYNA → Game akışı; 3 tur Ana Menü ↔ Oyun döngüsünde konsol hatası yok.
- Öğretici: ilk seferde açılır ve oyunu durdurur; "Anladım" sonrası Playing'e döner, ikinci hakta açılmaz.
- Sallama sırasında duraklatma: kalan süre donar (0.79 → 0.79), devamda ShakeMode'a döner; bitişte yerçekimi normal.
- Kalibrasyon (Editor simülasyonu): "Tamam! Telefon zaten dik.", açı 0.
- Ekran görüntüleri `docs/screenshots/faz4/` altında (her ekran 1080x1920 ve 1080x2400). 2400 görüntülerinde 110 px üst ve 60 px alt sahte çentik var.

### Sorunlar ve çözümleri
- **Fredoka ve Lilita One'da Türkçe eksik:** ğ, ş, İ, Ğ, Ş yoktu (karşılaştırma tablosunda kutu olarak göründü). Baloo 2 tamdı. Google Fonts'ta Baloo 2 yalnızca değişken font olarak var; statik ExtraBold örneği upstream depodan alındı (fontTools gerekmedi).
- **SDF ikonlarda sivri uç patlaması:** yaklaşık çokgen SDF'i keskin köşelerde konturu şişirip ikonu okunmaz yapıyordu (yeniden başla, onay). Tam dışbükey çokgen SDF'ine ve yay çizgisine geçildi.
- **LiberationSans yedek atlası kirleniyordu:** oturum başında açık kalan eski Game sahnesinin LiberationSans yazıları "ı" harfini dinamik yedek atlasa ekletiyordu. Tüm yazılar (geçici meyve etiketi dahil) Baloo 2'ye geçince tam bir oyun turunda atlas hiç değişmedi.
- **Play mode'da derleme:** Play mode açıkken betik değişince Unity yeniden derleyip bileşenlerin özel alanlarını sıfırladı (NullReference). Derleme ve sahne kurulumu artık yalnızca Play mode kapalıyken.
- **Logo başlığı kavanozun üstüne kaydı:** boşta animasyonu konumu ofset yerine mutlak yazıyordu.
- **Kaydırıcı topuzu yumurta gibi uzadı:** Slider tutamacı dikeyde satır yüksekliğine esniyor; boy farkı 0 yapıldı.
- **Duraklatma arka planı pikselli:** yalnızca GPU'da küçültüp büyütmek 16 kat büyütmede blok bırakıyordu → CPU kutu bulanıklığı.
- **Build, Unity servis bağlantısını açıyor:** Android build `ProjectSettings/UnityConnectSettings.asset`'te `m_Enabled`'ı 0'dan 1'e çevirdi. Unity servisleri kullanılmadığı için gürültü sayılıp geri alındı; sonraki build'lerde yeniden görülürse aynı şekilde geri alınır.
- **SALLA ışığı görünmüyordu:** bileşen ışığın rengini beyaza sıfırlıyordu (krem zeminde kayboldu) ve ışık yüzün arkasında kalıyordu; renk korunup boyut büyütüldü.

### Sonraki faza notlar
- Sesler `UiSignals`'a bağlanacak (buton, panel, skor sayacı, yeni rekor, görev, hak, sallama, öğretici). Müzik/efekt kaydırıcıları şimdilik yalnızca kaydediliyor.
- Kalibrasyon gerçek cihazda denenmeli (Editor'da yalnızca simülasyon).
- Ana menüde Android geri tuşu, ayarlarda dil seçimi yok.

---

## Faz 5 – Ses ve cila (6 Aralık 2026)

### Yapılanlar
- **Ses sistemi:** `Audio/Main.mixer` (Master → Music, SFX), `AudioManager` (yalnızca `UiSignals` dinler), `AudioLibrary` (olay → klip, düzey, perde, bekleme, öncelik), `Tools > Build > Audio`. Yeni sinyaller: bırakma, birleşme (seviye), karpuz, sarsma itkisi, duraklatma, ses düzeyi.
- **Sesler:** hepsi CC0 (Kenney Interface/Impact/Digital Audio/Music Jingles; müzik Not Jam "ChillMenu"). Adaylar `Tools/AudioCandidates` (git dışı) içinde tek sayfadan dinlenip proje sahibi tarafından seçildi. Dosya listesi `CREDITS.md`'de.
- **İkinci tur ses seçimi:** melodili sesler yerine tok sesler istendi. Geçiş, oyun sonu, skor tıkı ve panel sesleri bırakma sesiyle aynı; karpuz `impactPunch_heavy_000`, sallama hakkı `impactMining_000`, yeni rekor `jingles_STEEL10`; görev tamamlama sessiz.
- **Uygulama ikonu:** `artgen.py icon-preview` ile A–I varyantları; seçilen E (yakın plan armut, biraz küçültülmüş). Android adaptive/round/legacy, 1024 varsayılan ikon (iOS boyutlarını Unity üretir), Play Store 512 (`docs/store`). `Tools > Build > App Icons`.
- **Cila (seçilen 4 madde):** menüde süzülen meyveler logoya yaklaşınca solar; Lisanslar ekranında geliştirici notları gizli ve yazılar büyük; görev ilerleme yazısı koyu.

### Teknik kararlar
- **AudioManager `Resources`'tan kendini kurar** ve `DontDestroyOnLoad`: müzik sahne geçişinde kesilmez, Editor'da hangi sahne açılırsa açılsın ses çalışır.
- **Eşzamanlı ses sınırı saf C#** (`VoiceLimiter`): 8 kanal, olay başına bekleme ve üst sınır; doluysa en düşük öncelikli (eşitse en eski) ses kesilir.
- **Birleşme perdesi** seviye başına 1 yarım ses yükselir (`2^(n/12)`): tek klip yeter.
- **Duraklatmada müzik −10 dB**, `Time.timeScale = 0` olduğundan unscaled zamanla.
- **İçe aktarma:** efektler mono + ADPCM + Decompress On Load; müzik Vorbis + Streaming.
- **Mixer üretimi:** Unity'nin açık API'si yok; `AudioInstaller` Editor'un iç `AudioMixerController` sınıfını reflection ile kullanır (Unity sürümü değişirse kontrol edilmeli).

### Performans (yalnızca Editor; telefon bağlı değildi)
Senaryo: kavanoza 70 meyve, ardından 70 meyve daha + simüle sallama.

| Ölçüm | Dolu kavanoz | Sallama |
|---|---|---|
| Draw call | 79–84 | 99–105 |
| SetPass | 16 | 18 |
| Ana iş parçacığı (Editor, ort.) | ≈8,6 ms | ≈8,8 ms |

- **Bulunan:** birleşme anında "+puan" TextMeshPro nesneleri oyun sırasında yaratılıyor/yok ediliyordu; sallama her karede PlayerPrefs okuyordu.
- **Düzeltme:** meyve, darbe, yazı ve hız çizgisi havuzları sahne açılışında dolduruluyor (`PoolPrewarm`); hassasiyet ve kalibrasyon moda girişte okunuyor.
- **Sonuç:** dolu kavanozda kayda değer GC ayırması yalnızca dev debug panelinden (IMGUI, ≈460 B/kare). Aşırı yük anında hâlâ birkaç yazı yaratılabiliyor (aynı anda 40'tan fazla birleşme). Burst JIT ayırmaları Editor'a özgü.
- **Doğrulanmadı:** telefonda 60 FPS, ses ve ikon görünümü (Faz 6).

### Karşılaşılan sorunlar
- Mixer görünümüne grup ekleyen iç çağrı yeni mixer'da hata verdi; görünüm dizisi doğrudan yazıldı.
- kenney.nl otomatik indirmeyi reddetti (403); paketleri proje sahibi indirdi. OpenGameArt da reddettiği için oradan aday alınmadı.
- Android build, `ProjectSettings`/`UnityConnectSettings`'e geçici satırlar ekledi; geri alındı.

### Açık kalan cila gözlemleri
Seçilmeyen maddeler: soluk gri açıklamalar; öğretici/oyun sonunda elde tutulan meyvenin görünmesi; sallama kapağının "En iyi" satırına yaklaşması; uzun ekranlarda kavanoz altındaki boşluk. Ayrıca büyük bir meyve elde tutulurken "En iyi" satırının üstüne biniyor.
