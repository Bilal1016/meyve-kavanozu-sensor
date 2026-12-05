using System;
using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Sahne geçişi: ekran ortasından iç içe üç şeker renkli daire büyüyerek ekranı kapatır,
    // sahne yüklenir, daireler ters sırayla küçülerek yeni sahneyi açar.
    // Sahneler arası yaşar (DontDestroyOnLoad); ilk ihtiyaçta kendini kurar, böylece Game sahnesi
    // Editor'da doğrudan açılsa da çalışır.
    public class SceneTransition : MonoBehaviour, SceneLoader.ITransition
    {
        const float CoverTime = 0.38f, RevealTime = 0.42f, Stagger = 0.07f;

        RectTransform[] circles;
        Image blocker;
        float coverScale;
        public bool IsBusy { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterFactory() => SceneLoader.TransitionFactory = Create;

        static SceneLoader.ITransition Create()
        {
            var theme = UiTheme.Load();
            if (theme == null || theme.circleWhite == null) return null;
            var go = new GameObject("SceneTransition", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var t = go.AddComponent<SceneTransition>();
            t.Build(theme);
            return t;
        }

        void Build(UiTheme theme)
        {
            // Geçiş sırasında dokunuşları yutan görünmez katman
            var b = new GameObject("Blocker", typeof(RectTransform)).GetComponent<RectTransform>();
            b.SetParent(transform, false);
            b.anchorMin = Vector2.zero; b.anchorMax = Vector2.one; b.offsetMin = b.offsetMax = Vector2.zero;
            blocker = b.gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            blocker.enabled = false;

            // Dıştan içe: pembe, turuncu, krem (en son kapanan krem; yeni sahne kremden açılır)
            var colors = new[] { theme.candy[0], theme.candy[1], theme.cream };
            circles = new RectTransform[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var rt = new GameObject($"Circle{i}", typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(transform, false);
                rt.sizeDelta = new Vector2(200f, 200f);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = theme.circleWhite;
                img.color = colors[i];
                img.raycastTarget = false;
                rt.localScale = Vector3.zero;
                circles[i] = rt;
            }
        }

        public void Play(Action midpoint)
        {
            IsBusy = true;
            blocker.enabled = true;
            // Ekran köşegenini kaplayacak ölçek (canvas biriminde)
            var size = ((RectTransform)transform).rect.size;
            coverScale = size.magnitude / 200f * 1.05f;
            for (int i = 0; i < circles.Length; i++)
            {
                var rt = circles[i];
                var m = LMotion.Create(Vector3.zero, Vector3.one * coverScale, CoverTime)
                    .WithEase(Ease.InOutCubic)
                    .WithDelay(i * Stagger, DelayType.FirstLoop, skipValuesDuringDelay: true)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale);
                if (i == circles.Length - 1)
                    m = m.WithOnComplete(() => { midpoint(); Reveal(); });
                m.BindToLocalScale(rt).AddTo(gameObject);
            }
        }

        void Reveal()
        {
            // Yeni sahnenin ilk karesi çizilsin diye bir kare beklenir (delay), sonra açılır.
            for (int i = 0; i < circles.Length; i++)
            {
                var rt = circles[circles.Length - 1 - i];
                var m = LMotion.Create(Vector3.one * coverScale, Vector3.zero, RevealTime)
                    .WithEase(Ease.InOutCubic)
                    .WithDelay(0.05f + i * Stagger, DelayType.FirstLoop, skipValuesDuringDelay: true)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale);
                if (i == circles.Length - 1)
                    m = m.WithOnComplete(() => { IsBusy = false; blocker.enabled = false; });
                m.BindToLocalScale(rt).AddTo(gameObject);
            }
        }
    }
}
