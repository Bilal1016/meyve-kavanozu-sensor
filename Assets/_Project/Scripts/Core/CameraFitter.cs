using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Ortografik kamerayı ekran oranına uydurur: yatay genişlik her zaman sabit
    // (targetWorldWidth). Uzun ekranlarda (20:9) fazladan yükseklik üst/alta dağılır.
    // Güvenli alan: üstteki çentik bandı kadar oyun alanı aşağı kaydırılır (HUD da o kadar iner).
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        [SerializeField] GameConfig config;

        Camera cam;
        float lastAspect = -1f, lastInset = -1f;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            Apply();
        }

        void Update()
        {
            if (cam != null && (!Mathf.Approximately(cam.aspect, lastAspect) ||
                                !Mathf.Approximately(ScreenSafeArea.TopInset01(), lastInset)))
                Apply();
        }

        public void Apply()
        {
            if (config == null) return;
            if (cam == null) cam = GetComponent<Camera>();
            lastAspect = cam.aspect;
            lastInset = ScreenSafeArea.TopInset01();

            float size = Mathf.Max(config.minOrthographicSize, config.targetWorldWidth * 0.5f / cam.aspect);
            cam.orthographicSize = size;

            // Toplam fazla yükseklik = 2 × (size − min); topShare kadarı üste gider.
            float extra = 2f * (size - config.minOrthographicSize);
            float top = config.minOrthographicSize + extra * config.extraHeightTopShare;
            var p = transform.position;
            // Kamera yukarı kayınca dünya ekranda aşağı iner: çentik bandı kadar.
            float inset = lastInset * 2f * size;
            transform.position = new Vector3(0f, top - size + inset, p.z);
        }
    }
}
