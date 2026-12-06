using System;

namespace MeyveKavanozu.Audio
{
    // Ses matematiği (saf C#, test edilebilir).
    public static class AudioMath
    {
        public const float SilenceDb = -80f;

        // 0..1 kaydırıcı değeri → mixer desibeli (logaritmik; 0 = sessiz).
        public static float VolumeToDb(float volume)
        {
            if (volume <= 0.0001f) return SilenceDb;
            return (float)(20.0 * Math.Log10(Math.Min(volume, 1f)));
        }

        // Birleşmede seviye yükseldikçe perde yarım ses adımlarıyla yükselir.
        public static float LevelPitch(int level, float semitonesPerLevel)
            => (float)Math.Pow(2.0, Math.Max(0, level) * semitonesPerLevel / 12.0);
    }
}
