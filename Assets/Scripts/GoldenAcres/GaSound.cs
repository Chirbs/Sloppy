using System;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>
    /// Procedural ambience ported from farm_html/src/farm/sound.ts:
    /// looping low-passed wind noise, scheduled bird chirps and soft chimes.
    /// </summary>
    public sealed class GaSound : MonoBehaviour
    {
        private AudioSource wind;
        private AudioSource birds;
        private AudioSource sfx;
        private AudioClip chirpClip;
        private AudioClip chimeClip;
        private AudioClip harvestClip;
        private AudioClip rustleClip;
        private readonly System.Random rng = new System.Random(1234);
        private float birdTimer = 1.2f;
        private float windVolume;

        public bool Muted { get; private set; }

        public static GaSound Install(Transform parent)
        {
            var go = new GameObject("FarmSound");
            go.transform.SetParent(parent, false);
            var sound = go.AddComponent<GaSound>();
            return sound;
        }

        private void Awake()
        {
            wind = gameObject.AddComponent<AudioSource>();
            wind.loop = true;
            wind.volume = 0f;
            wind.clip = MakeWindClip();
            birds = gameObject.AddComponent<AudioSource>();
            sfx = gameObject.AddComponent<AudioSource>();
            chirpClip = MakeChirpClip();
            chimeClip = MakeChimeClip(false);
            harvestClip = MakeChimeClip(true);
            rustleClip = MakeRustleClip();
            wind.Play();
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
        }

        private void Update()
        {
            float target = Muted ? 0f : 0.37f;
            windVolume = Mathf.Lerp(windVolume, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            wind.volume = windVolume;
            if (Muted) return;
            birdTimer -= Time.deltaTime;
            if (birdTimer <= 0f)
            {
                birds.pitch = 0.74f + (float)rng.NextDouble() * 0.56f;
                birds.PlayOneShot(chirpClip, 0.55f);
                birdTimer = 3.8f + (float)rng.NextDouble() * 7.2f;
            }
        }

        public void Chime(bool harvest)
        {
            if (Muted) return;
            sfx.PlayOneShot(harvest ? harvestClip : chimeClip, 0.8f);
        }

        public void Rustle()
        {
            if (Muted) return;
            sfx.PlayOneShot(rustleClip, 0.5f);
        }

        private const int SampleRate = 44100;

        private AudioClip MakeWindClip()
        {
            int length = SampleRate * 4;
            var data = new float[length];
            float value = 0f;
            var local = new System.Random(77);
            for (int i = 0; i < length; i++)
            {
                value = 0.973f * value + ((float)local.NextDouble() * 2f - 1f) * 0.065f;
                float edge = Mathf.Min(1f, Mathf.Min(i / 930f, (length - i) / 930f));
                data[i] = value * edge * 1.6f;
            }
            var clip = AudioClip.Create("Wind", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void AddNote(float[] buffer, float start, float freqStart, float freqEnd, float gain, float duration, bool triangle)
        {
            int startSample = Mathf.RoundToInt(start * SampleRate);
            int count = Mathf.RoundToInt(duration * SampleRate);
            float phase = 0f;
            float attack = Mathf.Min(0.025f, duration * 0.22f);
            for (int i = 0; i < count; i++)
            {
                int index = startSample + i;
                if (index >= buffer.Length) break;
                float t = i / (float)SampleRate;
                float glide = Mathf.Clamp01(t / (duration * 0.86f));
                float freq = freqStart * Mathf.Pow(freqEnd / freqStart, glide);
                phase += freq / SampleRate * Mathf.PI * 2f;
                float env;
                if (t < attack) env = 0.0001f + (gain - 0.0001f) * (t / attack);
                else env = gain * Mathf.Exp(-3f * (t - attack) / Mathf.Max(duration - attack, 0.001f));
                float sample;
                if (triangle)
                {
                    sample = Mathf.Sin(phase) - Mathf.Sin(phase * 3f) / 9f + Mathf.Sin(phase * 5f) / 25f;
                    sample *= 1.1f;
                }
                else
                {
                    sample = Mathf.Sin(phase);
                }
                buffer[index] += sample * env;
            }
        }

        private AudioClip MakeChirpClip()
        {
            var buffer = new float[Mathf.RoundToInt(0.85f * SampleRate)];
            float pitch = 1800f;
            for (int i = 0; i < 3; i++)
            {
                float f0 = pitch * (1f + i * 0.09f);
                AddNote(buffer, i * 0.23f, f0, f0 * 1.29f, (0.063f - i * 0.013f) * 6f, 0.148f, false);
            }
            var clip = AudioClip.Create("Chirp", buffer.Length, 1, SampleRate, false);
            clip.SetData(buffer, 0);
            return clip;
        }

        private AudioClip MakeChimeClip(bool harvest)
        {
            var buffer = new float[Mathf.RoundToInt(0.4f * SampleRate)];
            if (harvest)
            {
                AddNote(buffer, 0f, 525f, 524f, 0.5f, 0.17f, true);
                AddNote(buffer, 0.085f, 784f, 779f, 0.42f, 0.22f, true);
            }
            else
            {
                AddNote(buffer, 0f, 392f, 362f, 0.5f, 0.17f, true);
            }
            var clip = AudioClip.Create(harvest ? "HarvestChime" : "Chime", buffer.Length, 1, SampleRate, false);
            clip.SetData(buffer, 0);
            return clip;
        }

        private AudioClip MakeRustleClip()
        {
            int length = Mathf.RoundToInt(0.16f * SampleRate);
            var data = new float[length];
            float value = 0f;
            var local = new System.Random(41);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                value = 0.55f * value + ((float)local.NextDouble() * 2f - 1f) * 0.5f;
                float env = Mathf.Exp(-t * 22f) * Mathf.Min(1f, t / 0.012f);
                data[i] = value * env * 0.5f;
            }
            var clip = AudioClip.Create("Rustle", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
