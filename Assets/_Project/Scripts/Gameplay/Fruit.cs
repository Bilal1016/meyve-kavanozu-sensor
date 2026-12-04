using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Tek bir meyve: fizik gövdesi + çarpışmada birleşme bildirimi.
    // Collider yarıçapı 0.5; transform ölçeği = çap, böylece görsel ve collider birebir örtüşür.
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Fruit : MonoBehaviour
    {
        [SerializeField] Rigidbody2D body;
        [SerializeField] CircleCollider2D circle;
        [SerializeField] FruitView view;

        MergeSystem mergeSystem;
        MotionHandle scaleMotion, squashMotion;
        float diameter;

        public FruitDefinition Definition { get; private set; }
        public int Level => Definition.Level;
        public Rigidbody2D Body => body;
        public bool IsMerging { get; set; }
        public bool IsSimulated => body.simulated;

        // Bırakılma zamanı; birleşmeyle oluşanlarda -sonsuz (oyun sonu muafiyeti yok).
        public float DropTime { get; private set; }

        // Anlık yarıçap (büyüme animasyonu sırasında küçük olabilir).
        public float CurrentRadius => transform.localScale.x * 0.5f;
        public float TopY => body.position.y + CurrentRadius;

        public void Init(MergeSystem merges) => mergeSystem = merges;

        public void Setup(FruitDefinition def, GameConfig cfg, PhysicsMaterial2D material)
        {
            Definition = def;
            IsMerging = false;
            DropTime = float.NegativeInfinity;
            diameter = cfg.GetRadius(def.Level) * 2f;

            scaleMotion.TryCancel();
            squashMotion.TryCancel();
            transform.localScale = Vector3.one * diameter;
            transform.rotation = Quaternion.identity;

            body.gravityScale = cfg.fruitGravityScale;
            body.linearDamping = cfg.fruitLinearDamping;
            body.angularDamping = cfg.fruitAngularDamping;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = def.Level <= cfg.continuousCollisionMaxLevel
                ? CollisionDetectionMode2D.Continuous
                : CollisionDetectionMode2D.Discrete;
            body.useAutoMass = true; // kütle alanla büyür → büyük meyve ağır
            circle.density = cfg.fruitDensity;
            circle.sharedMaterial = material;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;

            view.Apply(def);
        }

        public void SetSimulated(bool on) => body.simulated = on;

        public void MarkDropped(float time) => DropTime = time;

        // Küçükten tam boya zıplayarak büyüme (birleşme / yeni meyve).
        public void PlayGrow(float fromFactor, float duration)
        {
            scaleMotion.TryCancel();
            var target = Vector3.one * diameter;
            scaleMotion = LMotion.Create(target * fromFactor, target, duration)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(transform)
                .AddTo(gameObject);
        }

        // Squash & stretch: görsel yassılıp uzayarak (elastik) oturur. Yalnızca Visual; collider etkilenmez.
        public void PlaySquash(Vector2 from, float duration)
        {
            squashMotion.TryCancel();
            squashMotion = LMotion.Create(from, Vector2.one, duration)
                .WithEase(Ease.OutElastic)
                .Bind(view, (v, vw) => vw.SetSquash(v))
                .AddTo(gameObject);
        }

        // Görünmez olacak kadar küçülme (sallama sırasında elde tutulan meyve). Collider zaten kapalı.
        public void PlayShrink(float duration)
        {
            scaleMotion.TryCancel();
            scaleMotion = LMotion.Create(transform.localScale, Vector3.zero, duration)
                .WithEase(Ease.InBack)
                .BindToLocalScale(transform)
                .AddTo(gameObject);
        }

        public void OnDespawn()
        {
            scaleMotion.TryCancel();
            squashMotion.TryCancel();
            IsMerging = false;
        }

        void OnCollisionEnter2D(Collision2D c) => TryReportMerge(c);
        void OnCollisionStay2D(Collision2D c) => TryReportMerge(c);

        void TryReportMerge(Collision2D c)
        {
            if (IsMerging || mergeSystem == null) return;
            if (!c.collider.TryGetComponent(out Fruit other)) return;
            if (other.IsMerging || other.Definition != Definition) return;
            // Aynı çarpışmayı iki meyve de görür; yalnızca küçük ID'li bildirir.
            if (!MergeGuard.ShouldReport(GetInstanceID(), other.GetInstanceID())) return;
            mergeSystem.Request(this, other);
        }
    }
}
