using System;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;

namespace MeyveKavanozu.UI
{
    // Oyun logosu: cam kavanoz + içinde meyveler + mercan kapak + "Meyve Kavanozu" yazısı.
    // PlayIntro (Boot): kavanoz düşüp zıplar, meyveler sırayla belirir, kapak kapanır, harfler tek tek
    // "pop" yapar. Idle (ana menü): hafif nefes alma + kapak kıpırdaması. Tümü unscaled zaman.
    public class LogoView : MonoBehaviour
    {
        [SerializeField] RectTransform jar;
        [SerializeField] RectTransform lid;
        [SerializeField] RectTransform[] fruits;
        [SerializeField] TMP_Text title;
        [SerializeField] float letterDelay = 0.045f;
        [SerializeField] float letterPop = 0.32f;

        Vector2 jarPos, lidPos, titlePos;
        float lettersStart = float.NegativeInfinity;
        bool lettersAnimating;

        void Awake()
        {
            jarPos = jar.anchoredPosition;
            lidPos = lid.anchoredPosition;
            titlePos = title.rectTransform.anchoredPosition;
        }

        // Boot girişi; bitince done çağrılır (~1.6 sn).
        public void PlayIntro(Action done)
        {
            var sched = MotionScheduler.UpdateIgnoreTimeScale;
            foreach (var f in fruits) f.localScale = Vector3.zero;
            lid.gameObject.SetActive(false);
            title.maxVisibleCharacters = 0;

            LMotion.Create(jarPos + new Vector2(0f, 1400f), jarPos, 0.6f).WithEase(Ease.OutBounce)
                .WithScheduler(sched).BindToAnchoredPosition(jar).AddTo(gameObject);
            for (int i = 0; i < fruits.Length; i++)
                LMotion.Create(Vector3.zero, Vector3.one, 0.3f).WithEase(Ease.OutBack)
                    .WithDelay(0.35f + i * 0.08f).WithScheduler(sched)
                    .BindToLocalScale(fruits[i]).AddTo(gameObject);

            float lidAt = 0.4f + fruits.Length * 0.08f;
            LMotion.Create(lidPos + new Vector2(0f, 500f), lidPos, 0.35f).WithEase(Ease.OutBack)
                .WithDelay(lidAt).WithScheduler(sched)
                .WithOnComplete(() => SquashJar())
                .Bind(this, (p, self) =>
                {
                    if (!self.lid.gameObject.activeSelf) self.lid.gameObject.SetActive(true);
                    self.lid.anchoredPosition = p;
                })
                .AddTo(gameObject);

            float lettersAt = lidAt + 0.2f;
            LMotion.Create(0f, 1f, lettersAt).WithScheduler(sched)
                .WithOnComplete(() => StartLetters())
                .RunWithoutBinding().AddTo(gameObject);

            float total = lettersAt + title.text.Length * letterDelay + letterPop;
            LMotion.Create(0f, 1f, total).WithScheduler(sched)
                .WithOnComplete(() => done?.Invoke())
                .RunWithoutBinding().AddTo(gameObject);
        }

        // Ana menü: animasyonsuz son hâl + sürekli hafif hareket.
        public void ShowIdle()
        {
            var sched = MotionScheduler.UpdateIgnoreTimeScale;
            LMotion.Create(Vector3.one, new Vector3(1.03f, 0.97f, 1f), 0.9f).WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo).WithScheduler(sched).BindToLocalScale(jar).AddTo(gameObject);
            LMotion.Create(-4f, 4f, 1.3f).WithEase(Ease.InOutSine).WithLoops(-1, LoopType.Yoyo)
                .WithScheduler(sched).Bind(lid, (z, t) => t.localEulerAngles = new Vector3(0f, 0f, z))
                .AddTo(gameObject);
            LMotion.Create(0f, 14f, 1.1f).WithEase(Ease.InOutSine).WithLoops(-1, LoopType.Yoyo)
                .WithScheduler(sched)
                .Bind(this, (y, self) => self.title.rectTransform.anchoredPosition = self.titlePos + new Vector2(0f, y))
                .AddTo(gameObject);
        }

        void SquashJar()
        {
            LMotion.Create(new Vector3(1.12f, 0.88f, 1f), Vector3.one, 0.4f).WithEase(Ease.OutElastic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale).BindToLocalScale(jar).AddTo(gameObject);
        }

        void StartLetters()
        {
            title.maxVisibleCharacters = 99999;
            lettersStart = Time.unscaledTime;
            lettersAnimating = true;
        }

        // Harf harf ölçek: her karakterin dört köşesi kendi merkezine göre OutBack ile büyür.
        void LateUpdate()
        {
            if (!lettersAnimating) return;
            float t = Time.unscaledTime - lettersStart;
            title.ForceMeshUpdate();
            var info = title.textInfo;
            bool allDone = true;
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                float k = Mathf.Clamp01((t - i * letterDelay) / letterPop);
                if (k < 1f) allDone = false;
                float s = EaseOutBack(k);
                var verts = info.meshInfo[ch.materialReferenceIndex].vertices;
                int v = ch.vertexIndex;
                Vector3 c = (verts[v] + verts[v + 2]) * 0.5f;
                for (int j = 0; j < 4; j++) verts[v + j] = c + (verts[v + j] - c) * s;
            }
            title.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            if (allDone)
            {
                lettersAnimating = false;
                title.ForceMeshUpdate();
            }
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
