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
