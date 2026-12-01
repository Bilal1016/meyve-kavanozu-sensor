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
