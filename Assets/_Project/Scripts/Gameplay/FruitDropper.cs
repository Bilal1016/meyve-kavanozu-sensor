using System;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MeyveKavanozu.Gameplay
{
    // Nişan + bırakma: dokun (Editor'da tıkla), yatay sürükle, bırakınca meyve düşer.
    // Pointer.current dokunmatik ekranı da fareyi de kapsar → tek kod.
    public class FruitDropper : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] GameManager game;
        [SerializeField] FruitFactory factory;
        [SerializeField] AimLine aimLine;
        [SerializeField] Camera cam;

        FruitQueue queue;
        Fruit held;
        bool firstSpawn = true;
        bool aiming;
        bool heldHidden;
        float aimX;
        float nextSpawnTime;

        // Görevler (Faz 2) bu olayı dinler: bırakılan meyvenin seviyesi.
        public event Action<int> OnDrop;
        // Sıradaki meyve değişti (UI).
        public event Action<int> OnNextChanged;

        public int NextLevel => queue.Next;

        void Awake()
        {
            queue = new FruitQueue(config.maxSpawnLevel);
            aimX = config.jarCenterX;
        }

        void Start() => SpawnHeld();

        void Update()
        {
            if (game.State != GameState.Playing)
            {
                aiming = false;
                aimLine.Hide();
                // Sallamada kapak elde tutulan meyveyle aynı yükseklikte: meyve küçülerek saklanır.
                if (game.State == GameState.ShakeMode && held != null && !heldHidden)
                {
                    heldHidden = true;
                    held.PlayShrink(0.15f);
                }
                return;
            }

            if (heldHidden)
            {
                heldHidden = false;
                if (held != null) held.PlayGrow(0.2f, config.spawnGrowDuration);
            }

            if (held == null && Time.time >= nextSpawnTime)
                SpawnHeld();

            HandlePointer();

            if (held != null)
            {
                var p = new Vector2(aimX, config.AimY);
                held.transform.position = p;
                held.Body.position = p;
                aimLine.Show(p + Vector2.down * held.CurrentRadius);
            }
            else
            {
                aimLine.Hide();
            }
        }

        void HandlePointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            Vector2 screen = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame && IsInPlayArea(screen) && !IsOverUI() && !DevOverlay.Contains(screen))
                aiming = true;

            if (!aiming) return;

            aimX = ClampX(ScreenToWorldX(screen));

            if (pointer.press.wasReleasedThisFrame)
            {
                aiming = false;
                Drop();
            }
        }

        void SpawnHeld()
        {
            int level = firstSpawn ? queue.Current : queue.Advance();
            firstSpawn = false;
            aimX = ClampX(aimX, level);
            held = factory.Spawn(level, new Vector2(aimX, config.AimY), simulated: false);
            held.PlayGrow(0.2f, config.spawnGrowDuration);
            OnNextChanged?.Invoke(queue.Next);
        }

        void Drop()
        {
            if (held == null) return;
            held.SetSimulated(true);
            held.MarkDropped(Time.time);
            int level = held.Level;
            held = null;
            nextSpawnTime = Time.time + config.dropCooldown;
            OnDrop?.Invoke(level);
        }

        // Meyve kavanoz duvarlarının dışına bırakılamaz: merkez, iç kenarlardan yarıçap kadar içeride kalır.
        float ClampX(float x) => ClampX(x, held != null ? held.Level : queue.Current);

        float ClampX(float x, int level)
        {
            float r = config.GetRadius(level);
            return Mathf.Clamp(x, config.JarInnerLeft + r, config.JarInnerRight - r);
        }

        bool IsInPlayArea(Vector2 screen) => screen.x <= Screen.width * config.playAreaWidthShare;

        static bool IsOverUI() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        float ScreenToWorldX(Vector2 screen) =>
            cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z)).x;

        // Test/Editor yardımcısı: verilen x'ten hemen bırakır (bekleme süresini atlar).
        public void DebugDropAt(float x)
        {
            if (game.State != GameState.Playing) return;
            if (held == null) SpawnHeld();
            aimX = ClampX(x);
            var p = new Vector2(aimX, config.AimY);
            held.transform.position = p;
            held.Body.position = p;
            Drop();
        }
    }
}
