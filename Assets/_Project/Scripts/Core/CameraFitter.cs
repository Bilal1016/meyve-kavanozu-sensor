using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Ortografik kamerayı ekran oranına uydurur: yatay genişlik her zaman sabit
    // (targetWorldWidth). Uzun ekranlarda (20:9) fazladan yükseklik üst/alta dağılır.
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        [SerializeField] GameConfig config;

        Camera cam;
        float lastAspect = -1f;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            Apply();
        }

        void Update()
        {
            if (cam != null && !Mathf.Approximately(cam.aspect, lastAspect))
                Apply();
        }

        public void Apply()
        {
            if (config == null) return;
            if (cam == null) cam = GetComponent<Camera>();
            lastAspect = cam.aspect;

            float size = Mathf.Max(config.minOrthographicSize, config.targetWorldWidth * 0.5f / cam.aspect);
            cam.orthographicSize = size;

            // Toplam fazla yükseklik = 2 × (size − min); topShare kadarı üste gider.
            float extra = 2f * (size - config.minOrthographicSize);
            float top = config.minOrthographicSize + extra * config.extraHeightTopShare;
            var p = transform.position;
            transform.position = new Vector3(0f, top - size, p.z);
        }
    }
}
