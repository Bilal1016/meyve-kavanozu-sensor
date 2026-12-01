using System.Collections.Generic;
using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Kesikli nişan çizgisi: alt alta dizilmiş ince dikdörtgenler.
    // Meyvenin altından ilk çarpılan yüzeye (meyve ya da taban) kadar uzanır.
    public class AimLine : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Sprite dashSprite;
        [SerializeField] Color color = new Color(0.3f, 0.3f, 0.4f, 0.55f);
        [SerializeField] int maxDashes = 48;

        readonly List<SpriteRenderer> dashes = new List<SpriteRenderer>();

        void Awake()
        {
            for (int i = 0; i < maxDashes; i++)
            {
                var go = new GameObject("Dash");
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(config.dashWidth, config.dashLength, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dashSprite;
                sr.color = color;
                sr.sortingOrder = -1;
                go.SetActive(false);
                dashes.Add(sr);
            }
        }

        public void Show(Vector2 from)
        {
            float maxDist = from.y - config.JarFloorY;
            var hit = Physics2D.Raycast(from, Vector2.down, maxDist);
            float length = hit.collider != null ? hit.distance : maxDist;

            float step = config.dashLength + config.dashGap;
            int count = Mathf.Min(dashes.Count, Mathf.FloorToInt((length + config.dashGap) / step));
            for (int i = 0; i < dashes.Count; i++)
            {
                bool on = i < count;
                dashes[i].gameObject.SetActive(on);
                if (on)
                    dashes[i].transform.position = new Vector3(from.x, from.y - i * step - config.dashLength * 0.5f, 0f);
            }
        }

        public void Hide()
        {
            foreach (var d in dashes) d.gameObject.SetActive(false);
        }
    }
}
