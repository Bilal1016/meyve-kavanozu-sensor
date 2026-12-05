using UnityEngine;

namespace MeyveKavanozu.UI
{
    // Ayrık kutu bulanıklığı (önce yatay, sonra dikey; kayan toplam → piksel başına sabit maliyet).
    // İki kez uygulanınca Gauss'a yakın sonuç verir. Duraklatma arka planı için küçük dokuda bir kez çalışır.
    public static class BoxBlur
    {
        public static void Apply(Color32[] px, int w, int h, int radius, int iterations = 2)
        {
            if (radius <= 0 || w <= 0 || h <= 0) return;
            var tmp = new Color32[px.Length];
            for (int i = 0; i < iterations; i++)
            {
                Pass(px, tmp, w, h, radius, true);
                Pass(tmp, px, w, h, radius, false);
            }
        }

        // Kenarlarda en yakın piksel tekrarlanır (kenar kararmasın).
        static void Pass(Color32[] src, Color32[] dst, int w, int h, int r, bool horizontal)
        {
            int lines = horizontal ? h : w, len = horizontal ? w : h;
            int step = horizontal ? 1 : w;
            float inv = 1f / (2 * r + 1);
            for (int line = 0; line < lines; line++)
            {
                int start = horizontal ? line * w : line;
                int sr = 0, sg = 0, sb = 0, sa = 0;
                for (int k = -r; k <= r; k++)
                {
                    var c = src[start + Mathf.Clamp(k, 0, len - 1) * step];
                    sr += c.r; sg += c.g; sb += c.b; sa += c.a;
                }
                for (int i = 0; i < len; i++)
                {
                    dst[start + i * step] = new Color32((byte)(sr * inv + 0.5f), (byte)(sg * inv + 0.5f),
                        (byte)(sb * inv + 0.5f), (byte)(sa * inv + 0.5f));
                    var add = src[start + Mathf.Min(i + r + 1, len - 1) * step];
                    var sub = src[start + Mathf.Max(i - r, 0) * step];
                    sr += add.r - sub.r; sg += add.g - sub.g; sb += add.b - sub.b; sa += add.a - sub.a;
                }
            }
        }
    }
}
