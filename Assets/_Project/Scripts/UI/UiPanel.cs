using System;
using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Core;
using UnityEngine;

namespace MeyveKavanozu.UI
{
    // Açılıp kapanan panel: arka plan karartması fade, panel zıplayarak (Pop) ya da alttan kayarak (Slide)
    // gelir. Unscaled zaman (duraklatmada da çalışır). Kapalıyken root pasif; bu bileşen hep aktif kalır.
    public class UiPanel : MonoBehaviour
    {
        public enum Style { Pop, Slide }

        [SerializeField] CanvasGroup root;     // karartma + içerik (dokunuşları da engeller)
        [SerializeField] RectTransform panel;  // animasyonlu kutu
        [SerializeField] Style style = Style.Pop;
        [SerializeField] UiSignals.Panel signal;

        MotionHandle fade, move;

        public bool IsOpen { get; private set; }
        public event Action Opened, Closed;

        void Awake()
        {
            if (!IsOpen) root.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            root.gameObject.SetActive(true);
            root.interactable = true;
            root.blocksRaycasts = true;
            Cancel();
            fade = LMotion.Create(0f, 1f, 0.2f).WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAlpha(root).AddTo(gameObject);
            if (style == Style.Pop)
                move = LMotion.Create(Vector3.one * 0.6f, Vector3.one, 0.42f).WithEase(Ease.OutBack)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale).BindToLocalScale(panel).AddTo(gameObject);
            else
            {
                panel.localScale = Vector3.one;
                move = LMotion.Create(new Vector2(0f, -1400f), Vector2.zero, 0.45f).WithEase(Ease.OutBack)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale).BindToAnchoredPosition(panel).AddTo(gameObject);
            }
            UiSignals.RaisePanelOpened(signal);
            Opened?.Invoke();
        }

        public void Close(Action onClosed = null)
        {
            if (!IsOpen) return;
            IsOpen = false;
            root.interactable = false;
            Cancel();
            fade = LMotion.Create(root.alpha, 0f, 0.16f).WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    root.gameObject.SetActive(false);
                    onClosed?.Invoke();
                })
                .BindToAlpha(root).AddTo(gameObject);
            move = LMotion.Create(panel.localScale, Vector3.one * 0.85f, 0.16f).WithEase(Ease.InQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale).BindToLocalScale(panel).AddTo(gameObject);
            UiSignals.RaisePanelClosed(signal);
            Closed?.Invoke();
        }

        void Cancel()
        {
            fade.TryCancel();
            move.TryCancel();
        }
    }
}
