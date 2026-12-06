# Tools/ArtGen

Oyunun görsel üretim hattı (Python). Assets dışında tutulur; çıktılar `Assets/_Project/Art/` altına yazılır,
Unity'de `ArtImportPostprocessor` içe aktarma ayarlarını otomatik verir.

## Kurulum (bir kez)

```powershell
winget install -e --id Python.Python.3.13 --scope user
cd Tools/ArtGen
& "$env:LOCALAPPDATA\Programs\Python\Python313\python.exe" -m venv .venv
.venv\Scripts\python -m pip install -r requirements.txt
```

Kütüphaneler (yalnızca geliştirme aracı, oyuna girmez): NumPy (BSD-3-Clause), Pillow (MIT-CMU).

## Komutlar

| Komut | Ne yapar |
|-------|----------|
| `.venv\Scripts\python artgen.py all` | Her şeyi yeniden üretir (jar + bg + fruits) |
| `... artgen.py jar` | Kavanoz camı, ağız halkası, cam parlaması, gölge, kapak, kırmızı çizgi (9-slice) → `Art/Jar` |
| `... artgen.py bg` | Arka plan gradyanı + bokeh dairesi → `Art/Background` |
| `... artgen.py fruits` | `source/fruits` (orijinal meyve seti) → çizgi kalınlaştırma + göz nakli → `Art/Fruits` |
| `... artgen.py fruits-preview` | Meyve işleminin önce/sonra karşılaştırması → `out/` |

Ardından Unity'de: `Tools > Build > Fruit Art` (meyve sprite'ları, gövde yarıçapı, atlas) ve/veya
`Tools > Build > Game Scene`.

## Ayarlar

Tüm renkler ve ölçüler **`style.toml`** dosyasında:
- `[palette]` ortak renkler (kontur = meyvelerle aynı koyu kahverengi `#4E3226`),
- `[jar]`, `[lid]`, `[danger_line]` kavanoz ölçüleri (`wall_thickness` = `GameConfig.wallThickness`),
- `[background]` gradyan renkleri (bokeh renkleri `GameConfig.background`'ta),
- `[thicken]` küçük meyvelerde çizgi kalınlaştırma miktarları, `[eyes.*]` göz nakli.

## Dosyalar

- `gen/canvas.py` — NumPy çizim çekirdeği (SDF şekiller, 4 kat süper örnekleme).
- `gen/jar.py`, `gen/background.py` — kavanoz ve arka plan görselleri.
- `gen/thicken.py` — çizgi kalınlaştırma filtresi (gövde konturu içe, sap/yaprak konturu dışa, iç çizgiler az).
- `gen/eyes.py` — göz nakli (armudun gözü kiraza).
- `gen/sheets.py` — önizleme tabloları.
- `source/fruits/` — proje sahibinin orijinal meyve görselleri (değiştirilmez).
- `out/` — önizlemeler (git'e girmez).

## Uygulama ikonu
`python artgen.py icon-preview` varyantları, `python artgen.py icon` seçili ikonu (`style.toml [icon] selected`) üretir.
