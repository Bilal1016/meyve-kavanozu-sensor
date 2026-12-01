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

### Açık konu
- **Tween kütüphanesi henüz eklenmedi.** PrimeTween'in lisansının MIT değil, yazarın kendi lisansı olduğu ortaya çıktı (ticari oyunlarda kullanım serbest, kaynak kodun yeniden dağıtımı yasak). Kurulmadan önce karar bekleniyor.
