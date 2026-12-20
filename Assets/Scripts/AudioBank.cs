using System.Collections.Generic;
using UnityEngine;

namespace OrchardShift
{
    /// <summary>Loads procedural sound effects and drives ambient audio (wind bed, bird chirps).</summary>
    public sealed class AudioBank
    {
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly AudioSource sfx;
        private readonly AudioSource ambient;
        private readonly AudioSource steps;
        private readonly AudioSource rustle;
        private float birdTimer = 7f;
        private float rustleTarget;

        public AudioBank(GameObject host, float masterVolume)
        {
            sfx = host.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            ambient = host.AddComponent<AudioSource>();
            ambient.playOnAwake = false;
            ambient.loop = true;
            ambient.spatialBlend = 0f;
            ambient.volume = .32f;
            var wind = Load("wind");
            if (wind != null)
            {
                ambient.clip = wind;
                ambient.Play();
            }
            steps = host.AddComponent<AudioSource>();
            steps.playOnAwake = false;
            steps.spatialBlend = 0f;
            rustle = host.AddComponent<AudioSource>();
            rustle.playOnAwake = false;
            rustle.loop = true;
            rustle.spatialBlend = 0f;
            rustle.volume = 0f;
            var rustleClip = Load("rustle");
            if (rustleClip != null)
            {
                rustle.clip = rustleClip;
                rustle.Play();
            }
            AudioListener.volume = masterVolume;
        }

        private AudioClip Load(string name)
        {
            if (clips.TryGetValue(name, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + name);
            clips[name] = clip;
            return clip;
        }

        public void Play(string name, float volumeScale = 1f)
        {
            var clip = Load(name);
            if (clip != null) sfx.PlayOneShot(clip, volumeScale);
        }

        /// <summary>Ambient life: occasional bird chirps while gameplay is unlocked.</summary>
        /// <summary>Footstep with a little pitch variation so strides don't machine-gun.</summary>
        public void PlayStep(float volume)
        {
            var clip = Load("step");
            if (clip == null || steps == null) return;
            steps.pitch = .92f + Random.value * .16f;
            steps.PlayOneShot(clip, volume);
        }

        /// <summary>How loudly the wheat should rustle around the listener (0..1).</summary>
        public void SetRustle(float target) => rustleTarget = Mathf.Clamp01(target);

        public void Tick(float dt, bool playing)
        {
            if (rustle != null)
                rustle.volume = Mathf.MoveTowards(rustle.volume, playing ? rustleTarget * .55f : 0f, dt * 1.4f);
            if (!playing) return;
            birdTimer -= dt;
            if (birdTimer <= 0f)
            {
                birdTimer = 6f + Random.Range(0f, 10f);
                Play("bird", .35f + Random.value * .45f);
            }
        }
    }
}
