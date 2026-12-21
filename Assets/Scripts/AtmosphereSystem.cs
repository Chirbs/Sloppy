using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrchardShift
{
    /// <summary>
    /// Photo-reference atmosphere system. One key ([T]) cycles the six lighting
    /// moods from the reference sheet — golden hour, morning fog, crisp midday,
    /// nordic overcast, dusk with headlamps, after-rain wet fields — and one key
    /// ([V]) cycles the camera looks: normal, bodycam wide-angle, vintage 35mm
    /// and an agrotech tint. Everything is driven through the sun, sky, fog,
    /// ambient and the global volume, so no scene reload is needed.
    /// </summary>
    public sealed class AtmosphereSystem : MonoBehaviour
    {
        public enum Preset
        {
            GoldenHour = 0,
            MorningFog = 1,
            Midday = 2,
            Overcast = 3,
            Dusk = 4,
            AfterRain = 5
        }

        public enum Filter
        {
            Normal = 0,
            Bodycam = 1,
            Vintage = 2,
            ArTint = 3
        }

        private sealed class PresetData
        {
            public string Name;
            public Vector2 SunEuler; // x = elevation, y = azimuth
        public Color SunColor;
        public float SunIntensity;
        public float FillIntensity;
        public Color FogColor;
            public float FogDensity;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public float SkyExposure;
            public Color SkyTint;
            public float Exposure;
            public float Contrast;
            public float Saturation;
            public float BloomIntensity;
            public float BloomThreshold;
            public float Vignette;
            public float Grain;
            public bool Headlights;
            public bool WetGround;
        }

        private sealed class FilterData
        {
            public string Name;
            public float Fov;
            public float Panini;
            public float Grain;
            public float Vignette;
            public float Chromatic;
            public float SaturationDelta;
            public float ContrastDelta;
            public float HueShift;
            public float WhiteTemp;
            public float WhiteTint;
        }

        private static readonly PresetData[] Presets =
        {
            new PresetData
            {
                Name = "ЗОЛОТОЙ ЧАС",
                SunEuler = new Vector2(9f, -32f),
                SunColor = new Color(1f, .82f, .60f),
                SunIntensity = 3.0f,
                FillIntensity = .28f,
                FogColor = new Color(.88f, .80f, .66f),
                FogDensity = .0012f,
                AmbientSky = new Color(.55f, .62f, .70f),
                AmbientEquator = new Color(.82f, .74f, .60f),
                AmbientGround = new Color(.32f, .26f, .18f),
                SkyExposure = 1.15f,
                SkyTint = Color.white,
                Exposure = .12f,
                Contrast = 12f,
                Saturation = 12f,
                BloomIntensity = .38f,
                BloomThreshold = .82f,
                Vignette = .22f,
                Grain = .06f,
                Headlights = false,
                WetGround = false
            },
            new PresetData
            {
                Name = "УТРЕННИЙ ТУМАН",
                SunEuler = new Vector2(7f, -20f),
                SunColor = new Color(1f, .93f, .80f),
                SunIntensity = 1.5f,
                FillIntensity = .22f,
                FogColor = new Color(.86f, .87f, .84f),
                FogDensity = .006f,
                AmbientSky = new Color(.72f, .76f, .80f),
                AmbientEquator = new Color(.78f, .78f, .72f),
                AmbientGround = new Color(.42f, .40f, .34f),
                SkyExposure = .95f,
                SkyTint = new Color(.92f, .94f, .96f),
                Exposure = -.05f,
                Contrast = 4f,
                Saturation = 2f,
                BloomIntensity = .22f,
                BloomThreshold = .9f,
                Vignette = .12f,
                Grain = .05f,
                Headlights = false,
                WetGround = true
            },
            new PresetData
            {
                Name = "СОЛНЕЧНЫЙ ПОЛДЕНЬ",
                SunEuler = new Vector2(56f, -18f),
                SunColor = new Color(1f, .97f, .92f),
                SunIntensity = 3.4f,
                FillIntensity = .18f,
                FogColor = new Color(.78f, .84f, .92f),
                FogDensity = .0006f,
                AmbientSky = new Color(.62f, .72f, .86f),
                AmbientEquator = new Color(.80f, .78f, .68f),
                AmbientGround = new Color(.36f, .32f, .24f),
                SkyExposure = 1.05f,
                SkyTint = Color.white,
                Exposure = 0f,
                Contrast = 8f,
                Saturation = 8f,
                BloomIntensity = .18f,
                BloomThreshold = .9f,
                Vignette = .10f,
                Grain = .03f,
                Headlights = false,
                WetGround = false
            },
            new PresetData
            {
                Name = "ПАСМУРНЫЙ СЕВЕР",
                SunEuler = new Vector2(30f, -40f),
                SunColor = new Color(.84f, .88f, .94f),
                SunIntensity = .9f,
                FillIntensity = .34f,
                FogColor = new Color(.62f, .66f, .70f),
                FogDensity = .0025f,
                AmbientSky = new Color(.58f, .62f, .68f),
                AmbientEquator = new Color(.60f, .62f, .62f),
                AmbientGround = new Color(.30f, .30f, .28f),
                SkyExposure = .85f,
                SkyTint = new Color(.82f, .86f, .90f),
                Exposure = -.15f,
                Contrast = 6f,
                Saturation = -14f,
                BloomIntensity = .10f,
                BloomThreshold = .95f,
                Vignette = .18f,
                Grain = .07f,
                Headlights = false,
                WetGround = true
            },
            new PresetData
            {
                Name = "СУМРАК · ФАРЫ",
                SunEuler = new Vector2(2.5f, -30f),
                SunColor = new Color(1f, .55f, .32f),
                SunIntensity = .35f,
                FillIntensity = .05f,
                FogColor = new Color(.22f, .28f, .38f),
                FogDensity = .0018f,
                AmbientSky = new Color(.18f, .24f, .36f),
                AmbientEquator = new Color(.30f, .28f, .30f),
                AmbientGround = new Color(.10f, .09f, .08f),
                SkyExposure = .55f,
                SkyTint = new Color(.55f, .62f, .78f),
                Exposure = .22f,
                Contrast = 10f,
                Saturation = 6f,
                BloomIntensity = .65f,
                BloomThreshold = .7f,
                Vignette = .30f,
                Grain = .08f,
                Headlights = true,
                WetGround = false
            },
            new PresetData
            {
                Name = "ПОСЛЕ ДОЖДЯ",
                SunEuler = new Vector2(18f, -25f),
                SunColor = new Color(.92f, .95f, .98f),
                SunIntensity = 1.4f,
                FillIntensity = .24f,
                FogColor = new Color(.80f, .84f, .86f),
                FogDensity = .002f,
                AmbientSky = new Color(.66f, .74f, .82f),
                AmbientEquator = new Color(.74f, .76f, .72f),
                AmbientGround = new Color(.34f, .34f, .30f),
                SkyExposure = 1.0f,
                SkyTint = new Color(.94f, .97f, 1f),
                Exposure = -.05f,
                Contrast = 9f,
                Saturation = 6f,
                BloomIntensity = .30f,
                BloomThreshold = .85f,
                Vignette = .16f,
                Grain = .05f,
                Headlights = false,
                WetGround = true
            }
        };

        private static readonly FilterData[] Filters =
        {
            new FilterData
            {
                Name = "ОБЫЧНАЯ",
                Fov = 75f,
                Panini = .12f,
                Grain = 0f,
                Vignette = 0f,
                Chromatic = 0f,
                SaturationDelta = 0f,
                ContrastDelta = 0f,
                HueShift = 0f,
                WhiteTemp = 0f,
                WhiteTint = 0f
            },
            new FilterData
            {
                Name = "БОДИКАМ · ШИРОКИЙ УГОЛ",
                Fov = 88f,
                Panini = .38f,
                Grain = .06f,
                Vignette = .14f,
                Chromatic = .12f,
                SaturationDelta = 4f,
                ContrastDelta = 4f,
                HueShift = 0f,
                WhiteTemp = 4f,
                WhiteTint = 2f
            },
            new FilterData
            {
                Name = "ВИНТАЖ 35 ММ",
                Fov = 52f,
                Panini = .05f,
                Grain = .30f,
                Vignette = .24f,
                Chromatic = .22f,
                SaturationDelta = -22f,
                ContrastDelta = 10f,
                HueShift = 0f,
                WhiteTemp = 28f,
                WhiteTint = 12f
            },
            new FilterData
            {
                Name = "АГРОТЕХ · ТИНТ",
                Fov = 75f,
                Panini = .12f,
                Grain = 0f,
                Vignette = 0f,
                Chromatic = 0f,
                SaturationDelta = 10f,
                ContrastDelta = 6f,
                HueShift = 18f,
                WhiteTemp = -6f,
                WhiteTint = 6f
            }
        };

        private Light sun;
        private Light fill;
        private Material sky;
        private Volume volume;
        private Camera playerCamera;
        private List<Light> headlights = new List<Light>();
        private List<Material> groundMaterials = new List<Material>();
        private readonly List<float> groundBaseSmoothness = new List<float>();
        private int presetIndex;
        private int filterIndex;

        public string PresetName => Presets[presetIndex].Name;
        public string FilterName => Filters[filterIndex].Name;
        public int PresetIndex => presetIndex;
        public int FilterIndex => filterIndex;

        public void Initialize(Light sunLight, Material skyMaterial, Volume vol, Camera camera,
            List<Light> headlightList, List<Material> groundList, Light fillLight = null)
        {
            sun = sunLight;
            fill = fillLight;
            sky = skyMaterial;
            volume = vol;
            playerCamera = camera;
            headlights = headlightList ?? new List<Light>();
            groundMaterials = groundList ?? new List<Material>();
            groundBaseSmoothness.Clear();
            foreach (var material in groundMaterials)
            {
                if (material != null && material.HasProperty("_Smoothness"))
                    groundBaseSmoothness.Add(material.GetFloat("_Smoothness"));
                else
                    groundBaseSmoothness.Add(.08f);
            }
            ApplyPreset();
            ApplyFilter();
        }

        public void CyclePreset()
        {
            presetIndex = (presetIndex + 1) % Presets.Length;
            ApplyPreset();
            ApplyFilter();
        }

        public void CycleFilter()
        {
            filterIndex = (filterIndex + 1) % Filters.Length;
            ApplyFilter();
        }

        public void SetPreset(int index)
        {
            presetIndex = Mathf.Clamp(index, 0, Presets.Length - 1);
            ApplyPreset();
            ApplyFilter();
        }

        public void SetFilter(int index)
        {
            filterIndex = Mathf.Clamp(index, 0, Filters.Length - 1);
            ApplyFilter();
        }

        private void ApplyPreset()
        {
            var preset = Presets[presetIndex];
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(preset.SunEuler.x, preset.SunEuler.y, 0f);
                sun.color = preset.SunColor;
                sun.intensity = preset.SunIntensity;
                var glare = FindAnyObjectByType<SunGlare>();
                if (glare != null)
                    glare.transform.position = -sun.transform.forward * 420f;
            }
            if (fill != null) fill.intensity = preset.FillIntensity;
            if (sky != null)
            {
                sky.SetFloat("_Exposure", preset.SkyExposure);
                sky.SetColor("_Tint", preset.SkyTint);
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = preset.FogColor;
            RenderSettings.fogDensity = preset.FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = preset.AmbientSky;
            RenderSettings.ambientEquatorColor = preset.AmbientEquator;
            RenderSettings.ambientGroundColor = preset.AmbientGround;
            foreach (var headlight in headlights)
            {
                if (headlight != null) headlight.enabled = preset.Headlights;
            }
            for (int i = 0; i < groundMaterials.Count; i++)
            {
                var material = groundMaterials[i];
                if (material == null || !material.HasProperty("_Smoothness")) continue;
                float baseValue = i < groundBaseSmoothness.Count ? groundBaseSmoothness[i] : .08f;
                material.SetFloat("_Smoothness", preset.WetGround ? Mathf.Max(baseValue, .62f) : baseValue);
            }
            if (volume == null || volume.profile == null) return;
            var profile = volume.profile;
            if (profile.TryGet(out ColorAdjustments color))
            {
                color.postExposure.Override(preset.Exposure);
                color.contrast.Override(preset.Contrast);
                color.saturation.Override(preset.Saturation);
            }
            if (profile.TryGet(out Bloom bloom))
            {
                bloom.intensity.Override(preset.BloomIntensity);
                bloom.threshold.Override(preset.BloomThreshold);
            }
            if (profile.TryGet(out Vignette vignette))
                vignette.intensity.Override(preset.Vignette);
            if (profile.TryGet(out FilmGrain grain))
                grain.intensity.Override(preset.Grain);
        }

        private void ApplyFilter()
        {
            var preset = Presets[presetIndex];
            var filter = Filters[filterIndex];
            if (playerCamera != null)
                playerCamera.fieldOfView = filter.Fov;
            if (volume == null || volume.profile == null) return;
            var profile = volume.profile;
            if (profile.TryGet(out ColorAdjustments color))
            {
                color.saturation.Override(preset.Saturation + filter.SaturationDelta);
                color.contrast.Override(preset.Contrast + filter.ContrastDelta);
                color.hueShift.Override(filter.HueShift);
            }
            if (profile.TryGet(out Vignette vignette))
                vignette.intensity.Override(preset.Vignette + filter.Vignette);
            if (profile.TryGet(out FilmGrain grain))
                grain.intensity.Override(preset.Grain + filter.Grain);
            if (profile.TryGet(out ChromaticAberration chromatic))
                chromatic.intensity.Override(filter.Chromatic);
            if (profile.TryGet(out PaniniProjection panini))
                panini.distance.Override(filter.Panini);
            if (profile.TryGet(out WhiteBalance whiteBalance))
            {
                whiteBalance.temperature.Override(filter.WhiteTemp);
                whiteBalance.tint.Override(filter.WhiteTint);
            }
        }
    }
}
