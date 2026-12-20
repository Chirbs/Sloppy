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
        private float birdTimer = 7f;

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
        public void Tick(float dt, bool playing)
        {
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
