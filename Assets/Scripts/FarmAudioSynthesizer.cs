using UnityEngine;

namespace VerticalFarmingXR
{
    /// <summary>
    /// Generates clean procedural AudioClips at runtime (water trickle, mist hiss,
    /// fan/wind hum, lifter motor + chime, drone buzz, harvest pop) so spatial 3D
    /// audio works out of the box with zero external audio asset dependencies.
    /// </summary>
    public static class FarmAudioSynthesizer
    {
        public static AudioClip CreateHumClip(string name, float baseFreq, float noiseAmt, float duration = 2.0f)
        {
            int sr = 22050;
            int len = Mathf.RoundToInt(sr * duration);
            float[] data = new float[len];
            var rng = new System.Random(name.GetHashCode());
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float tone = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.45f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 2f * t) * 0.2f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.08f);
                data[i] = Mathf.Clamp((tone + lp * noiseAmt) * 0.35f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip CreateChimeClip(string name, float f1 = 660f, float f2 = 880f, float duration = 0.55f)
        {
            int sr = 22050;
            int len = Mathf.RoundToInt(sr * duration);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float freq = (t < duration * 0.45f) ? f1 : f2;
                float env = Mathf.Exp(-t * 5.2f) * Mathf.Clamp01(t * 60f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
