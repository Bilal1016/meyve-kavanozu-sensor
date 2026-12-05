using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Duraklatma arka planı: oyun kamerası BİR KEZ düşük çözünürlüklü dokuya çizilir (ekranın 1/8'i),
    // CPU'da kutu bulanıklığı uygulanır (BoxBlur, ~30 bin piksel) ve krem tonla gösterilir.
    // Her kare maliyeti yok. (GPU'da yalnızca küçültüp büyütmek pikselli görünüyordu.)
    // Desteklenmezse yalnızca karartma kalır.
    [RequireComponent(typeof(RawImage))]
    public class PauseBackdrop : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] int downsample = 8;
        [SerializeField] int blurRadius = 3;

        RawImage image;
        Texture2D tex;

        // Panel kökü kapalıyken Awake çalışmaz: bileşen ilk kullanımda alınır. (Kurucu RawImage'ı kapalı başlatır.)
        RawImage Image => image != null ? image : image = GetComponent<RawImage>();

        public void Capture()
        {
            Release();
            if (cam == null) return;
            int w = Mathf.Max(16, Screen.width / downsample), h = Mathf.Max(16, Screen.height / downsample);
            // Önce 2 kat büyük çiz, bilineer küçült: kenarlar yumuşasın (MSAA yok)
            var full = RenderTexture.GetTemporary(w * 2, h * 2, 16, RenderTextureFormat.ARGB32);
            var req = new RenderPipeline.StandardRequest { destination = full };
            if (!RenderPipeline.SupportsRenderRequest(cam, req))
            {
                RenderTexture.ReleaseTemporary(full);
                return;
            }
            RenderPipeline.SubmitRenderRequest(cam, req);
            var small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            full.filterMode = FilterMode.Bilinear;
            Graphics.Blit(full, small);

            if (tex == null || tex.width != w || tex.height != h)
            {
                if (tex != null) Destroy(tex);
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PauseBackdrop"
                };
            }
            var prev = RenderTexture.active;
            RenderTexture.active = small;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(full);
            RenderTexture.ReleaseTemporary(small);

            var px = tex.GetPixels32();
            BoxBlur.Apply(px, w, h, blurRadius);
            tex.SetPixels32(px);
            tex.Apply(false);

            Image.texture = tex;
            Image.enabled = true;
        }

        public void Release()
        {
            if (Image == null) return;
            Image.enabled = false;
            Image.texture = null;
        }

        void OnDestroy()
        {
            if (tex != null) Destroy(tex);
        }
    }
}
