<div align="center">

# 🫙 Meyve Kavanozu

**Telefonu eğ, kavanozu salla, meyveleri birleştir.**

Unity 6 ile geliştirilmiş, fizik tabanlı bir mobil meyve birleştirme bulmacası. Oyunu diğerlerinden ayıran şey, **ivmeölçer ve jiroskop** ile kontrol edilen kavanoz sallama mekaniği.

![Unity](https://img.shields.io/badge/Unity-6.3_LTS-black?logo=unity)
![C#](https://img.shields.io/badge/C%23-.NET-512BD4?logo=csharp)
![Platform](https://img.shields.io/badge/Platform-Android%20%7C%20iOS-3DDC84?logo=android)
![Tests](https://img.shields.io/badge/EditMode_testleri-100%2B-brightgreen)

<img src="docs/screenshots/faz4/menu_1080x1920.png" width="200"> <img src="docs/screenshots/faz4/hud_1080x1920.png" width="200"> <img src="docs/screenshots/faz3/sallama_itki_1080x1920.png" width="200"> <img src="docs/screenshots/faz4/oyunsonu_rekor_1080x1920.png" width="200">

</div>

## Oyun

Aynı türden iki meyve birbirine değince birleşir ve bir üst seviye meyve oluşur: kiraz → çilek → … → kavun → karpuz. Kavanoz kırmızı çizginin üstüne taşarsa oyun biter.

Ekranın sağında her zaman **3 görev** bulunur. Örnek görevler: "2 kez ananas birleştir", "1,5 sn içinde 3 birleştirme yap". Her tamamlanan görev **1 sallama hakkı** kazandırır. Hak kullanıldığında 5 saniyelik **sallama modu** başlar:

- **Eğim → yerçekimi:** Telefonu hangi yöne eğersen meyveler o yöne akar.
- **Sarsma → itki:** Telefonu sarstığında meyveler eylemsizlikle savrulur. Gerçek bir kavanozu sağa ittiğinde içindekilerin sola gitmesi gibi.
- **Jiroskop → tork:** Telefonu döndürünce meyveler hafifçe döner.
- Bu sırada kavanozun kapağı kapanır ve sıkışmış meyveler yeniden dizilip birleşebilir.

## Teknik öne çıkanlar

**Sensörler ve sinyal işleme**
- `GravitySensor` / `LinearAccelerationSensor` kullanılıyor. Cihazda bu sensörler yoksa ham ivmeölçer verisi **alçak/yüksek geçiren filtrelerle** ayrıştırılıyor.
- Filtreler **kare hızından bağımsız**: `α = 1 − e^(−dt/τ)` formülüyle 30 FPS'te ve 120 FPS'te aynı tepkiyi veriyor. Bu davranış testle doğrulanıyor.
- Yerçekimi yönü vektör yerine **açı üzerinden** yumuşatılıyor. Böylece telefon ters çevrildiğinde yön ani sıçrama yapmıyor.
- Sensörler hak kazanılınca önceden açılıyor (filtreler ısınsın diye), hak bitince ya da uygulama arka plana geçince kapanıyor. Bu pil tüketimini azaltıyor.
- Telefonda sensör yoksa yedek olarak hızlı kaydırma (swipe) hareketi itki üretiyor.
- Kalibrasyon ekranı ve eğim hassasiyeti ayarı var.

**Telefonsuz test edilebilirlik**
- `ISensorProvider` arayüzünün iki uygulaması var: `DeviceSensorProvider` gerçek sensörleri okuyor, `SimulatedSensorProvider` klavyeyle eğim ve sarsma üretiyor. Editor'da simülasyon otomatik açılıyor, bu sayede her şey Play mode'da denenebiliyor.
- Development build'lerde canlı sensör değerlerini ve eşik kaydırıcılarını gösteren bir debug paneli var. Release build'de bu panel hiç derlenmiyor.

**Mimari**
- `GameManager` bir durum makinesi: `Menu → Playing ⇄ Paused → ShakeMode → GameOver`. Sistemler birbirine C# event'leriyle bağlı, gereksiz singleton yok.
- **Oyun kuralları saf C# sınıflarında** (birleştirme, skor, oyun sonu, görev üretimi, sensör matematiği). MonoBehaviour'lar bu kuralların üzerinde ince bir katman. Böylece kurallar Unity'den bağımsız test edilebiliyor.
- Ayarlanabilir tüm sayılar `ScriptableObject`'lerde tutuluyor: `GameConfig`, `FruitDefinition`, `QuestDefinition`.
- Sahne ve prefab'lar **Editor betikleriyle** kuruluyor (`Tools > Build ...`). Sahneler her zaman yeniden üretilebilir, `.unity` YAML dosyası elle düzenlenmiyor.
- Meyveler ve parçacıklar için **nesne havuzu** var, oyun sırasında yeni nesne oluşturulmuyor. Hedef orta seviye Android telefonda 60 FPS.

**Görsel üretim hattı**
- `Tools/ArtGen` klasöründe Python (NumPy + Pillow) ile yazılmış bir hat var. Kavanoz, efektler, arayüz kiti ve uygulama ikonu tek bir `style.toml` dosyasından üretiliyor. 9-slice ve pivot ayarları Unity'ye otomatik aktarılıyor.
- Küçük meyvelerin kontur çizgileri oyundaki boyuta göre otomatik kalınlaştırılıyor. Collider yarıçapı da görselden ölçülüyor.

**Arayüz ve his**
- LitMotion ile animasyonlu geçişler, squash & stretch, meyve suyu parçacıkları ve karpuz patlamasında konfeti.
- Safe area (çentik) desteği var. Arayüz 1080x1920, 1080x2400 ve 1170x2532 çözünürlüklerinde test edildi.
- Türkçe karakterleri destekleyen statik font atlası kullanılıyor.

## Testler

`Assets/_Project/Tests/EditMode` klasöründe **100'den fazla EditMode testi** var. Kapsadıkları konular:
- birleştirme kuralları ve çift birleşme koruması,
- skor hesabı ve oyun sonu sayacı,
- görev üretimi, ilerleme ve zorluk artışı,
- filtrelerin yakınsaması ve kare hızından bağımsızlığı, eğim → yerçekimi dönüşümü, sarsma ve swipe algılama,
- ses kuralları ve efekt kademeleri.

Testleri Unity'de **Window → General → Test Runner → EditMode → Run All** ile çalıştırabilirsin.

## Proje yapısı

```
Assets/_Project/
├── Scripts/
│   ├── Core/        GameManager, durum makinesi, kayıt, sahne geçişleri
│   ├── Gameplay/    meyve, kavanoz, birleştirme, sallama kontrolü
│   │   └── Rules/   saf C# oyun kuralları (test edilen kısım)
│   ├── Sensors/     sensör sağlayıcıları, SensorHub
│   │   └── Math/    filtreler, eğim → yerçekimi, sarsma algılama
│   ├── Quests/      görev sistemi (+ Rules/)
│   ├── UI/          menü, HUD, paneller, efektler
│   ├── Audio/       ses yöneticisi (+ Rules/)
│   ├── Data/        ScriptableObject tanımları
│   └── Editor/      sahne/prefab kurucuları, içe aktarma kuralları, build
└── Tests/EditMode/
Tools/ArtGen/        Python görsel üretim hattı
docs/DEVLOG.md       faz faz geliştirme günlüğü ve teknik kararlar
```

## Çalıştırma

1. **Unity 6.3 LTS** ile projeyi aç.
2. Gerekirse `Tools > Build > Scenes (Boot, MainMenu, Game)` ile sahneleri kur.
3. `Boot` sahnesinden Play'e bas. Editor'da kontroller şöyle:

| Tuş | Etki |
|---|---|
| Fare / dokunma | Meyveyi hizala ve bırak |
| Ok tuşları / WASD | Telefonu eğ |
| Space | Sars |
| Q / E | Jiroskop |
| F | Telefonu masaya düz koy |

Android için `Tools > Build > Android Dev APK` kullan.

## Geliştirme süreci

Proje faz faz geliştirildi. Her fazın ne içerdiği, hangi teknik kararın neden alındığı, karşılaşılan sorunlar ve çözümleri [`docs/DEVLOG.md`](docs/DEVLOG.md) dosyasında anlatılıyor.

- [x] Faz 0 – Kurulum
- [x] Faz 1 – Çekirdek oynanış
- [x] Faz 2 – Görevler ve sallama modu (ilk Android cihaz testi)
- [x] Faz 3 – Görsel üretim hattı ve efektler
- [x] Faz 4 – Arayüz
- [x] Faz 5 – Ses ve cila
- [ ] Faz 6 – Cihaz testleri, iOS ve mağaza yayını

Geliştirmede yapay zekâ destekli bir iş akışı (Claude Code) kullanıldı. Her faz önce planlandı ve onaylandı, sonra küçük adımlarla ilerlendi. Her adımda derleme ve test kontrolü yapıldı.

## Lisanslar

Kullanılan tüm üçüncü taraf varlıklar CC0, MIT veya OFL lisanslı. Liste [`CREDITS.md`](CREDITS.md) dosyasında. Meyve görselleri ve arayüz kiti bu proje için özel olarak üretildi.

Bu bir bitirme projesi. Kaynak kodu inceleme amacıyla paylaşılıyor, tüm hakları saklıdır.
