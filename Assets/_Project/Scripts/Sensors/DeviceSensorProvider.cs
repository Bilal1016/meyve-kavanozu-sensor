using System;
using System.Text;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using Gyroscope = UnityEngine.InputSystem.Gyroscope;

namespace MeyveKavanozu.Sensors
{
    // Gerçek cihaz sensörleri (Input System). Sensörler varsayılan olarak KAPALIDIR:
    // InputSystem.EnableDevice ile açılır; .current == null (sensör yok) her yerde ele alınır.
    // Yerçekimi: GravitySensor, yoksa ivmeölçer + alçak geçiren.
    // Sarsma: LinearAccelerationSensor, yoksa ivmeölçer + yüksek geçiren.
    public sealed class DeviceSensorProvider : ISensorProvider
    {
        const float SamplingHz = 60f;

        readonly Func<ShakeSettings> settings;
        readonly LowPassFilter gravityFilter = new LowPassFilter(0.15f);
        readonly HighPassFilter linearFilter = new HighPassFilter(0.3f);

        GravitySensor gravitySensor;
        LinearAccelerationSensor linearSensor;
        Accelerometer accelerometer;
        Gyroscope gyroscope;

        public string Name => "Cihaz";
        public bool IsEnabled { get; private set; }
        public bool HasTilt => gravitySensor != null || accelerometer != null;
        public bool HasShake => linearSensor != null || accelerometer != null;
        public bool HasGyro => gyroscope != null;

        public Vector3 RawGravity { get; private set; }
        public Vector2 Gravity { get; private set; }
        public Vector2 LinearAcceleration { get; private set; }
        public float AngularVelocityZ { get; private set; }
        public float UnitScale { get; private set; } = 1f;
        public string SourceInfo { get; private set; } = "-";

        public DeviceSensorProvider(Func<ShakeSettings> settings) => this.settings = settings;

        public void Enable()
        {
            if (IsEnabled) return;
            var s = settings();

            gravitySensor = TryEnable(GravitySensor.current);
            linearSensor = TryEnable(LinearAccelerationSensor.current);
            // İvmeölçer yalnızca yedek olarak gerektiğinde açılır.
            if (gravitySensor == null || linearSensor == null)
                accelerometer = TryEnable(Accelerometer.current);
            gyroscope = s.useGyroTorque ? TryEnable(Gyroscope.current) : null;

            gravityFilter.Reset();
            linearFilter.Reset();
            IsEnabled = true;
            SourceInfo = BuildSourceInfo();
            Debug.Log($"[Sensors] Açıldı: {SourceInfo}");
        }

        public void Disable()
        {
            if (!IsEnabled) return;
            TryDisable(gravitySensor);
            TryDisable(linearSensor);
            TryDisable(accelerometer);
            TryDisable(gyroscope);
            gravitySensor = null;
            linearSensor = null;
            accelerometer = null;
            gyroscope = null;
            IsEnabled = false;
            Gravity = LinearAcceleration = Vector2.zero;
            AngularVelocityZ = 0f;
            Debug.Log("[Sensors] Kapatıldı (pil tasarrufu).");
        }

        public void Tick(float dt)
        {
            if (!IsEnabled) return;
            var s = settings();
            gravityFilter.TimeConstant = s.gravityLowPassTau;
            linearFilter.TimeConstant = s.linearHighPassTau;

            Vector3 accel = accelerometer != null ? accelerometer.acceleration.ReadValue() : Vector3.zero;

            Vector3 g = gravitySensor != null
                ? gravitySensor.gravity.ReadValue()
                : accelerometer != null ? gravityFilter.Update(accel, dt) : Vector3.zero;

            Vector3 lin = linearSensor != null
                ? linearSensor.acceleration.ReadValue()
                : accelerometer != null ? linearFilter.Update(accel, dt) : Vector3.zero;

            // Birim güvenliği: m/s² gelirse g'ye çevir (yerçekimi büyüklüğünden anlaşılır).
            float m = g.magnitude;
            if (m > 0.05f) UnitScale = SensorMath.UnitScale(m);
            g *= UnitScale;
            lin *= UnitScale;

            var axes = s.CurrentAxes;
            g = SensorMath.Correct(g, axes.invertX, axes.invertY);
            lin = SensorMath.Correct(lin, axes.invertX, axes.invertY);

            RawGravity = g;
            Gravity = new Vector2(g.x, g.y);
            LinearAcceleration = new Vector2(lin.x, lin.y);
            AngularVelocityZ = gyroscope != null ? gyroscope.angularVelocity.ReadValue().z : 0f;
        }

        static T TryEnable<T>(T device) where T : Sensor
        {
            if (device == null) return null;
            try
            {
                if (!device.enabled) InputSystem.EnableDevice(device);
                if (!device.enabled) return null;
                try { device.samplingFrequency = SamplingHz; }
                catch (Exception) { /* bazı cihazlar frekans ayarını desteklemez */ }
                return device;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Sensors] {typeof(T).Name} açılamadı: {e.Message}");
                return null;
            }
        }

        static void TryDisable(Sensor device)
        {
            if (device == null || !device.added) return;
            try { InputSystem.DisableDevice(device); }
            catch (Exception) { /* cihaz bu arada kaldırılmış olabilir */ }
        }

        string BuildSourceInfo()
        {
            var sb = new StringBuilder();
            sb.Append("eğim=").Append(gravitySensor != null ? "GravitySensor" : accelerometer != null ? "Accelerometer+LowPass" : "YOK");
            sb.Append(", sarsma=").Append(linearSensor != null ? "LinearAcceleration" : accelerometer != null ? "Accelerometer+HighPass" : "YOK");
            sb.Append(", jiroskop=").Append(gyroscope != null ? "var" : "yok");
            return sb.ToString();
        }
    }
}
